using Internship.Api.Services;
using Internship.Application.Services;
using Internship.Application.Services.Extraction;
using Internship.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Internship.Api.Endpoints;

public static class EndpointRegistration
{
    private const string Student = nameof(Role.Student), Lecturer = nameof(Role.Lecturer), Company = nameof(Role.CompanyMember), Admin = nameof(Role.Admin);

    public static void MapApi(this WebApplication app)
    {
        var api = app.MapGroup("/api");
        MapPublic(api);
        var auth = api.MapGroup("").RequireAuthorization();
        MapAccount(auth);
        MapPeriods(auth);
        MapCompanies(auth);
        MapJobs(api);
        MapApplications(auth);
        MapInternships(auth);
        MapTracking(auth);
        MapEvaluations(auth);
        MapBlockchain(api);
        MapChat(api);
        MapKnowledgeBase(auth);
        MapExtractions(auth);
        MapMisc(auth);
    }

    // ---- Công khai: đăng nhập, đăng ký DN, xác minh chứng nhận ----
    private static void MapPublic(RouteGroupBuilder api)
    {
        api.MapPost("/auth/login", (LoginRequest r, AuthService s, CancellationToken ct) => s.LoginAsync(r, ct)).WithTags("Auth");
        api.MapPost("/auth/company-review", (LoginRequest r, AuthService s, CancellationToken ct) => s.CompanyReviewAsync(r, ct)).WithTags("Auth");
        api.MapPost("/auth/resubmit-company", (ResubmitCompanyRequest r, AuthService s, CancellationToken ct) => s.ResubmitCompanyAsync(r, ct)).WithTags("Auth");
        api.MapPost("/auth/forgot-password", async (ForgotPasswordRequest request, PasswordResetService service, CancellationToken ct) =>
        {
            if (!service.CanSend) return Results.Problem("Liên hệ Giáo vụ để khôi phục mật khẩu.", statusCode: 503, title: "Dịch vụ gửi email chưa được cấu hình");
            await service.RequestAsync(request, ct);
            return Results.NoContent();
        }).RequireRateLimiting("password-reset").WithTags("Auth");
        api.MapPost("/auth/reset-password", async (ResetPasswordRequest request, PasswordResetService service, CancellationToken ct) =>
        {
            await service.ResetAsync(request, ct);
            return Results.NoContent();
        }).RequireRateLimiting("password-reset").WithTags("Auth");
        api.MapPost("/auth/register-company", async (RegisterCompanyRequest r, AuthService s, DocumentExtractionService ext, ILoggerFactory loggers, CancellationToken ct) =>
        {
            var companyId = await s.RegisterCompanyAsync(r, ct);
            try
            {
                // Kích hoạt job OCR nền P1.2 sau khi đã đăng ký thành công (không mở ẩn danh).
                await ext.TryCreateForCompanyProofAsync(companyId, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                loggers.CreateLogger("Extraction").LogWarning("Chưa tạo được job OCR cho hồ sơ DN {CompanyId}: {ErrorType}", companyId, ex.GetType().Name);
            }
            return Results.Created("/api/companies", new { companyId, message = "Đã gửi đăng ký, chờ Giáo vụ xác thực" });
        }).WithTags("Auth");
        api.MapPost("/public/verify", (VerifyRequest r, BlockchainService s, CancellationToken ct) => s.VerifyAsync(r, ct)).WithTags("Verify");
        api.MapGet("/public/verify/{recordId}", (string recordId, BlockchainService s, CancellationToken ct) => s.VerifyRecordAsync(recordId, ct)).WithTags("Verify");
        api.MapPost("/public/verify-file", async (HttpRequest req, BlockchainService s, CancellationToken ct) =>
        {
            var form = await req.ReadFormAsync(ct);
            var file = form.Files.FirstOrDefault() ?? throw new Internship.Domain.Exceptions.BadRequestException("Thiếu tệp");
            await using var st = file.OpenReadStream();
            return Results.Ok(await s.VerifyFileAsync(form["recordId"].ToString(), st, ct));
        }).DisableAntiforgery().WithTags("Verify");
        api.MapGet("/public/periods", (PeriodService s, CancellationToken ct) => s.ListPublicAsync(ct)).WithTags("Public");
        api.MapGet("/public/portal", async (PortalService s, CancellationToken ct) =>
            Results.Bytes(await s.GetPublicJsonAsync(ct), "application/json; charset=utf-8")).WithTags("Public");
    }

    private static void MapAccount(RouteGroupBuilder g)
    {
        g.MapGet("/me", (AuthService s, CancellationToken ct) => s.MeAsync(ct)).WithTags("Account");
        g.MapPost("/me/change-password", async (ChangePasswordRequest r, AuthService s, CancellationToken ct) => { await s.ChangePasswordAsync(r, ct); return Results.NoContent(); }).WithTags("Account");
        g.MapPut("/me/student-profile", async (UpdateStudentProfileRequest r, AccountService s, CancellationToken ct) => { await s.UpdateStudentProfileAsync(r, ct); return Results.NoContent(); })
            .RequireAuthorization(p => p.RequireRole(Student)).WithTags("Account");

        var admin = g.MapGroup("/admin").RequireAuthorization(p => p.RequireRole(Admin)).WithTags("Admin");
        admin.MapGet("/users", (Role? role, UserStatus? status, string? q, int? page, int? pageSize, AccountService s, CancellationToken ct) => s.ListUsersAsync(role, q, page ?? 1, pageSize ?? 50, ct, status));
        admin.MapPost("/users/import-students", (List<ImportStudentRow> rows, AccountService s, CancellationToken ct) => s.ImportStudentsAsync(rows, ct));
        admin.MapPost("/users/import-lecturers", (List<ImportLecturerRow> rows, AccountService s, CancellationToken ct) => s.ImportLecturersAsync(rows, ct));
        admin.MapPut("/users/{id:guid}/status", async (Guid id, [FromBody] StatusBody b, AccountService s, CancellationToken ct) => { await s.SetStatusAsync(id, b.Status, ct); return Results.NoContent(); });
        admin.MapGet("/audit-logs", (string? action, string? entityType, string? entityId, int? page, int? pageSize, AdminService s, CancellationToken ct) => s.AuditAsync(action, entityType, entityId, page ?? 1, pageSize ?? 50, ct));
        admin.MapGet("/stats", (Guid? periodId, DashboardService s, CancellationToken ct) => s.AdminAsync(periodId, ct));
        admin.MapGet("/email-outbox/failed", (int? take, AdminService s, CancellationToken ct) => s.FailedEmailDeliveriesAsync(take ?? 50, ct));
        admin.MapPost("/email-outbox/{id:guid}/retry", async (Guid id, AdminService s, CancellationToken ct) =>
        {
            await s.RetryFailedEmailDeliveryAsync(id, ct);
            return Results.NoContent();
        });
        admin.MapGet("/lecturers", async (Internship.Application.Abstractions.IAppDbContext db, CancellationToken ct) =>
            await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
                db.Lecturers.Select(l => new { l.UserId, l.LecturerCode, l.User.FullName, l.User.Email, l.Department, l.Specialization, l.AvatarUrl, l.MaxStudents }), ct));
        admin.MapGet("/news", (PortalService s, CancellationToken ct) => s.ListNewsAsync(ct));
        admin.MapPost("/news", (PortalNewsRequest r, PortalService s, CancellationToken ct) => s.CreateNewsAsync(r, ct));
        admin.MapPut("/news/{id:guid}", (Guid id, PortalNewsRequest r, PortalService s, CancellationToken ct) => s.UpdateNewsAsync(id, r, ct));
        admin.MapDelete("/news/{id:guid}", async (Guid id, PortalService s, CancellationToken ct) => { await s.DeleteNewsAsync(id, ct); return Results.NoContent(); });
        admin.MapGet("/gallery", (PortalService s, CancellationToken ct) => s.ListGalleryAsync(ct));
        admin.MapPost("/gallery", (GalleryPhotoRequest r, PortalService s, CancellationToken ct) => s.CreatePhotoAsync(r, ct));
        admin.MapPut("/gallery/{id:guid}", (Guid id, GalleryPhotoRequest r, PortalService s, CancellationToken ct) => s.UpdatePhotoAsync(id, r, ct));
        admin.MapDelete("/gallery/{id:guid}", async (Guid id, PortalService s, CancellationToken ct) => { await s.DeletePhotoAsync(id, ct); return Results.NoContent(); });
    }

