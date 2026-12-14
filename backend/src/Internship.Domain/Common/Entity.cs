namespace Internship.Domain.Common;

/// <summary>Base entity cho toàn bộ hệ thống quản lý thực tập (UUID + UTC timestamps).</summary>
public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
