using Internship.Domain.Common;
using Internship.Domain.Enums;

namespace Internship.Domain.Entities;

/// <summary>
/// Hàng đợi kiêm lịch sử bóc tách OCR/Vision cho nhóm P1 (Giấy tiếp nhận, GPKD, PDF scan RAG).
/// Giữ cả AiJson và FinalJson trên cùng 1 bảng để đo Field Accuracy mà không cần bảng feedback riêng.
/// </summary>
public class DocumentExtractionJob : Entity
{
    public ExtractionTaskType TaskType { get; set; }
    public Guid FileId { get; set; }
    public string FileHash { get; set; } = string.Empty;
    public Guid? OwnerUserId { get; set; }
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }

    /// <summary>Người dùng đã đồng ý xử lý tệp qua dịch vụ AI/GPU bên ngoài (Opt-in consent).</summary>
    public bool ConsentGranted { get; set; }
    public DateTime? ConsentAtUtc { get; set; }

    public ExtractionJobStatus Status { get; set; } = ExtractionJobStatus.Pending;
    public string? RawText { get; set; }
    public string? AiJson { get; set; }
    public string? FinalJson { get; set; }
    public string? FlagsJson { get; set; }
    public string? ModelVersion { get; set; }
    public string? PromptVersion { get; set; }
    public int LatencyMs { get; set; }
    public int PageCount { get; set; }
    public int OcrPageCount { get; set; }
    public int AttemptCount { get; set; }
    public string? Error { get; set; }
    public bool CacheHit { get; set; }
    public DateTime? CompletedAt { get; set; }
}
