namespace Internship.SharedContracts;

public enum WorkMode { ONSITE, HYBRID, REMOTE }
public sealed record StudentIdentity(Guid StudentUserId, string StudentCode, string TermCode);
public sealed record AccountStatusRef(Guid UserId, string Status);
public sealed record StudentMatch(Guid StudentUserId, string FullName, string StudentCode, string MajorCode,
    string[] SkillCodes, string[] PreferredProvinceCodes, WorkMode[] PreferredWorkModes,
    DateOnly? PreferredStartDate, int? PreferredDurationWeeks, bool ProfileComplete);
public sealed record StudentSummary(Guid StudentUserId, string FullName, string MajorCode);
public sealed record ProfileDto(Guid StudentUserId, string FullName, string StudentCode, string MajorCode,
    string[] SkillCodes, string[] PreferredProvinceCodes, WorkMode[] PreferredWorkModes,
    DateOnly? PreferredStartDate, int? PreferredDurationWeeks, bool ProfileComplete,
    int YearOfStudy, string Bio, Guid? DefaultCvId, long Version,
    string? YearOfStudyOther = null, PreferredLocationInput[]? PreferredLocations = null);
public sealed record StudentProfileInput(string FullName, string MajorCode, int YearOfStudy, string Bio,
    string[] SkillCodes, string[] PreferredProvinceCodes, WorkMode[] PreferredWorkModes,
    DateOnly? PreferredStartDate, int? PreferredDurationWeeks, [property: System.Text.Json.Serialization.JsonRequired] long ExpectedVersion,
    string? YearOfStudyOther = null, PreferredLocationInput[]? PreferredLocations = null);
// yearOfStudy=0 means Other; the optional note is not used by matching.
// Province codes remain the M3/M5 matching contract; cities refine the owner's preference only.
public sealed record PreferredLocationInput(string ProvinceCode, string[] CityCodes);
public sealed record CvRef(Guid CvId, Guid StudentUserId, string OriginalFilename, long SizeBytes,
    DateTime CreatedAt, DateTime? ArchivedAt);
public sealed record CvUsageDto(Guid CvId, bool IsReferenced, bool CanDelete);
// Owner HTTP metadata only. Never add private notes to CvRef or ICvReadPort.
public sealed record OwnerCvDto(Guid CvId, Guid StudentUserId, string OriginalFilename, long SizeBytes,
    DateTime CreatedAt, DateTime? ArchivedAt, string? DisplayName, string? PrivateNote);
public sealed record CvMetadataInput(
    [property: System.Text.Json.Serialization.JsonRequired] string? DisplayName,
    [property: System.Text.Json.Serialization.JsonRequired] string? PrivateNote,
    [property: System.Text.Json.Serialization.JsonRequired] long ExpectedVersion);
public sealed record Page<T>(IReadOnlyList<T> Items, [property: System.Text.Json.Serialization.JsonPropertyName("page")] int PageNumber, int PageSize, int TotalItems);
public sealed record ErrorDto(string Code, string Message, object? Details, string TraceId);
public sealed record VersionInput([property: System.Text.Json.Serialization.JsonRequired] long ExpectedVersion);
public sealed record DefaultCvInput([property: System.Text.Json.Serialization.JsonRequired] Guid? CvId, [property: System.Text.Json.Serialization.JsonRequired] long ExpectedVersion);
// Not-found is typed; callers must authorize the application before opening content.
public sealed record CvContent(Stream Stream, string OriginalFilename) : IAsyncDisposable
{ public ValueTask DisposeAsync() => Stream.DisposeAsync(); }

public interface IUserReadPort
{
    Task<StudentIdentity?> GetStudentIdentityAsync(Guid userId, CancellationToken ct);
    // Must lock ACTIVE account rows by sorted ID on the SAME scoped connection/transaction.
    Task<IReadOnlyList<AccountStatusRef>> LockAccountsAsync(IReadOnlyList<Guid> ids, CancellationToken ct);
}
public interface IApplicationReadPort
{ Task<bool> IsCvReferencedAsync(Guid cvId, CancellationToken ct); }
public interface IStudentReadPort
{
    Task<StudentMatch?> GetMatchAsync(Guid userId, CancellationToken ct);
    Task<StudentSummary?> GetSummaryAsync(Guid userId, CancellationToken ct);
    Task<StudentMatch?> LockStudentAsync(Guid userId, CancellationToken ct);
}
public interface ICvReadPort
{
    Task<CvRef?> GetOwnedAsync(Guid cvId, Guid userId, CancellationToken ct);
    Task<CvRef?> LockOwnedForApplyAsync(Guid cvId, Guid userId, CancellationToken ct);
    Task<CvContent?> OpenContentAsync(Guid cvId, CancellationToken ct);
}
