using System.Text.Json;
using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public static class QueryExtensions
{
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> q, int page, int pageSize, CancellationToken ct)
        where T : class
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 500);
        var query = q.AsNoTracking();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        // Trang đầu chưa đầy thì số bản ghi chính là tổng — bỏ được một truy vấn COUNT.
        var total = page == 1 && items.Count < pageSize ? items.Count : await query.CountAsync(ct);
        return new PagedResult<T>(items, total, page, pageSize);
    }
}

/// <summary>Thông báo (web) + nhật ký hệ thống (AD-10).</summary>
public sealed class Notifier(IAppDbContext db, ICurrentUserService me)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public void Notify(Guid userId, string title, string message, string type, string? refId = null,
        NotificationChannel channel = NotificationChannel.Both)
    {
        var notification = new Notification
        {
            UserId = userId, Title = title, Message = message, Type = type, ReferenceId = refId, Channel = channel
        };
        db.Notifications.Add(notification);

        if (channel is NotificationChannel.Email or NotificationChannel.Both)
            db.NotificationEmailOutboxes.Add(new NotificationEmailOutbox { NotificationId = notification.Id });
    }

    public async Task NotifyRoleAsync(Role role, string title, string message, string type, string? refId, CancellationToken ct)
    {
        var ids = await db.Users.Where(u => u.Role == role && u.Status == UserStatus.Active)
            .Select(u => u.Id).ToListAsync(ct);
        foreach (var id in ids) Notify(id, title, message, type, refId, NotificationChannel.Web);
    }

    public async Task NotifyCompanyAsync(Guid companyId, string title, string message, string type, string? refId, CancellationToken ct)
    {
        var ids = await db.CompanyMembers.Where(m => m.CompanyId == companyId).Select(m => m.UserId).ToListAsync(ct);
        foreach (var id in ids) Notify(id, title, message, type, refId);
    }

    public async Task<Guid?> CompanyIdOfAsync(Guid userId, CancellationToken ct) =>
        await db.CompanyMembers.Where(m => m.UserId == userId).Select(m => (Guid?)m.CompanyId).FirstOrDefaultAsync(ct);

    public void Audit(string action, string entityType, object entityId, object? oldValues = null,
        object? newValues = null, string? reason = null, User? actor = null) =>
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor?.Id ?? me.UserId, ActorEmail = actor?.Email ?? me.Email, Action = action, EntityType = entityType,
            EntityId = entityId.ToString() ?? "", Reason = reason,
            OldValuesJson = oldValues is null ? null : JsonSerializer.Serialize(oldValues, Json),
            NewValuesJson = newValues is null ? null : JsonSerializer.Serialize(newValues, Json)
        });
}

public static class Guard
{
    public static T Found<T>(T? value, string name) where T : class =>
        value ?? throw new NotFoundException($"{name} không tồn tại");

    public static void Require(bool condition, string message)
    {
        if (!condition) throw new BadRequestException(message);
    }
}