    private static void MapPeriods(RouteGroupBuilder g)
    {
        var p = g.MapGroup("/periods").WithTags("Periods");
        p.MapGet("", (PeriodStatus? status, PeriodService s, CancellationToken ct) => s.ListAsync(status, ct));
        p.MapGet("/{id:guid}", (Guid id, PeriodService s, CancellationToken ct) => s.GetAsync(id, ct));
        p.MapGet("/{id:guid}/eligibility", (Guid id, Internship.Application.Abstractions.ICurrentUserService me, PeriodService s, CancellationToken ct) =>
            s.CheckEligibilityAsync(me.GetRequiredUserId(), id, ct)).RequireAuthorization(x => x.RequireRole(Student));
        p.MapPost("", (PeriodRequest r, PeriodService s, CancellationToken ct) => s.CreateAsync(r, ct)).RequireAuthorization(x => x.RequireRole(Admin));
        p.MapPut("/{id:guid}", (Guid id, PeriodRequest r, PeriodService s, CancellationToken ct) => s.UpdateAsync(id, r, ct)).RequireAuthorization(x => x.RequireRole(Admin));
        p.MapPost("/{id:guid}/open", async (Guid id, PeriodService s, CancellationToken ct) => { await s.OpenAsync(id, ct); return Results.NoContent(); }).RequireAuthorization(x => x.RequireRole(Admin));
        p.MapPost("/{id:guid}/close", async (Guid id, PeriodService s, CancellationToken ct) => { await s.CloseAsync(id, ct); return Results.NoContent(); }).RequireAuthorization(x => x.RequireRole(Admin));
        p.MapPost("/{id:guid}/auto-assign", (Guid id, InternshipService s, CancellationToken ct) => s.AutoAssignAsync(id, ct)).RequireAuthorization(x => x.RequireRole(Admin));
        p.MapGet("/{id:guid}/unregistered", (Guid id, InternshipService s, CancellationToken ct) => s.UnregisteredAsync(id, ct)).RequireAuthorization(x => x.RequireRole(Admin));
        p.MapPost("/{id:guid}/publish-scores", async (Guid id, EvaluationService s, CancellationToken ct) => new { published = await s.PublishPeriodAsync(id, ct) }).RequireAuthorization(x => x.RequireRole(Admin));
    }

