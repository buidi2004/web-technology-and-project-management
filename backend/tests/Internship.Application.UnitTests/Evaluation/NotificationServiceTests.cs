using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.UnitTests.Evaluation;

/// <summary>Unit Test cho NotificationService & Notifier thuộc TV5: phân quyền đọc, chống IDOR, Broadcast GVHD/Admin và ma trận sự kiện.</summary>
public class NotificationServiceTests
{
    [Fact]
    public async Task ListAsync_and_MarkReadAsync_isolate_users_and_block_cross_user_IDOR()
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var notifier = new Notifier(db, me);
        var svc = new NotificationService(db, me, notifier);

        var (uA, _) = TestDb.AddStudent(db, "svA");
        var (uB, _) = TestDb.AddStudent(db, "svB");
        notifier.Notify(uA.Id, "Thông báo A1", "Nội dung A1", "PeriodOpened", "p1");
        notifier.Notify(uA.Id, "Thông báo A2", "Nội dung A2", "EvaluationPublished", "i1");
        notifier.Notify(uB.Id, "Thông báo B1", "Nội dung B1", "OfferSent", "a1");
        await db.SaveChangesAsync();

        // User A chỉ thấy thông báo của mình
        me.UserId = uA.Id;
        me.Role = Role.Student;
        var (itemsA, unreadA) = await svc.ListAsync(unreadOnly: false, take: 50, default);
        Assert.Equal(2, itemsA.Count);
        Assert.Equal(2, unreadA);

        // User B cố gắng đánh dấu đã đọc thông báo của User A -> thông báo của User A vẫn chưa đọc!
        var notifA1Id = itemsA[0].Id;
        me.UserId = uB.Id;
        await svc.MarkReadAsync(notifA1Id, default);

        me.UserId = uA.Id;
        var (_, stillUnreadA) = await svc.ListAsync(unreadOnly: true, take: 50, default);
        Assert.Equal(2, stillUnreadA);

        // User A đánh dấu đọc 1 thông báo, sau đó đánh dấu đọc tất cả
        await svc.MarkReadAsync(notifA1Id, default);
        var (unreadOnlyItems, unreadAfterOne) = await svc.ListAsync(unreadOnly: true, take: 50, default);
        Assert.Equal(1, unreadAfterOne);
        Assert.Single(unreadOnlyItems);

