using Internship.Domain.Common;

namespace Internship.Domain.Entities;

/// <summary>Vai trò được phép đọc tài liệu tri thức (kb_documents.visibility_roles). Guest = khách chưa đăng nhập.</summary>
public static class KbVisibility
{
    public const string Guest = "Guest";
    public const string Student = "Student";
    public const string Lecturer = "Lecturer";
    public const string CompanyMember = "CompanyMember";
    public const string Admin = "Admin";

    public static readonly string[] All = [Guest, Student, Lecturer, CompanyMember, Admin];

    /// <summary>Chuẩn hóa danh sách vai trò, bỏ giá trị lạ và trùng lặp. Admin luôn đọc được mọi tài liệu.</summary>
    public static string Normalize(IEnumerable<string>? roles)
    {
        var set = (roles ?? [])
            .Select(r => All.FirstOrDefault(a => string.Equals(a, r?.Trim(), StringComparison.OrdinalIgnoreCase)))
            .Where(r => r is not null)
            .Cast<string>()
            .ToHashSet(StringComparer.Ordinal);
        set.Add(Admin);
        return string.Join(',', All.Where(set.Contains));
    }

    public static string[] Split(string? csv) =>
        (csv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

/// <summary>Tài liệu trong kho tri thức RAG (quy chế, hướng dẫn, biểu mẫu, FAQ) do Giáo vụ quản lý.</summary>
public class KbDocument : Entity
{
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = "Hướng dẫn";
    /// <summary>CSV các vai trò được đọc: Guest,Student,Lecturer,CompanyMember,Admin.</summary>
    public string VisibilityRoles { get; set; } = KbVisibility.Admin;
    public string FileName { get; set; } = string.Empty;
    public string? FileUrl { get; set; }
    public string Summary { get; set; } = string.Empty;
    /// <summary>Toàn văn đã trích xuất (Markdown/văn bản thuần) dùng để chia đoạn.</summary>
    public string Content { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int ChunkCount { get; set; }
    public string? EmbeddingModel { get; set; }
    public DateTime? IndexedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public string UpdatedByName { get; set; } = "Giáo vụ Khoa";
    /// <summary>Chế độ trích xuất: Digital, Scanned hoặc Hybrid (P1.3A).</summary>
    public string ExtractionMode { get; set; } = "Digital";
    /// <summary>Trạng thái OCR: Ready, PendingOcr, NeedsApproval hoặc OcrFailed.</summary>
    public string OcrStatus { get; set; } = "Ready";
    public int OcrPageCount { get; set; }
    public Guid? LastExtractionJobId { get; set; }

    public ICollection<KbChunk> Chunks { get; set; } = new List<KbChunk>();
}

/// <summary>Đoạn văn (~500–800 token) kèm vector embedding để truy xuất ngữ nghĩa.</summary>
public class KbChunk : Entity
{
    public Guid DocumentId { get; set; }
    public KbDocument Document { get; set; } = null!;
    public int ChunkIndex { get; set; }
    public string Content { get; set; } = string.Empty;
    /// <summary>Vector float32 little-endian. SQL Server 2022 chưa có kiểu vector nên lưu varbinary và tính cosine trong ứng dụng.</summary>
    public byte[] Embedding { get; set; } = [];
    public string EmbeddingModel { get; set; } = string.Empty;
    /// <summary>JSON metadata: mục/tiêu đề gần nhất, vị trí ký tự.</summary>
    public string? MetadataJson { get; set; }
}

/// <summary>Phiên hội thoại chatbot. UserId null = khách (Guest).</summary>
public class ChatSession : Entity
{
    public Guid? UserId { get; set; }
    /// <summary>Vai trò tại thời điểm tạo phiên (Guest/Student/Lecturer/CompanyMember/Admin) — dùng để lọc tri thức.</summary>
    public string Role { get; set; } = KbVisibility.Guest;
    public string? Title { get; set; }
    public DateTime LastMessageAt { get; set; } = DateTime.UtcNow;

    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}

public class ChatMessage : Entity
{
    public Guid SessionId { get; set; }
    public ChatSession Session { get; set; } = null!;
    /// <summary>"user" hoặc "assistant".</summary>
    public string Sender { get; set; } = "user";
    public string Content { get; set; } = string.Empty;
    public string? CitationsJson { get; set; }
}