    private static void MapCompanies(RouteGroupBuilder g)
    {
        var c = g.MapGroup("/companies").WithTags("Companies");
        c.MapGet("", (CompanyVerifyStatus? status, string? q, int? page, int? pageSize, CompanyService s, CancellationToken ct) => s.ListAsync(status, q, page ?? 1, pageSize ?? 50, ct)).RequireAuthorization(x => x.RequireRole(Admin));
        c.MapGet("/me", (CompanyService s, CancellationToken ct) => s.GetMineAsync(ct)).RequireAuthorization(x => x.RequireRole(Company));
        c.MapPut("/me", (UpdateCompanyRequest r, CompanyService s, CancellationToken ct) => s.UpdateMineAsync(r, ct)).RequireAuthorization(x => x.RequireRole(Company));
        c.MapGet("/me/members", (CompanyService s, CancellationToken ct) => s.MembersAsync(ct)).RequireAuthorization(x => x.RequireRole(Company));
        c.MapPost("/me/members", (InviteMemberRequest r, CompanyService s, CancellationToken ct) => s.InviteMemberAsync(r, ct)).RequireAuthorization(x => x.RequireRole(Company));
        c.MapGet("/{id:guid}", (Guid id, CompanyService s, CancellationToken ct) => s.GetAsync(id, ct));
        c.MapPost("/{id:guid}/verify", (Guid id, VerifyDecisionRequest r, CompanyService s, CancellationToken ct) => s.VerifyAsync(id, r, ct)).RequireAuthorization(x => x.RequireRole(Admin));
        c.MapPost("/{id:guid}/lock", async (Guid id, [FromBody] RejectRequest r, CompanyService s, CancellationToken ct) => { await s.LockAsync(id, r.Reason, ct); return Results.NoContent(); }).RequireAuthorization(x => x.RequireRole(Admin));
    }

