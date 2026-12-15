using Microsoft.EntityFrameworkCore;
using static Internship.Applications.ApplicationPolicy;
using static Internship.Applications.ApplicationStatus;
using static Internship.Applications.Fault;

namespace Internship.Applications;

internal record ApplicationStore(DbContext Context);
internal sealed class Queries(ApplicationStore store, IStudentReadPort students, IPostReadPort posts, ICvReadPort cvs)
{
    private readonly DbContext db = store.Context;

    private async Task<PostEligibility> OwnPostAsync(Guid owner, Guid postId, CancellationToken ct)
    {
        var post = await posts.GetEligibilityAsync(postId, ct);
        return post?.EmployerOwnerUserId == owner ? post : throw Missing();
    }

    internal async Task<Submission> FindAsync(Actor actor, Guid id, CancellationToken ct)
    {
        var row = await db.Set<Submission>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing();
        if (actor.Employer) await OwnPostAsync(actor.Id, row.PostId, ct);
        else if (actor.Id != row.StudentUserId) throw Missing();
        return row;
    }

    private readonly Dictionary<Guid, PostInternalTitle> titles = [];
    private readonly Dictionary<Guid, CvRef> files = [];
    private async Task<ApplicationListDto> ItemAsync(Submission row, Actor actor, bool restricted, CancellationToken ct)
    {
        if (!titles.TryGetValue(row.PostId, out var title))
            titles[row.PostId] = title = await posts.GetInternalTitleAsync(row.PostId, ct) ?? throw Missing();
        if (restricted) return new(row)
        {
            PostTitle = title.Title, EmployerName = title.EmployerName, OriginalFilename = "", Note = null
        };
        if (!files.TryGetValue(row.CvId, out var cv))
            files[row.CvId] = cv = await cvs.GetOwnedAsync(row.CvId, row.StudentUserId, ct) ?? throw CvMissing();
        var student = actor.Employer ? await students.GetSummaryAsync(row.StudentUserId, ct) : null;
        return new(row)
        {
            PostTitle = title.Title, EmployerName = title.EmployerName, OriginalFilename = cv.OriginalFilename,
            StudentFullName = student?.FullName
        };
    }

    public async Task<PageDto<ApplicationListDto>> ListAsync(Actor actor, Guid? postId, string? status,
        int page, int pageSize, CancellationToken ct)
    {
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue) throw Invalid();
        var restricted = actor.Employer && !Available(await OwnPostAsync(actor.Id, postId ?? throw Missing(), ct));
        var query = db.Set<Submission>().AsNoTracking();
        if (!actor.Employer) query = query.Where(x => x.StudentUserId == actor.Id);
        if (postId != null) query = query.Where(x => x.PostId == postId);
        if (status != null)
        {
            var filter = Parse(status);
            query = query.Where(x => x.Status == filter);
        }
        var count = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(x => x.AppliedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        List<ApplicationListDto> items = [];
        foreach (var row in rows) items.Add(await ItemAsync(row, actor, restricted, ct));
        return new(items, page, pageSize, count);
    }

    public async Task<ApplicationDetailDto> DetailAsync(Actor actor, Guid id, CancellationToken ct)
    {
        // A GET must not combine an earlier status with history from a later commit.
        // A write already holds the relevant locks in its READ COMMITTED transaction.
        await using var snapshot = db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct) : null;
        var row = await FindAsync(actor, id, ct);
        var post = await posts.GetEligibilityAsync(row.PostId, ct);
        if (actor.Employer && post?.EmployerOwnerUserId != actor.Id) throw Missing();
        var restricted = actor.Employer && !Available(post);
        var item = await ItemAsync(row, actor, restricted, ct);
        var history = restricted ? [] : await db.Set<StatusChange>().AsNoTracking()
            .Where(x => x.ApplicationId == id).OrderBy(x => x.ChangedAt).ThenBy(x => x.Id)
            .Select(x => new HistoryDto(x.FromStatus, x.ToStatus, x.ActorUserId, x.Reason, x.ChangedAt)).ToListAsync(ct);
        var active = await db.Set<Confirmation>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.ApplicationId == id && x.IsActive, ct);
        if (snapshot != null) await snapshot.CommitAsync(ct);
        return new(item, history)
        {
            Confirmation = active == null || restricted ? null :
                new(id, row.TermCode, active.ConfirmedAt, !Available(post))
        };
    }

    public async Task<(Stream Content, string Filename)> DownloadAsync(Actor actor, Guid id, CancellationToken ct)
    {
        await using var snapshot = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        var row = await FindAsync(actor, id, ct);
        if (actor.Employer && (!EmployerCanDownload(row.Status) ||
            !Available(await OwnPostAsync(actor.Id, row.PostId, ct)))) throw Forbidden();
        var cv = await cvs.GetOwnedAsync(row.CvId, row.StudentUserId, ct) ?? throw CvMissing();
        await snapshot.CommitAsync(ct);
        var content = await cvs.OpenContentAsync(cv.CvId, ct) ?? throw CvMissing();
        var name = Path.GetFileName(cv.OriginalFilename.Replace('\\', '/'));
        return (content, name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ? name : "CV.pdf");
    }
}

// The reference/count adapter deliberately has no dependency on the CV or post services.
internal sealed class ApplicationReads(ApplicationStore store) : IApplicationReadPort
{
    private readonly DbSet<Submission> rows = store.Context.Set<Submission>();
    public Task<bool> IsCvReferencedAsync(Guid cvId, CancellationToken ct) =>
        rows.AnyAsync(x => x.CvId == cvId, ct);
    public async Task<PostApplicationCounts?> GetCountsByPostAsync(Guid postId, CancellationToken ct)
    {
        var counts = await rows.Where(x => x.PostId == postId && (x.Status == ACCEPTED || x.Status == CONFIRMED))
            .GroupBy(x => x.Status).Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, ct);
        return new(counts.GetValueOrDefault(ACCEPTED), counts.GetValueOrDefault(CONFIRMED));
    }
}

internal sealed class ApplicationStats(ApplicationStore store, IPostReadPort posts) : IApplicationStatsPort
{
    private readonly DbContext db = store.Context;
    public Task<int> CountAllAsync(string termCode, CancellationToken ct) =>
        db.Set<Submission>().CountAsync(x => x.TermCode == termCode, ct);
    public Task<int> CountConfirmedStudentsAsync(string termCode, CancellationToken ct) =>
        db.Set<Confirmation>().CountAsync(x => x.IsActive && x.TermCode == termCode, ct);
    public async Task<int> CountConfirmationsNeedingReviewAsync(string termCode, DateTime now, CancellationToken ct)
    {
        var ids = await (from c in db.Set<Confirmation>()
                         join a in db.Set<Submission>() on c.ApplicationId equals a.Id
                         where c.IsActive && c.TermCode == termCode
                         select a.PostId).ToListAsync(ct);
        if (ids.Count == 0) return 0;
        var eligible = (await posts.GetEligibilityBatchAsync(ids.Distinct(), ct))
            .Where(Available).Select(x => x.PostId).ToHashSet();
        return ids.Count(id => !eligible.Contains(id));
    }
}
