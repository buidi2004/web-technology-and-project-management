using Internship.Domain.Enums;

namespace Internship.Application.Services.Extraction;

public sealed record AcceptanceLetterFields(
    string? CompanyName = null,
    string? CompanyTaxCode = null,
    string? WorkAddress = null,
    string? PositionTitle = null,
    string? SignerName = null,
    string? MentorName = null,
    string? MentorEmail = null,
    string? MentorPhone = null,
    string? StartDate = null,
    string? EndDate = null,
    string? StudentCode = null,
    string? StudentName = null);

public sealed record BusinessLicenseFields(
    string? TaxCode = null,
    string? Name = null,
    string? Address = null,
    string? RepresentativeName = null,
    string? IssueDate = null,
    string? BusinessType = null);

/// <summary>Severity: "red" (nghiêm trọng), "yellow" (cần kiểm tra), "green" (nhất quán).</summary>
public sealed record ExtractionFlag(string Field, string Severity, string Code, string Message);

public sealed record ExtractionComparisonRow(
    string Field,
    string Label,
    string? DeclaredValue,
    string? ExtractedValue,
    string Status,
    string? Note = null);

public sealed record CreateExtractionRequest(
    Guid FileId,
    ExtractionTaskType TaskType,
    bool ConsentGranted,
    string? EntityType = null,
    Guid? EntityId = null);

public sealed record RecordFinalExtractionRequest(Dictionary<string, string?> FinalFields);

public sealed record ApproveKbOcrRequest(string Content, string? Summary = null);

public sealed record ExtractionJobDto(
    Guid Id,
    ExtractionTaskType TaskType,
    Guid FileId,
    string FileHash,
    string? EntityType,
    Guid? EntityId,
    bool ConsentGranted,
    ExtractionJobStatus Status,
    string? RawText,
    string? AiJson,
    string? FinalJson,
    IReadOnlyList<ExtractionFlag> Flags,
    IReadOnlyList<ExtractionComparisonRow> Comparison,
    string? ModelVersion,
    string? PromptVersion,
    int LatencyMs,
    int PageCount,
    int OcrPageCount,
    int AttemptCount,
    bool CacheHit,
    string? Error,
    DateTime CreatedAt,
    DateTime? CompletedAt);

public sealed record ExtractionTaskStatDto(
    string TaskType,
    int Total,
    int Succeeded,
    int NeedsReview,
    int Failed,
    int Pending);

public sealed record ExtractionFieldAccuracyDto(
    string Field,
    int ComparedCount,
    int MatchedCount,
    double AccuracyPercent);

public sealed record ExtractionStatsDto(
    int TotalJobs,
    int CacheHits,
    int PendingJobs,
    int FailedJobs,
    double AvgLatencyMs,
    string ActiveProvider,
    string ActiveModelVersion,
    bool ConsentRequired,
    IReadOnlyList<ExtractionTaskStatDto> ByTask,
    IReadOnlyList<ExtractionFieldAccuracyDto> FieldAccuracies);