    private static void MapJobs(RouteGroupBuilder api)
    {
        var j = api.MapGroup("/job-posts").WithTags("JobPosts");
        // Công khai: danh sách và chi tiết tin (không cần đăng nhập)
        j.MapGet("", (string? q, string? major, string? location, WorkMode? workMode, InternshipType? type, Guid? periodId, Guid? companyId, InternshipType? internshipType, string? sort, int? page, int? pageSize, JobPostService s, CancellationToken ct) =>
            s.SearchPublicAsync(new JobPostFilter(q, major, location, workMode, internshipType ?? type, periodId, companyId, sort), page ?? 1, pageSize ?? 20, ct));
        j.MapGet("/majors", (JobPostService s, CancellationToken ct) => s.PublicMajorsAsync(ct));
        j.MapGet("/{id:guid}", (Guid id, JobPostService s, CancellationToken ct) => s.GetAsync(id, ct));

        var co = j.MapGroup("").RequireAuthorization(p => p.RequireRole(Company));
        co.MapGet("/mine", (JobPostStatus? status, JobPostService s, CancellationToken ct) => s.ListMineAsync(status, ct));
        co.MapPost("", (JobPostRequest r, JobPostService s, CancellationToken ct) => s.CreateAsync(r, ct));
        co.MapPut("/{id:guid}", (Guid id, JobPostRequest r, JobPostService s, CancellationToken ct) => s.UpdateAsync(id, r, ct));
        co.MapPost("/{id:guid}/clone", (Guid id, Guid? periodId, JobPostService s, CancellationToken ct) => s.CloneAsync(id, ct, periodId));
        co.MapPost("/{id:guid}/submit", async (Guid id, JobPostService s, CancellationToken ct) => { await s.SubmitAsync(id, ct); return Results.NoContent(); });
        co.MapPost("/{id:guid}/close", async (Guid id, JobPostService s, CancellationToken ct) => { await s.CloseAsync(id, ct); return Results.NoContent(); });

        var ad = j.MapGroup("").RequireAuthorization(p => p.RequireRole(Admin));
        ad.MapGet("/pending", (JobPostService s, CancellationToken ct) => s.ListPendingAsync(ct));
        ad.MapPost("/{id:guid}/approve", async (Guid id, JobPostService s, CancellationToken ct) => { await s.ApproveAsync(id, ct); return Results.NoContent(); });
        ad.MapPost("/{id:guid}/reject", async (Guid id, RejectRequest r, JobPostService s, CancellationToken ct) => { await s.RejectAsync(id, r, ct); return Results.NoContent(); });
    }

    private static void MapApplications(RouteGroupBuilder g)
    {
        var a = g.MapGroup("/applications").WithTags("Applications");
        a.MapGet("/{id:guid}/history", (Guid id, ApplicationService s, CancellationToken ct) => s.HistoryAsync(id, ct))
            .RequireAuthorization(p => p.RequireRole(Student, Company));
        var sv = a.MapGroup("").RequireAuthorization(p => p.RequireRole(Student));
        sv.MapPost("", (ApplyRequest r, ApplicationService s, CancellationToken ct) => s.ApplyAsync(r, ct));
        sv.MapGet("/mine", (ApplicationService s, CancellationToken ct) => s.ListMineAsync(ct));
        sv.MapPost("/{id:guid}/withdraw", async (Guid id, ApplicationService s, CancellationToken ct) => { await s.WithdrawAsync(id, ct); return Results.NoContent(); });
        sv.MapPost("/{id:guid}/accept", async (Guid id, ApplicationService s, CancellationToken ct) => new { internshipId = await s.AcceptOfferAsync(id, ct) });
        sv.MapPost("/{id:guid}/decline", async (Guid id, [FromBody] RejectRequest? r, ApplicationService s, CancellationToken ct) => { await s.DeclineOfferAsync(id, ct, r?.Reason); return Results.NoContent(); });

        var co = a.MapGroup("").RequireAuthorization(p => p.RequireRole(Company));
        co.MapGet("/company", (Guid? jobPostId, ApplicationStatus? status, string? major, string? skill, ApplicationService s, CancellationToken ct) => s.ListForCompanyAsync(jobPostId, status, major, skill, ct));
        co.MapPost("/{id:guid}/decision", (Guid id, ApplicationDecisionRequest r, ApplicationService s, CancellationToken ct) => s.DecideAsync(id, r, ct));
    }

