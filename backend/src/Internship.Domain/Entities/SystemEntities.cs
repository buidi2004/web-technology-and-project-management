using Internship.Domain.Common;
using Internship.Domain.Enums;

namespace Internship.Domain.Entities;

public class ChangeRequest : Entity
{
    public Guid InternshipId { get; set; }
    public Internship Internship { get; set; } = null!;

    public Guid RequestedByUserId { get; set; }
    public ChangeRequestType Type { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? PayloadJson { get; set; }
    public ChangeRequestStatus Status { get; set; } = ChangeRequestStatus.Pending;

    public Guid? LecturerApprovedByUserId { get; set; }
    public DateTime? LecturerApprovedAt { get; set; }
    public string? LecturerNote { get; set; }

    public Guid? AdminProcessedByUserId { get; set; }
    public DateTime? AdminProcessedAt { get; set; }
    public string? AdminNote { get; set; }
}

public class Notification : Entity
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "General";
    public string? ReferenceId { get; set; }
    public NotificationChannel Channel { get; set; } = NotificationChannel.Web;
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
}

public class NotificationEmailOutbox : Entity
{
    public const int MaxAttempts = 5;
    public static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(2);

    public Guid NotificationId { get; set; }
    public int AttemptCount { get; set; }
    public DateTime? LastAttemptAt { get; set; }
    public DateTime? SentAt { get; set; }
}

public class AuditLog : Entity
{
    public Guid? ActorUserId { get; set; }
    public string? ActorEmail { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? Reason { get; set; }
}

public class Attachment : Entity
{
    public Guid UploadedByUserId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string StoredPath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string Sha256Hash { get; set; } = string.Empty;
}

public class FormTemplate : Entity
{
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public Guid UploadedByUserId { get; set; }
}

public class BlockchainRecord : Entity
{
    public Guid InternshipId { get; set; }
    public Internship Internship { get; set; } = null!;

    public BlockchainRecordType RecordType { get; set; } = BlockchainRecordType.Certificate;
    /// <summary>bytes32 định danh ngẫu nhiên trên chuỗi (0x + 64 hex), không chứa PII (BR-18).</summary>
    public string RecordIdHex { get; set; } = string.Empty;
    /// <summary>Chuỗi ngẫu nhiên nhúng trong file để chống đoán mã băm.</summary>
    public string SaltHex { get; set; } = string.Empty;
    public string? FileUrl { get; set; }
    /// <summary>bytes32 SHA-256 của file/payload gốc (0x + 64 hex).</summary>
    public string DataHashHex { get; set; } = string.Empty;
    public string? TxHash { get; set; }
    public int ChainId { get; set; } = 80002; // Polygon Amoy testnet
    public string ContractAddress { get; set; } = string.Empty;
    public BlockchainRecordStatus Status { get; set; } = BlockchainRecordStatus.Queued;
    public string? FailureReason { get; set; }
    public int RetryCount { get; set; }

    public Guid? ReplacedById { get; set; }
    public BlockchainRecord? ReplacedBy { get; set; }

    public string? RevokeReason { get; set; }
    public Guid IssuedByUserId { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}

public class BlockchainIssuer : Entity
{
    public string WalletAddress { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public Guid GrantedByUserId { get; set; }
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAt { get; set; }
    public string? RevokeReason { get; set; }
}

public class PortalNews : Entity
{
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = "Tin tức";
    public string Summary { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;
    public bool IsPublished { get; set; } = true;
    public bool IsFeatured { get; set; }
    public string AuthorName { get; set; } = "Giáo vụ Khoa";
    public Guid? UpdatedByUserId { get; set; }
}

public class GalleryPhoto : Entity
{
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = "Sinh viên thực tập";
    public string Caption { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string? TakenAt { get; set; }
    public bool IsPublished { get; set; } = true;
    public int SortOrder { get; set; }
}
