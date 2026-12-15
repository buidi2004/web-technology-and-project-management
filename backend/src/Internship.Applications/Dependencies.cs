namespace Internship.Applications;

// Consumer projections of baseline 3.1 §7. Adapters share the host's scoped context.
public record AccountStatusRef(Guid UserId, string Status);
public record StudentIdentity(Guid StudentUserId, string StudentCode, string TermCode);
public record StudentMatch(Guid StudentUserId, string FullName, string StudentCode, string MajorCode,
    string[] SkillCodes, string[] PreferredProvinceCodes, string[] PreferredWorkModes,
    DateOnly? PreferredStartDate, int? PreferredDurationWeeks, bool ProfileComplete);
public record StudentSummary(Guid StudentUserId, string FullName, string MajorCode);
public record CvRef(Guid CvId, Guid StudentUserId, string OriginalFilename, long SizeBytes, DateTime CreatedAt,
    DateTime? ArchivedAt);
public record PostInternalTitle(Guid PostId, string Title, string EmployerName);
public record PostEligibility(Guid PostId, Guid EmployerId, Guid EmployerOwnerUserId, string OwnerStatus,
    string EmployerStatus, string PostStatus, DateTime DeadlineAt, long Version);

public interface IUserReadPort
{
    Task<IReadOnlyList<AccountStatusRef>> LockAccountsAsync(IEnumerable<Guid> ids, CancellationToken ct);
    Task<string?> GetUserStatusAsync(Guid id, CancellationToken ct);
    Task<StudentIdentity?> GetStudentIdentityAsync(Guid userId, CancellationToken ct);
}
public interface IStudentReadPort
{
    Task<StudentMatch?> LockStudentAsync(Guid userId, CancellationToken ct);
    Task<StudentSummary?> GetSummaryAsync(Guid userId, CancellationToken ct);
}
public interface ICvReadPort
{
    Task<CvRef?> GetOwnedAsync(Guid cvId, Guid userId, CancellationToken ct);
    Task<CvRef?> LockOwnedForApplyAsync(Guid cvId, Guid userId, CancellationToken ct);
    Task<Stream?> OpenContentAsync(Guid cvId, CancellationToken ct);
}
public interface IPostReadPort
{
    Task<PostInternalTitle?> GetInternalTitleAsync(Guid id, CancellationToken ct);
    Task<PostEligibility?> GetEligibilityAsync(Guid id, CancellationToken ct);
    Task<PostEligibility?> LockForApplyAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<PostEligibility>> GetEligibilityBatchAsync(IEnumerable<Guid> ids, CancellationToken ct);
}