    private static void MapInternships(RouteGroupBuilder g)
    {
        var i = g.MapGroup("/internships").WithTags("Internships");
        i.MapGet("", (Guid? periodId, InternshipStatus? status, Guid? lecturerId, string? q, int? page, int? pageSize, InternshipService s, CancellationToken ct) =>
            s.ListAsync(new InternshipFilter(periodId, status, lecturerId, q), page ?? 1, pageSize ?? 50, ct));
        i.MapGet("/{id:guid}", (Guid id, InternshipService s, CancellationToken ct) => s.GetAsync(id, ct));

        var sv = i.MapGroup("").RequireAuthorization(p => p.RequireRole(Student));
        sv.MapPost("", (InternshipRequest r, InternshipService s, CancellationToken ct) => s.SaveAsync(null, r, ct));
        sv.MapPut("/{id:guid}", (Guid id, InternshipRequest r, InternshipService s, CancellationToken ct) => s.SaveAsync(id, r, ct));
        sv.MapPost("/{id:guid}/change-requests", (Guid id, CreateChangeRequest r, InternshipService s, CancellationToken ct) => s.CreateChangeRequestAsync(id, r, ct));

        i.MapPost("/{id:guid}/mentor/{mentorId:guid}", async (Guid id, Guid mentorId, InternshipService s, CancellationToken ct) => { await s.AssignMentorAsync(id, mentorId, ct); return Results.NoContent(); })
            .RequireAuthorization(p => p.RequireRole(Company));

        var ad = i.MapGroup("").RequireAuthorization(p => p.RequireRole(Admin));
        ad.MapPost("/{id:guid}/approve", (Guid id, ReviewRequest r, InternshipService s, CancellationToken ct) => s.ApproveAsync(id, r, ct));
        ad.MapPost("/approve-batch", async ([FromBody] List<Guid> ids, InternshipService s, CancellationToken ct) => new { approved = await s.ApproveBatchAsync(ids, ct) });
        ad.MapPost("/{id:guid}/reject", (Guid id, ReviewRequest r, InternshipService s, CancellationToken ct) => s.RejectAsync(id, r, false, ct));
        ad.MapPost("/{id:guid}/request-revision", (Guid id, ReviewRequest r, InternshipService s, CancellationToken ct) => s.RejectAsync(id, r, true, ct));
        ad.MapPost("/{id:guid}/assign", (Guid id, AssignRequest r, InternshipService s, CancellationToken ct) => s.AssignAsync(id, r, ct));
        ad.MapPost("/{id:guid}/assign-company", (Guid id, AssignCompanyRequest r, InternshipService s, CancellationToken ct) => s.AssignCompanyAsync(id, r, ct));
        ad.MapPost("/{id:guid}/cancel", async (Guid id, [FromBody] RejectRequest r, InternshipService s, CancellationToken ct) => { await s.CancelAsync(id, r.Reason, ct); return Results.NoContent(); });

        var cr = g.MapGroup("/change-requests").WithTags("Internships");
        cr.MapGet("", (InternshipService s, CancellationToken ct) => s.ListChangeRequestsAsync(ct))
            .RequireAuthorization(p => p.RequireRole(Student, Lecturer, Admin));
        cr.MapPost("/{id:guid}/decision", async (Guid id, ChangeDecisionRequest r, InternshipService s, CancellationToken ct) => { await s.DecideChangeRequestAsync(id, r, ct); return Results.NoContent(); })
            .RequireAuthorization(p => p.RequireRole(Lecturer, Admin));
    }

    private static void MapTracking(RouteGroupBuilder g)
    {
        var t = g.MapGroup("/internships/{id:guid}").WithTags("Tracking");
        t.MapGet("/logs", (Guid id, TrackingService s, CancellationToken ct) => s.ListLogsAsync(id, ct));
        t.MapPost("/logs", (Guid id, WeeklyLogRequest r, TrackingService s, CancellationToken ct) => s.SubmitLogAsync(id, r, ct)).RequireAuthorization(p => p.RequireRole(Student));
        t.MapGet("/reports", (Guid id, TrackingService s, CancellationToken ct) => s.ListReportsAsync(id, ct));
        t.MapGet("/meetings", (Guid id, TrackingService s, CancellationToken ct) => s.ListMeetingsAsync(id, ct));
        t.MapPost("/feedback", async (Guid id, FeedbackRequest r, TrackingService s, CancellationToken ct) => { await s.SubmitFeedbackAsync(id, r, ct); return Results.NoContent(); }).RequireAuthorization(p => p.RequireRole(Student));

        g.MapPost("/reports", (ReportRequest r, TrackingService s, CancellationToken ct) => s.SubmitReportAsync(r, ct)).RequireAuthorization(p => p.RequireRole(Student)).WithTags("Tracking");
        g.MapPost("/reports/{id:guid}/review", (Guid id, ReportReviewRequest r, TrackingService s, CancellationToken ct) => s.ReviewReportAsync(id, r, ct)).RequireAuthorization(p => p.RequireRole(Lecturer)).WithTags("Tracking");
        g.MapPost("/meetings", async (MeetingRequest r, TrackingService s, CancellationToken ct) => new { id = await s.CreateMeetingAsync(r, ct) }).RequireAuthorization(p => p.RequireRole(Lecturer)).WithTags("Tracking");
        g.MapPut("/meetings/{id:guid}", (Guid id, UpdateMeetingRequest r, TrackingService s, CancellationToken ct) => s.UpdateMeetingAsync(id, r, ct)).RequireAuthorization(p => p.RequireRole(Lecturer, Admin)).WithTags("Tracking");

        var logs = g.MapGroup("/logs").WithTags("Tracking");
        logs.MapGet("/pending", (TrackingService s, CancellationToken ct) => s.PendingLogsForLecturerAsync(ct)).RequireAuthorization(p => p.RequireRole(Lecturer));
        logs.MapPost("/{id:guid}/review", (Guid id, LogReviewRequest r, TrackingService s, CancellationToken ct) => s.ReviewLogAsync(id, r, ct)).RequireAuthorization(p => p.RequireRole(Lecturer));
        logs.MapPost("/{id:guid}/mentor-confirm", async (Guid id, MentorConfirmRequest r, TrackingService s, CancellationToken ct) => { await s.MentorConfirmAsync(id, r, ct); return Results.NoContent(); }).RequireAuthorization(p => p.RequireRole(Company));
        g.MapGet("/lagging-students", (TrackingService s, CancellationToken ct) => s.LaggingAsync(ct)).RequireAuthorization(p => p.RequireRole(Lecturer, Admin)).WithTags("Tracking");
    }

