using System.Data;
using Microsoft.EntityFrameworkCore;
using static Internship.Applications.ApplicationStatus;
using static Internship.Applications.ApplicationPolicy;
using static Internship.Applications.Fault;

namespace Internship.Applications;

internal sealed class ApplicationService(ApplicationStore store, IUserReadPort users, IStudentReadPort students,
    IPostReadPort posts, ICvReadPort cvs, TimeProvider clock, Queries queries)
{
    private readonly DbContext db = store.Context;

    // Discover IDs without locks, then lock principals in global order and re-read ownership.
    private async Task<PostEligibility> LockAsync(Actor actor, Guid studentId, Guid postId, CancellationToken ct)
    {
        var hint = await posts.GetEligibilityAsync(postId, ct) ?? throw Missing();
        var accounts = await users.LockAccountsAsync(new[] { studentId, hint.EmployerOwnerUserId }.Order(), ct);
        if (!accounts.Any(a => a.UserId == actor.Id && a.Status == "ACTIVE"))
        {
            if (actor.Employer && actor.Id != hint.EmployerOwnerUserId) throw Missing();
            throw Unauthorized();
        }
        var post = await posts.LockForApplyAsync(postId, ct) ?? throw Missing();
        if (post.EmployerOwnerUserId != hint.EmployerOwnerUserId || post.EmployerId != hint.EmployerId ||
            (actor.Employer && actor.Id != post.EmployerOwnerUserId)) throw Missing();
        var owner = accounts.SingleOrDefault(x => x.UserId == post.EmployerOwnerUserId);
        return post with { OwnerStatus = owner?.Status ?? "LOCKED" };
    }

    public async Task<ApplicationDetailDto> ApplyAsync(Actor actor, ApplyRequest input, CancellationToken ct)
    {
        if (actor.Employer) throw Forbidden();
        if (!new ApplyValidator().Validate(input).IsValid) throw Invalid();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var post = await LockAsync(actor, actor.Id, input.PostId, ct);
        var profile = await students.LockStudentAsync(actor.Id, ct);
        var identity = await users.GetStudentIdentityAsync(actor.Id, ct);
        if (identity?.StudentUserId != actor.Id || string.IsNullOrWhiteSpace(identity.TermCode))
            throw Conflict("STUDENT_NOT_ELIGIBLE");
        if (profile?.StudentUserId != actor.Id || !profile.ProfileComplete) throw Conflict("PROFILE_INCOMPLETE");
        var cv = await cvs.LockOwnedForApplyAsync(input.CvId, actor.Id, ct);
        if (cv?.StudentUserId != actor.Id || cv.CvId != input.CvId) throw CvMissing();
        if (cv.ArchivedAt != null) throw Conflict("CV_NOT_SELECTABLE");
        if (await db.Set<Submission>().AnyAsync(x => x.StudentUserId == actor.Id && x.PostId == input.PostId, ct))
            throw Conflict("APPLICATION_DUPLICATE");

        var now = clock.GetUtcNow().UtcDateTime;
        if (!Available(post) || post.PostStatus != "APPROVED" || post.DeadlineAt <= now)
            throw Conflict("POST_NOT_AVAILABLE");
        var row = new Submission
        {
            StudentUserId = actor.Id, PostId = input.PostId, CvId = cv.CvId, TermCode = identity.TermCode,
            AppliedAt = now, UpdatedAt = now, Status = SUBMITTED, Note = input.Note?.Trim()
        };
        db.Add(row);
        await SaveAsync(row, actor.Id, null, null, ct);
        var result = await queries.DetailAsync(actor, row.Id, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<ApplicationDetailDto> ChangeAsync(Actor actor, Guid id, ApplicationStatus target,
        StudentRequest input, CancellationToken ct)
    {
        if (!new ChangeValidator(target).Validate(input).IsValid) throw Invalid();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var hint = await queries.FindAsync(actor, id, ct);
        var post = await LockAsync(actor, hint.StudentUserId, hint.PostId, ct);
        await students.LockStudentAsync(hint.StudentUserId, ct);
        var row = (await db.Set<Submission>().FromSql($"SELECT * FROM applications WHERE id = {id} FOR UPDATE")
            .AsTracking().ToListAsync(ct)).SingleOrDefault() ?? throw Missing();
        if (row.StudentUserId != hint.StudentUserId || row.PostId != hint.PostId) throw Missing();
        if (row.Version != input.ExpectedVersion) throw Conflict("VERSION_CONFLICT");
        if (!CanMove(actor.Employer, row.Status, target)) throw Conflict("INVALID_STATE_TRANSITION");
        if (actor.Employer && !Available(post)) throw Conflict("POST_NOT_AVAILABLE");
        if (target == CONFIRMED && !Available(post)) throw Conflict("CONFIRMATION_NOT_AVAILABLE");

        var prev = row.Status;
        var now = clock.GetUtcNow().UtcDateTime;
        // Maintain deterministic history even with a fixed clock and DATETIME(6).
        row.UpdatedAt = now > row.UpdatedAt.AddTicks(10) ? now : row.UpdatedAt.AddTicks(10);
        if (target == CONFIRMED)
        {
            if (await db.Set<Confirmation>().AnyAsync(c => c.StudentUserId == row.StudentUserId &&
                c.TermCode == row.TermCode && c.IsActive, ct)) throw Conflict("CONFIRMATION_EXISTS");
            db.Add(new Confirmation
            {
                ApplicationId = row.Id, StudentUserId = row.StudentUserId,
                TermCode = row.TermCode, ConfirmedAt = row.UpdatedAt
            });
        }
        if (target == CANCELLED)
        {
            var active = (await db.Set<Confirmation>()
                .FromSql($"SELECT * FROM student_confirmations WHERE application_id = {id} FOR UPDATE")
                .AsTracking().ToListAsync(ct)).SingleOrDefault();
            if (active is not { IsActive: true } || active.StudentUserId != actor.Id || active.TermCode != row.TermCode)
                throw Conflict("INVALID_STATE_TRANSITION");
            active.IsActive = false;
            active.CancelledAt = row.UpdatedAt;
            active.Version++;
        }
        row.Version++;
        row.Status = target;
        await SaveAsync(row, actor.Id, prev, input.Reason?.Trim(), ct);
        var result = await queries.DetailAsync(actor, id, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    private async Task SaveAsync(Submission row, Guid actor, ApplicationStatus? previous, string? reason, CancellationToken ct)
    {
        db.Add(new StatusChange
        {
            ApplicationId = row.Id, ActorUserId = actor, FromStatus = previous, ToStatus = row.Status,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason, ChangedAt = row.UpdatedAt
        });
        await db.SaveChangesAsync(ct);
    }
}
