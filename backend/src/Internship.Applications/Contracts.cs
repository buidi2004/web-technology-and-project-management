using System.Text.Json.Serialization;

namespace Internship.Applications;

[JsonConverter(typeof(JsonStringEnumConverter<ApplicationStatus>))]
public enum ApplicationStatus
{
    SUBMITTED, VIEWED, SHORTLISTED, INTERVIEW, ACCEPTED, REJECTED, WITHDRAWN, CONFIRMED, DECLINED, CANCELLED
}
public record ApplyRequest(Guid PostId, Guid CvId, string? Note);
public record DecisionRequest(string Status, long ExpectedVersion, string? Reason);
public record StudentRequest(long ExpectedVersion, string? Reason = null);
public record PageDto<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems);
public record ErrorDto(string Code, string Message, object? Details, string TraceId);
public record HistoryDto(ApplicationStatus? FromStatus, ApplicationStatus ToStatus, Guid ActorUserId,
    string? Reason, DateTime ChangedAt);
public record ConfirmationDto(Guid ApplicationId, string TermCode, DateTime ConfirmedAt, bool NeedsReview);
public record ApplicationDto(Guid ApplicationId, Guid StudentUserId, Guid PostId, Guid CvId, ApplicationStatus Status,
    string? Note, DateTime AppliedAt, DateTime UpdatedAt, long Version, string TermCode);
public record ApplicationListDto : ApplicationDto
{
    public required string PostTitle { get; init; }
    public required string EmployerName { get; init; }
    public string? StudentFullName { get; init; }
    public required string OriginalFilename { get; init; }

    internal ApplicationListDto(Submission a) : base(a.Id, a.StudentUserId, a.PostId, a.CvId,
        a.Status, a.Note, a.AppliedAt, a.UpdatedAt, a.Version, a.TermCode) { }
}
public record ApplicationDetailDto : ApplicationListDto
{
    public required IReadOnlyList<HistoryDto> History { get; init; }
    public ConfirmationDto? Confirmation { get; init; }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    internal ApplicationDetailDto(ApplicationListDto item, IReadOnlyList<HistoryDto> history) : base(item)
        => History = history;
}

public record PostApplicationCounts(int AcceptedPendingCount, int ConfirmedCount);
public interface IApplicationReadPort
{
    Task<bool> IsCvReferencedAsync(Guid cvId, CancellationToken ct);
    Task<PostApplicationCounts?> GetCountsByPostAsync(Guid postId, CancellationToken ct);
}
public interface IApplicationStatsPort
{
    Task<int> CountAllAsync(string termCode, CancellationToken ct);
    Task<int> CountConfirmedStudentsAsync(string termCode, CancellationToken ct);
    Task<int> CountConfirmationsNeedingReviewAsync(string termCode, DateTime now, CancellationToken ct);
}