    private static void MapEvaluations(RouteGroupBuilder g)
    {
        var e = g.MapGroup("/evaluations").WithTags("Evaluations");
        e.MapGet("/template/{role}", (EvaluatorRole role) => EvaluationService.TemplateFor(role));
        e.MapGet("/internship/{id:guid}", (Guid id, EvaluationService s, CancellationToken ct) => s.ListAsync(id, ct));
        e.MapPost("", (EvaluationRequest r, EvaluationService s, CancellationToken ct) => s.SaveAsync(r, ct)).RequireAuthorization(p => p.RequireRole(Company, Lecturer, Admin));
        var ad = e.MapGroup("").RequireAuthorization(p => p.RequireRole(Admin));
        ad.MapPost("/internship/{id:guid}/finalize", (Guid id, EvaluationService s, CancellationToken ct) => s.FinalizeAsync(id, ct));
        ad.MapPost("/internship/{id:guid}/publish", async (Guid id, EvaluationService s, CancellationToken ct) => { await s.PublishOneAsync(id, ct); return Results.NoContent(); });
        ad.MapPost("/internship/{id:guid}/unlock", async (Guid id, UnlockRequest r, EvaluationService s, CancellationToken ct) => { await s.UnlockAsync(id, r, ct); return Results.NoContent(); });
    }

    private static void MapBlockchain(RouteGroupBuilder api)
    {
        var b = api.MapGroup("/certificates").WithTags("Blockchain").RequireAuthorization();
        b.MapGet("", (BlockchainRecordStatus? status, BlockchainService s, CancellationToken ct) => s.ListAsync(status, ct));
        b.MapGet("/{id:guid}/download", async (Guid id, BlockchainService s, CancellationToken ct) =>
        {
            var (stream, name) = await s.DownloadAsync(id, ct);
            return Results.File(stream, "application/json", name);
        });
        var ad = b.MapGroup("").RequireAuthorization(p => p.RequireRole(Admin));
        ad.MapPost("/issue/{internshipId:guid}", (Guid internshipId, BlockchainService s, CancellationToken ct) => s.IssueCertificateAsync(internshipId, ct));
        ad.MapPost("/issue-batch/{periodId:guid}", async (Guid periodId, BlockchainService s, CancellationToken ct) => new { issued = await s.IssueBatchAsync(periodId, ct) });
        ad.MapPost("/anchor/{internshipId:guid}/{type}", (Guid internshipId, BlockchainRecordType type, BlockchainService s, CancellationToken ct) => s.AnchorHashAsync(internshipId, type, ct));
        ad.MapPost("/{id:guid}/retry", async (Guid id, BlockchainService s, CancellationToken ct) => { await s.RetryAsync(id, ct); return Results.NoContent(); });
        ad.MapPost("/{id:guid}/revoke", (Guid id, RevokeRequest r, BlockchainService s, CancellationToken ct) => s.RevokeAsync(id, r, ct));
        // Kích hoạt xử lý hàng đợi thủ công (ngoài BlockchainWorker chạy nền mỗi 15 giây).
        ad.MapPost("/process-queue", async (BlockchainService s, CancellationToken ct) => new { confirmed = await s.ProcessQueueAsync(ct) });
        ad.MapGet("/issuers", (BlockchainService s, CancellationToken ct) => s.IssuersAsync(ct));
        ad.MapPost("/issuers", (GrantIssuerRequest r, BlockchainService s, CancellationToken ct) => s.GrantIssuerAsync(r, ct));
        ad.MapPost("/issuers/{id:guid}/revoke", async (Guid id, [FromBody] RejectRequest r, BlockchainService s, CancellationToken ct) => { await s.RevokeIssuerAsync(id, r.Reason, ct); return Results.NoContent(); });
    }