        await svc.MarkReadAsync(null, default);
        var (_, unreadAfterAll) = await svc.ListAsync(unreadOnly: false, take: 50, default);
        Assert.Equal(0, unreadAfterAll);
    }

    [Fact]
    public async Task BroadcastToMyStudentsAsync_lecturer_targets_only_own_active_students_and_admin_audits()
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var notifier = new Notifier(db, me);
        var svc = new NotificationService(db, me, notifier);

        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        db.Users.Add(admin);
        var (uGv1, _) = TestDb.AddLecturer(db, "GV1");
        var (uGv2, _) = TestDb.AddLecturer(db, "GV2");
        var (uSv1, sv1) = TestDb.AddStudent(db, "SV1");
        var (uSv2, sv2) = TestDb.AddStudent(db, "SV2");
        var (uSv3, sv3) = TestDb.AddStudent(db, "SV3");
        var (uSv4, sv4) = TestDb.AddStudent(db, "SV4");
        var p1 = TestDb.AddPeriod(db, InternshipType.Ttcs);
        var p2 = TestDb.AddPeriod(db, InternshipType.Tttn);

        // SV1 (Active) và SV2 (Grading) thuộc GV1; SV3 (Cancelled) thuộc GV1; SV4 (Active) thuộc GV2 ở p2
        var i1 = TestDb.AddInternship(db, p1, sv1, InternshipStatus.Active); i1.LecturerId = uGv1.Id;
        var i2 = TestDb.AddInternship(db, p1, sv2, InternshipStatus.Grading); i2.LecturerId = uGv1.Id;
        var i3 = TestDb.AddInternship(db, p1, sv3, InternshipStatus.Cancelled); i3.LecturerId = uGv1.Id;
        var i4 = TestDb.AddInternship(db, p2, sv4, InternshipStatus.Active); i4.LecturerId = uGv2.Id;
        await db.SaveChangesAsync();

        // GV1 broadcast -> chỉ SV1 và SV2 nhận
        me.UserId = uGv1.Id;
        me.Role = Role.Lecturer;
        var sentByGv = await svc.BroadcastToMyStudentsAsync(new BroadcastRequest("Nhắc nộp báo cáo", "Nộp trước thứ 6"), default);
        Assert.Equal(2, sentByGv);

        var recipientsGv = await db.Notifications.Where(n => n.Type == "LecturerBroadcast").Select(n => n.UserId).ToListAsync();
        Assert.Contains(uSv1.Id, recipientsGv);
        Assert.Contains(uSv2.Id, recipientsGv);
        Assert.DoesNotContain(uSv3.Id, recipientsGv);
        Assert.DoesNotContain(uSv4.Id, recipientsGv);

        // Admin broadcast theo đợt p2 -> chỉ SV4 nhận + ghi AuditLog
        me.UserId = admin.Id;
        me.Role = Role.Admin;
        var sentByAdmin = await svc.BroadcastToMyStudentsAsync(new BroadcastRequest("Thông báo đợt TTTN", "Lịch bảo vệ", p2.Id), default);
        Assert.Equal(1, sentByAdmin);
        Assert.Single(await db.Notifications.Where(n => n.Type == "AdminBroadcast" && n.UserId == uSv4.Id).ToListAsync());
        Assert.Contains(await db.AuditLogs.Select(a => a.Action).ToListAsync(), a => a == "BroadcastNotification");
    }

    [Fact]
    public async Task BroadcastToMyStudentsAsync_validates_payload_and_forbids_student_role()
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var notifier = new Notifier(db, me);
        var svc = new NotificationService(db, me, notifier);
        var (uSv, _) = TestDb.AddStudent(db, "SV_NO");
        await db.SaveChangesAsync();

        me.UserId = uSv.Id;
        me.Role = Role.Student;
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BroadcastToMyStudentsAsync(new BroadcastRequest("", "msg"), default));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BroadcastToMyStudentsAsync(new BroadcastRequest("title", "   "), default));
        await Assert.ThrowsAsync<ForbiddenException>(() => svc.BroadcastToMyStudentsAsync(new BroadcastRequest("title", "msg"), default));
    }

    [Fact]
    public async Task Notifier_supports_all_shared_event_matrix_types_and_channels()
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var notifier = new Notifier(db, me);
        var (uSv, _) = TestDb.AddStudent(db, "SV_MX");
        await db.SaveChangesAsync();

        var events = new[] { "PeriodOpened", "OfferSent", "Assigned", "LogSubmitted", "EvaluationPublished", "CertificateIssued" };
        foreach (var ev in events)
            notifier.Notify(uSv.Id, $"Title {ev}", $"Body {ev}", ev, "ref-1", NotificationChannel.Both);
        await db.SaveChangesAsync();

        var saved = await db.Notifications.Where(n => n.UserId == uSv.Id).ToListAsync();
        Assert.Equal(events.Length, saved.Count);
        Assert.All(saved, n => Assert.Equal(NotificationChannel.Both, n.Channel));
        foreach (var ev in events)
            Assert.Contains(saved, n => n.Type == ev);
    }

    [Fact]
    public async Task Notifier_queues_email_outbox_only_for_email_channels()
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var notifier = new Notifier(db, me);
        var (user, _) = TestDb.AddStudent(db, "SV_EMAIL");

        notifier.Notify(user.Id, "Web", "body", "test", channel: NotificationChannel.Web);
        notifier.Notify(user.Id, "Email", "body", "test", channel: NotificationChannel.Email);
        notifier.Notify(user.Id, "Both", "body", "test", channel: NotificationChannel.Both);
        await db.SaveChangesAsync();

        var emailNotificationIds = await db.Notifications
            .Where(x => x.Channel != NotificationChannel.Web)
            .Select(x => x.Id)
            .ToListAsync();
        Assert.Equal(2, await db.NotificationEmailOutboxes.CountAsync());
        Assert.All(await db.NotificationEmailOutboxes.ToListAsync(),
            delivery => Assert.Contains(delivery.NotificationId, emailNotificationIds));
    }

    [Fact]
    public async Task Admin_can_list_and_retry_only_permanently_failed_email_deliveries()
    {
        var db = TestDb.Create();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin_email", FullName = "Admin", Role = Role.Admin };
        var recipient = new User { Email = "student@dthu.edu.vn", Username = "email_student", FullName = "Student", Role = Role.Student };
        db.Users.AddRange(admin, recipient);
        var notification = new Notification { UserId = recipient.Id, Title = "Điểm mới", Message = "Đã công bố", Channel = NotificationChannel.Email };
        var delivery = new NotificationEmailOutbox
        {
            NotificationId = notification.Id,
            AttemptCount = NotificationEmailOutbox.MaxAttempts,
            LastAttemptAt = DateTime.UtcNow.Subtract(NotificationEmailOutbox.RetryDelay).AddMinutes(-1)
        };
        db.Notifications.Add(notification);
        db.NotificationEmailOutboxes.Add(delivery);
        await db.SaveChangesAsync();

        var me = new FakeCurrentUser(admin.Id, Role.Admin);
        var files = new FileService(db, me, new MemoryStorage(), TestDb.CreateInternshipService(db, me));
        var service = new AdminService(db, me, files, new Notifier(db, me));
        var failed = await service.FailedEmailDeliveriesAsync(50, default);
        Assert.Single(failed);
        Assert.Equal(recipient.Email, failed[0].Email);

        await service.RetryFailedEmailDeliveryAsync(delivery.Id, default);
        Assert.Equal(0, delivery.AttemptCount);
        Assert.True(delivery.LastAttemptAt > DateTime.UtcNow.Subtract(NotificationEmailOutbox.RetryDelay));
        await Assert.ThrowsAsync<ConflictException>(() => service.RetryFailedEmailDeliveryAsync(delivery.Id, default));
    }
}
