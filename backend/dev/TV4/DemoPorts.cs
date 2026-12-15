using Internship.Applications;
using Microsoft.EntityFrameworkCore;

namespace TV4;

public sealed class DemoPorts(DemoDb db) : IUserReadPort, IStudentReadPort, ICvReadPort, IPostReadPort
{
    private IQueryable<T> Read<T>() where T : class => db.Set<T>().AsNoTracking();
    private async Task<T?> Lock<T>(FormattableString sql, CancellationToken ct) where T : class =>
        (await db.Set<T>().FromSqlInterpolated(sql).AsNoTracking().ToListAsync(ct)).SingleOrDefault();

    public async Task<IReadOnlyList<AccountStatusRef>> LockAccountsAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        List<AccountStatusRef> rows = [];
        foreach (var id in ids.Distinct().Order())
            if (await Lock<Account>($"SELECT * FROM auth_users WHERE id = {id} FOR UPDATE", ct) is { } user)
                rows.Add(new(user.Id, user.Status));
        return rows;
    }
    public Task<string?> GetUserStatusAsync(Guid id, CancellationToken ct) =>
        Read<Account>().Where(x => x.Id == id).Select(x => (string?)x.Status).SingleOrDefaultAsync(ct);
    public Task<StudentIdentity?> GetStudentIdentityAsync(Guid id, CancellationToken ct) =>
        Read<Account>().Where(x => x.Id == id && x.TermCode != null)
            .Select(x => new StudentIdentity(id, "SV-DEMO", x.TermCode!)).SingleOrDefaultAsync(ct);
    public async Task<StudentMatch?> LockStudentAsync(Guid id, CancellationToken ct)
    {
        var p = await Lock<Profile>($"SELECT * FROM student_profiles WHERE user_id = {id} FOR UPDATE", ct);
        return p == null ? null : new(id, p.FullName, "SV-DEMO", "IT", [], [], [], null, null, p.Complete);
    }
    public Task<StudentSummary?> GetSummaryAsync(Guid id, CancellationToken ct) =>
        Read<Profile>().Where(x => x.UserId == id).Select(x => new StudentSummary(id, x.FullName, "IT")).SingleOrDefaultAsync(ct);

    public static CvRef Ref(Cv c) => new(c.Id, c.StudentUserId, c.Filename, DemoPdf.Bytes.Length, c.CreatedAt, c.ArchivedAt);
    public async Task<CvRef?> GetOwnedAsync(Guid id, Guid owner, CancellationToken ct) =>
        await Read<Cv>().SingleOrDefaultAsync(x => x.Id == id && x.StudentUserId == owner, ct) is { } c ? Ref(c) : null;
    public async Task<CvRef?> LockOwnedForApplyAsync(Guid id, Guid owner, CancellationToken ct) =>
        await Lock<Cv>($"SELECT * FROM student_cvs WHERE id = {id} AND student_user_id = {owner} FOR UPDATE", ct)
            is { } c ? Ref(c) : null;
    public async Task<Stream?> OpenContentAsync(Guid id, CancellationToken ct) =>
        await Read<Cv>().AnyAsync(x => x.Id == id, ct) ? new MemoryStream(DemoPdf.Bytes, false) : null;

    public Task<PostInternalTitle?> GetInternalTitleAsync(Guid id, CancellationToken ct) =>
        (from p in Read<Post>() join e in Read<Employer>() on p.EmployerId equals e.Id
         where p.Id == id select new PostInternalTitle(id, p.Title, e.Name)).SingleOrDefaultAsync(ct);
    public async Task<PostEligibility?> GetEligibilityAsync(Guid id, CancellationToken ct) =>
        (await GetEligibilityBatchAsync([id], ct)).SingleOrDefault();
    public async Task<IReadOnlyList<PostEligibility>> GetEligibilityBatchAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var keys = ids.ToArray();
        return await (from p in Read<Post>() join e in Read<Employer>() on p.EmployerId equals e.Id
                      join u in Read<Account>() on e.OwnerUserId equals u.Id where keys.Contains(p.Id)
                      select new PostEligibility(p.Id, e.Id, u.Id, u.Status, e.VerificationStatus,
                          p.Status, p.DeadlineAt, p.Version)).ToListAsync(ct);
    }
    public async Task<PostEligibility?> LockForApplyAsync(Guid id, CancellationToken ct)
    {
        var hint = await GetEligibilityAsync(id, ct);
        if (hint == null) return null;
        await Lock<Employer>($"SELECT * FROM employer_profiles WHERE id = {hint.EmployerId} FOR UPDATE", ct);
        await Lock<Post>($"SELECT * FROM internship_posts WHERE id = {id} FOR UPDATE", ct);
        return await GetEligibilityAsync(id, ct);
    }
}