    // ---- RAG Chatbot: công khai cho Khách, tự nhận vai trò nếu có JWT ----
    private static void MapChat(RouteGroupBuilder api)
    {
        var c = api.MapGroup("/chat").WithTags("Chatbot").AllowAnonymous();
        c.MapPost("/sessions", (RagChatService s, CancellationToken ct) => s.CreateSessionAsync(ct));
        c.MapGet("/sessions", (RagChatService s, CancellationToken ct) => s.ListMineAsync(ct)).RequireAuthorization();
        c.MapGet("/sessions/{id:guid}/messages", (Guid id, RagChatService s, CancellationToken ct) => s.GetMessagesAsync(id, ct));
        c.MapPost("/sessions/{id:guid}/messages", (Guid id, SendChatMessageRequest r, RagChatService s, CancellationToken ct) => s.SendAsync(id, r, ct));
    }

    // ---- Quản trị kho tri thức (Giáo vụ) ----
    private static void MapKnowledgeBase(RouteGroupBuilder g)
    {
        var kb = g.MapGroup("/admin/kb").WithTags("KnowledgeBase").RequireAuthorization(p => p.RequireRole(Admin));
        kb.MapGet("/documents", (KnowledgeBaseService s, CancellationToken ct) => s.ListAsync(ct));
        kb.MapGet("/documents/{id:guid}", (Guid id, KnowledgeBaseService s, CancellationToken ct) => s.GetAsync(id, ct));
        kb.MapPost("/documents", (KbDocumentRequest r, KnowledgeBaseService s, CancellationToken ct) => s.CreateAsync(r, ct));
        kb.MapPost("/documents/upload", async (HttpRequest req, KnowledgeBaseService s, CancellationToken ct) =>
        {
            var form = await req.ReadFormAsync(ct);
            var file = form.Files.FirstOrDefault() ?? throw new Internship.Domain.Exceptions.BadRequestException("Thiếu tệp");
            var roles = form["visibilityRoles"].SelectMany(v => (v ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToList();
            var meta = new KbDocumentRequest(form["title"].ToString(), form["category"].ToString() is { Length: > 0 } cat ? cat : "Hướng dẫn",
                roles.Count > 0 ? roles : null, form["summary"].ToString(), null, file.FileName, true);
            await using var st = file.OpenReadStream();
            return Results.Ok(await s.UploadAsync(st, file.FileName, file.Length, meta, ct));
        }).DisableAntiforgery();
        kb.MapPut("/documents/{id:guid}", (Guid id, KbDocumentRequest r, KnowledgeBaseService s, CancellationToken ct) => s.UpdateAsync(id, r, ct));
        kb.MapPatch("/documents/{id:guid}", (Guid id, KbActiveRequest r, KnowledgeBaseService s, CancellationToken ct) => s.SetActiveAsync(id, r.IsActive, ct));
        kb.MapDelete("/documents/{id:guid}", async (Guid id, KnowledgeBaseService s, CancellationToken ct) => { await s.DeleteAsync(id, ct); return Results.NoContent(); });
        kb.MapPost("/reindex", async (KnowledgeBaseService s, CancellationToken ct) => new { documents = await s.ReindexAllAsync(ct) });
        kb.MapGet("/search", (string q, string? role, KnowledgeBaseService s, CancellationToken ct) => s.SearchAsync(q, role, ct));
        kb.MapGet("/stats", (KnowledgeBaseService s, CancellationToken ct) => s.StatsAsync(ct));
        kb.MapGet("/analytics", (KnowledgeBaseService s, CancellationToken ct) => s.AnalyticsAsync(ct));
        kb.MapPost("/benchmark", (KnowledgeBaseService s, CancellationToken ct) => s.BenchmarkAsync(ct));
    }

    // ---- OCR & Vision P1 (Giấy tiếp nhận, GPKD, PDF scan RAG) ----
    private static void MapExtractions(RouteGroupBuilder g)
    {
        var ex = g.MapGroup("/extractions").WithTags("Extractions");
        ex.MapPost("", (CreateExtractionRequest r, DocumentExtractionService s, CancellationToken ct) => s.CreateAsync(r, ct));
        ex.MapGet("/stats", (DocumentExtractionService s, CancellationToken ct) => s.StatsAsync(ct))
            .RequireAuthorization(p => p.RequireRole(Admin));
        ex.MapGet("/{id:guid}", (Guid id, DocumentExtractionService s, CancellationToken ct) => s.GetAsync(id, ct));
        ex.MapGet("/entity/{entityType}/{entityId:guid}", async (string entityType, Guid entityId, DocumentExtractionService s, CancellationToken ct) =>
        {
            var dto = await s.GetLatestForEntityAsync(entityType, entityId, ct);
            return dto is null ? Results.NoContent() : Results.Ok(dto);
        });
        ex.MapPost("/{id:guid}/final", (Guid id, RecordFinalExtractionRequest r, DocumentExtractionService s, CancellationToken ct) => s.RecordFinalAsync(id, r, ct));

        g.MapPost("/admin/companies/{id:guid}/extract-proof", async (Guid id, DocumentExtractionService s, CancellationToken ct) =>
        {
            var jobId = await s.TryCreateForCompanyProofAsync(id, ct);
            return jobId is null ? Results.NotFound(new { message = "Doanh nghiệp chưa có tệp giấy phép để quét." }) : Results.Ok(new { jobId });
        }).RequireAuthorization(p => p.RequireRole(Admin)).WithTags("Extractions");

        g.MapPost("/admin/kb/documents/{id:guid}/ocr", (Guid id, DocumentExtractionService s, CancellationToken ct) => s.CreateForKbDocumentAsync(id, ct))
            .RequireAuthorization(p => p.RequireRole(Admin)).WithTags("KnowledgeBase");
        g.MapPost("/admin/kb/documents/{id:guid}/approve-ocr", (Guid id, ApproveKbOcrRequest r, DocumentExtractionService s, CancellationToken ct) => s.ApproveKbOcrAsync(id, r, ct))
            .RequireAuthorization(p => p.RequireRole(Admin)).WithTags("KnowledgeBase");
    }

    private static void MapMisc(RouteGroupBuilder g)
    {
        var n = g.MapGroup("/notifications").WithTags("Notifications");
        n.MapGet("", async (bool? unreadOnly, int? take, NotificationService s, CancellationToken ct) =>
        { var (items, unread) = await s.ListAsync(unreadOnly ?? false, take ?? 50, ct); return new { items, unread }; });
        n.MapPost("/read", async (NotificationService s, CancellationToken ct) => { await s.MarkReadAsync(null, ct); return Results.NoContent(); });
        n.MapPost("/{id:guid}/read", async (Guid id, NotificationService s, CancellationToken ct) => { await s.MarkReadAsync(id, ct); return Results.NoContent(); });
        n.MapPost("/broadcast", async (BroadcastRequest r, NotificationService s, CancellationToken ct) => new { sent = await s.BroadcastToMyStudentsAsync(r, ct) }).RequireAuthorization(p => p.RequireRole(Lecturer, Admin));

        var d = g.MapGroup("/dashboard").WithTags("Dashboard");
        d.MapGet("/student", (DashboardService s, CancellationToken ct) => s.StudentAsync(ct)).RequireAuthorization(p => p.RequireRole(Student));
        d.MapGet("/lecturer", (DashboardService s, CancellationToken ct) => s.LecturerAsync(ct)).RequireAuthorization(p => p.RequireRole(Lecturer));
        d.MapGet("/company", (DashboardService s, CancellationToken ct) => s.CompanyAsync(ct)).RequireAuthorization(p => p.RequireRole(Company));

        var f = g.MapGroup("/files").WithTags("Files");
        f.MapPost("", async (HttpRequest req, [FromQuery] string? category, FileService s, CancellationToken ct) =>
        {
            // A business registering its first account has no JWT yet.
            var registration = string.Equals(category?.Trim(), "company", StringComparison.OrdinalIgnoreCase);
            if (!registration && req.HttpContext.User.Identity?.IsAuthenticated != true) return Results.Unauthorized();
            if (!req.HasFormContentType) return Results.BadRequest();
            if (registration && req.ContentLength is > 6 * 1024 * 1024)
                throw new Internship.Domain.Exceptions.BadRequestException("Giấy phép không được vượt quá 5 MB");
            var form = await req.ReadFormAsync(ct);
            var file = form.Files.FirstOrDefault() ?? throw new Internship.Domain.Exceptions.BadRequestException("Thiếu tệp");
            await using var st = file.OpenReadStream();
            var anonymousOk = registration;
            return Results.Ok(await s.UploadAsync(st, file.FileName, file.Length, category ?? string.Empty, ct, anonymousOk));
        }).AllowAnonymous().RequireRateLimiting("RegistrationProof").DisableAntiforgery();
        f.MapGet("/{id:guid}", async (Guid id, FileService s, CancellationToken ct) =>
        {
            var (stream, name, contentType) = await s.OpenWithContentTypeAsync(id, ct);
            return Results.File(stream, contentType, name);
        });

        var forms = g.MapGroup("/forms").WithTags("Forms");
        forms.MapGet("", (AdminService s, CancellationToken ct) => s.FormsAsync(ct));
        forms.MapPost("", (FormTemplateRequest r, AdminService s, CancellationToken ct) => s.AddFormAsync(r, ct)).RequireAuthorization(p => p.RequireRole(Admin));
    }
}

public sealed record StatusBody(UserStatus Status);
