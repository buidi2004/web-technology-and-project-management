using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using InternshipEntity = Internship.Domain.Entities.Internship;

namespace Internship.Application.UnitTests.Evaluation;

/// <summary>Unit Test cho EvaluationService thuộc TV5: Rubric, RBAC, BR-14, BR-15, BR-16, BR-19, BR-27, BR-28.</summary>
public class EvaluationServiceTests
{
    private sealed record Ctx(
        AppDbContext Db,
        FakeCurrentUser Me,
        FakeTimeProvider Clock,
        FakeChain Chain,
        FileService Files,
        EvaluationService Evals,
        BlockchainService Blockchain,
        User Admin,
        User StudentUser,
        StudentProfile Student,
        User LecturerUser,
        User ReviewerUser,
        User CompanyUser,
        Company Company,
        InternshipPeriod Period,
        InternshipEntity Internship);

    private static async Task<Ctx> CreateAsync(InternshipType type = InternshipType.Tttn, InternshipStatus status = InternshipStatus.Grading)
    {
        var startUtc = new DateTimeOffset(2027, 3, 21, 9, 0, 0, TimeSpan.Zero);
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var clock = new FakeTimeProvider(startUtc);
        var notifier = new Notifier(db, me);
        var storage = new MemoryStorage();
        var files = new FileService(db, me, storage, TestDb.CreateInternshipService(db, me));
        var periods = new PeriodService(db, notifier, clock, me);
        var internships = new InternshipService(db, me, notifier, periods, clock);
        var evals = new EvaluationService(db, me, notifier, internships, files, clock);
        var chain = new FakeChain();
        var blockchain = new BlockchainService(db, me, notifier, chain, storage, clock, files);

        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        db.Users.Add(admin);
        var (uSv, sv) = TestDb.AddStudent(db, "SV501");
        var (uGv, _) = TestDb.AddLecturer(db, "GV501");
        var (uPb, _) = TestDb.AddLecturer(db, "GV502");
        var (co, uCo, _) = TestDb.AddCompany(db, "FPT Software", "0102100740");

        var period = new InternshipPeriod
        {
            Name = type == InternshipType.Ttcs ? "TTCS TV5" : "TTTN TV5",
            Type = type,
            Status = PeriodStatus.Open,
            RegisterStart = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            RegisterEnd = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc),
            StartDate = new DateTime(2027, 1, 4, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 3, 15, 0, 0, 0, DateTimeKind.Utc),
            ReportDeadline = new DateTime(2027, 3, 20, 0, 0, 0, DateTimeKind.Utc),
            GradingDeadline = new DateTime(2027, 3, 28, 0, 0, 0, DateTimeKind.Utc)
        };
        period.SetConfig(PeriodConfig.DefaultFor(type));
        db.Periods.Add(period);

        var internship = TestDb.AddInternship(db, period, sv, status);
        internship.CompanyId = co.Id;
        internship.Company = co;
        internship.CompanyName = co.Name;
        internship.LecturerId = uGv.Id;
        internship.ReviewerId = type == InternshipType.Tttn ? uPb.Id : null;
        internship.StartDate = period.StartDate;
        internship.EndDate = period.EndDate;

        db.Reports.Add(new ReportSubmission
        {
            InternshipId = internship.Id,
            Type = ReportType.FinalReport,
            FileUrl = "/api/files/report-final",
            FileName = "bao-cao-cuoi.pdf",
            FileSizeBytes = 1024,
            FileSha256 = new string('1', 64),
            Status = ReportStatus.Submitted
        });

        await db.SaveChangesAsync();
        return new Ctx(db, me, clock, chain, files, evals, blockchain, admin, uSv, sv, uGv, uPb, uCo, co, period, internship);
    }

    private static List<CriterionInput> UniformScores(EvaluatorRole role, decimal score) =>
        EvaluationService.TemplateFor(role).Select(t => new CriterionInput(t.Name, score)).ToList();

    [Theory]
    [InlineData(EvaluatorRole.Company)]
    [InlineData(EvaluatorRole.LecturerProcess)]
    [InlineData(EvaluatorRole.LecturerReport)]
    [InlineData(EvaluatorRole.Reviewer)]
    public void TemplateFor_all_roles_sum_to_100_percent(EvaluatorRole role)
    {
        var template = EvaluationService.TemplateFor(role);
        Assert.NotEmpty(template);
        Assert.Equal(100m, template.Sum(t => t.Weight));
    }

    [Fact]
    public async Task TemplateFor_and_SaveAsync_reject_invalid_evaluator_roles()
    {
        var invalidRole = (EvaluatorRole)999;
        Assert.Throws<BadRequestException>(() => EvaluationService.TemplateFor(invalidRole));

        var c = await CreateAsync();
        await Assert.ThrowsAsync<BadRequestException>(() => c.Evals.SaveAsync(new EvaluationRequest(
            c.Internship.Id, invalidRole, [], null, true, null), default));
    }

    [Fact]
    public async Task SaveAsync_rejects_signed_files_owned_by_another_user_and_previously_used_files()
    {
        var c = await CreateAsync();
        c.Me.UserId = c.CompanyUser.Id;
        c.Me.Role = Role.CompanyMember;

        var foreignOwner = new User { Email = "other@company.vn", Username = "other-owner", FullName = "Other", Role = Role.CompanyMember };
        var foreignFile = new Attachment
        {
            UploadedByUserId = foreignOwner.Id, Category = "evaluation", FileName = "foreign.pdf",
            StoredPath = "evaluation/foreign.pdf", ContentType = "application/pdf", SizeBytes = 10, Sha256Hash = new string('a', 64)
        };
        c.Db.Users.Add(foreignOwner);
        c.Db.Attachments.Add(foreignFile);
        await c.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<ForbiddenException>(() => c.Evals.SaveAsync(new EvaluationRequest(
            c.Internship.Id, EvaluatorRole.Company, UniformScores(EvaluatorRole.Company, 8m), null, false, foreignFile.Id), default));

        using var ms = new MemoryStream("signed-pdf-bytes"u8.ToArray());
        var ownedFile = await c.Files.UploadAsync(ms, "phieu.pdf", ms.Length, "evaluation", default);
        c.Db.Evaluations.Add(new Internship.Domain.Entities.Evaluation
        {
            InternshipId = c.Internship.Id, EvaluatorId = c.ReviewerUser.Id, EvaluatorRole = EvaluatorRole.Reviewer,
            SignedFileUrl = ownedFile.Url, CriteriaJson = "[]", Score = 0, IsDraft = true
        });
        await c.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<ConflictException>(() => c.Evals.SaveAsync(new EvaluationRequest(
            c.Internship.Id, EvaluatorRole.Company, UniformScores(EvaluatorRole.Company, 8m), null, false, ownedFile.Id), default));
    }

    [Fact]
    public async Task SaveAsync_draft_then_submit_locks_evaluation_updates_score_and_notifies_admin()
    {
        var c = await CreateAsync(InternshipType.Tttn);
        c.Me.UserId = c.CompanyUser.Id;
        c.Me.Role = Role.CompanyMember;

        // Upload phiếu đánh giá có ký tên (evaluation category)
        using var ms = new MemoryStream("signed-pdf-bytes"u8.ToArray());
        var signedFile = await c.Files.UploadAsync(ms, "phieu-dn.pdf", ms.Length, "evaluation", default);

        var draft = await c.Evals.SaveAsync(new EvaluationRequest(
            c.Internship.Id, EvaluatorRole.Company, UniformScores(EvaluatorRole.Company, 8.0m),
            "Nháp nhận xét", Submit: false, SignedFileAttachmentId: signedFile.Id), default);
        Assert.True(draft.IsDraft);
        Assert.False(draft.IsLocked);
        Assert.Equal($"/api/files/{signedFile.Id}", draft.SignedFileUrl);
        Assert.Null((await c.Db.Internships.SingleAsync(x => x.Id == c.Internship.Id)).CompanyScore);

        var submitted = await c.Evals.SaveAsync(new EvaluationRequest(
            c.Internship.Id, EvaluatorRole.Company, UniformScores(EvaluatorRole.Company, 9.0m),
            "Hoàn thành tốt", Submit: true, SignedFileAttachmentId: signedFile.Id), default);
        Assert.False(submitted.IsDraft);
        Assert.True(submitted.IsLocked);
        Assert.Equal(9.00m, submitted.Score);
        Assert.Equal(9.00m, (await c.Db.Internships.SingleAsync(x => x.Id == c.Internship.Id)).CompanyScore);

        // Chặn sửa khi đã khóa (BR-15)
        await Assert.ThrowsAsync<ConflictException>(() => c.Evals.SaveAsync(new EvaluationRequest(
            c.Internship.Id, EvaluatorRole.Company, UniformScores(EvaluatorRole.Company, 7.0m),
            "Thử sửa", Submit: true, null), default));

        Assert.Contains(await c.Db.Notifications.Where(n => n.UserId == c.Admin.Id).Select(n => n.Type).ToListAsync(),
            t => t == "EvaluationSubmitted");
    }

    [Fact]
    public async Task SaveAsync_blocks_company_before_window_and_blocks_foreign_company_IDOR()
    {
        var c = await CreateAsync(InternshipType.Tttn, InternshipStatus.Active);
        // Trước ngày kết thúc 20 ngày -> chưa mở cửa sổ 7 ngày
        c.Clock.SetUtcNow(new DateTimeOffset(c.Internship.EndDate.AddDays(-20)));
        c.Me.UserId = c.CompanyUser.Id;
        c.Me.Role = Role.CompanyMember;

        await Assert.ThrowsAsync<ConflictException>(() => c.Evals.SaveAsync(new EvaluationRequest(
            c.Internship.Id, EvaluatorRole.Company, UniformScores(EvaluatorRole.Company, 8.0m), null, true, null), default));

        // Doanh nghiệp khác không được chấm (IDOR)
        var (_, otherCoUser, _) = TestDb.AddCompany(c.Db, "Other Corp", "0999888777");
        await c.Db.SaveChangesAsync();
        c.Clock.SetUtcNow(new DateTimeOffset(c.Internship.EndDate.AddDays(-2)));
        c.Me.UserId = otherCoUser.Id;
        c.Me.Role = Role.CompanyMember;

        await Assert.ThrowsAsync<ForbiddenException>(() => c.Evals.SaveAsync(new EvaluationRequest(
            c.Internship.Id, EvaluatorRole.Company, UniformScores(EvaluatorRole.Company, 8.0m), null, true, null), default));
    }

    [Fact]
    public async Task SaveAsync_without_final_report_assigns_zero_with_note_for_report_and_reviewer()
    {
        var c = await CreateAsync(InternshipType.Tttn);
        c.Db.Reports.RemoveRange(c.Db.Reports);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = c.LecturerUser.Id;
        c.Me.Role = Role.Lecturer;
        var reportEval = await c.Evals.SaveAsync(new EvaluationRequest(
            c.Internship.Id, EvaluatorRole.LecturerReport, UniformScores(EvaluatorRole.LecturerReport, 8.5m),
            "Chấm cuối kỳ", true, null), default);

        Assert.Equal(0m, reportEval.Score);
        Assert.Contains("SV không nộp báo cáo", reportEval.Comment);
    }

    [Fact]
    public async Task SaveAsync_admin_override_for_missing_company_evaluation_records_audit_BR28()
    {
        var c = await CreateAsync(InternshipType.Tttn);
        // Quá GradingDeadline mà DN chưa nộp: không tự gán 0; CompanyScore vẫn null
        c.Clock.SetUtcNow(new DateTimeOffset(c.Period.GradingDeadline.AddDays(2)));
        Assert.Null((await c.Db.Internships.SingleAsync(x => x.Id == c.Internship.Id)).CompanyScore);

        c.Me.UserId = c.Admin.Id;
        c.Me.Role = Role.Admin;
        var overrideEval = await c.Evals.SaveAsync(new EvaluationRequest(
            c.Internship.Id, EvaluatorRole.Company, UniformScores(EvaluatorRole.Company, 7.5m),
            "Nhập điểm thay theo phiếu giấy đã ký (BR-28)", Submit: true, SignedFileAttachmentId: null), default);

        Assert.Equal(7.50m, overrideEval.Score);
        Assert.Equal(7.50m, (await c.Db.Internships.SingleAsync(x => x.Id == c.Internship.Id)).CompanyScore);
        Assert.Contains(await c.Db.AuditLogs.Select(a => a.Action).ToListAsync(), a => a == "AdminOverrideEvaluation");
    }

    [Fact]
    public async Task ListAsync_hides_scores_from_student_before_publish_and_scopes_roles_BR16()
    {
        var c = await CreateAsync(InternshipType.Tttn);
        c.Me.UserId = c.CompanyUser.Id; c.Me.Role = Role.CompanyMember;
        await c.Evals.SaveAsync(new EvaluationRequest(c.Internship.Id, EvaluatorRole.Company, UniformScores(EvaluatorRole.Company, 8.5m), "Tốt", true, null), default);

        c.Me.UserId = c.LecturerUser.Id; c.Me.Role = Role.Lecturer;
        await c.Evals.SaveAsync(new EvaluationRequest(c.Internship.Id, EvaluatorRole.LecturerReport, UniformScores(EvaluatorRole.LecturerReport, 8.0m), "Đạt", true, null), default);

        c.Me.UserId = c.ReviewerUser.Id; c.Me.Role = Role.Lecturer;
        await c.Evals.SaveAsync(new EvaluationRequest(c.Internship.Id, EvaluatorRole.Reviewer, UniformScores(EvaluatorRole.Reviewer, 7.5m), "Ổn", true, null), default);

        c.Me.UserId = c.Admin.Id; c.Me.Role = Role.Admin;
        await c.Evals.FinalizeAsync(c.Internship.Id, default);

        // Trước khi công bố: SV không thấy phiếu điểm (BR-16)
        c.Me.UserId = c.StudentUser.Id; c.Me.Role = Role.Student;
        Assert.Empty(await c.Evals.ListAsync(c.Internship.Id, default));

        // Doanh nghiệp chỉ thấy phiếu Company
        c.Me.UserId = c.CompanyUser.Id; c.Me.Role = Role.CompanyMember;
        var companyVisible = await c.Evals.ListAsync(c.Internship.Id, default);
        Assert.Single(companyVisible);
        Assert.Equal(EvaluatorRole.Company, companyVisible[0].EvaluatorRole);

        // GVPB chỉ thấy phiếu của mình
        c.Me.UserId = c.ReviewerUser.Id; c.Me.Role = Role.Lecturer;
        var reviewerVisible = await c.Evals.ListAsync(c.Internship.Id, default);
        Assert.Single(reviewerVisible);
        Assert.Equal(EvaluatorRole.Reviewer, reviewerVisible[0].EvaluatorRole);

        // Sau khi công bố: SV thấy đầy đủ 3 phiếu đã nộp
        c.Me.UserId = c.Admin.Id; c.Me.Role = Role.Admin;
        await c.Evals.PublishOneAsync(c.Internship.Id, default);

        c.Me.UserId = c.StudentUser.Id; c.Me.Role = Role.Student;
        var studentVisible = await c.Evals.ListAsync(c.Internship.Id, default);
        Assert.Equal(3, studentVisible.Count);
    }

    [Fact]
    public async Task FinalizeAsync_and_PublishPeriodAsync_enforce_missing_components_and_emit_EvaluationPublished()
    {
        var c = await CreateAsync(InternshipType.Ttcs);
        c.Me.UserId = c.Admin.Id; c.Me.Role = Role.Admin;

        // Thiếu toàn bộ điểm thành phần -> Conflict
        var missingEx = await Assert.ThrowsAsync<ConflictException>(() => c.Evals.FinalizeAsync(c.Internship.Id, default));
        Assert.Contains("Thiếu điểm thành phần", missingEx.Message);

        // Nộp đủ 3 thành phần TTCS (Company 40%, Process 20%, Report 40%)
        c.Me.UserId = c.CompanyUser.Id; c.Me.Role = Role.CompanyMember;
        await c.Evals.SaveAsync(new EvaluationRequest(c.Internship.Id, EvaluatorRole.Company, UniformScores(EvaluatorRole.Company, 8.0m), "OK", true, null), default);

        c.Me.UserId = c.LecturerUser.Id; c.Me.Role = Role.Lecturer;
        await c.Evals.SaveAsync(new EvaluationRequest(c.Internship.Id, EvaluatorRole.LecturerProcess, UniformScores(EvaluatorRole.LecturerProcess, 9.0m), "OK", true, null), default);
        await c.Evals.SaveAsync(new EvaluationRequest(c.Internship.Id, EvaluatorRole.LecturerReport, UniformScores(EvaluatorRole.LecturerReport, 8.5m), "OK", true, null), default);

        c.Me.UserId = c.Admin.Id; c.Me.Role = Role.Admin;
        var res = await c.Evals.FinalizeAsync(c.Internship.Id, default);
        // 0.4*8.0 + 0.2*9.0 + 0.4*8.5 = 3.2 + 1.8 + 3.4 = 8.4
        Assert.True(res.Passed);
        Assert.Equal(8.4m, res.FinalScore);

        var published = await c.Evals.PublishPeriodAsync(c.Period.Id, default);
        Assert.Equal(1, published);
        // Gọi lại lần 2 không công bố trùng
        Assert.Equal(0, await c.Evals.PublishPeriodAsync(c.Period.Id, default));

        var notif = await c.Db.Notifications.SingleAsync(n => n.UserId == c.StudentUser.Id && n.Type == "EvaluationPublished");
        Assert.Contains("8.4", notif.Message);
    }

    [Fact]
    public async Task UnlockAsync_requires_reason_blocks_active_cert_BR19_and_unlocks_with_audit_BR15()
    {
        var c = await CreateAsync(InternshipType.Tttn);
        c.Me.UserId = c.CompanyUser.Id; c.Me.Role = Role.CompanyMember;
        await c.Evals.SaveAsync(new EvaluationRequest(c.Internship.Id, EvaluatorRole.Company, UniformScores(EvaluatorRole.Company, 8.0m), "OK", true, null), default);
        c.Me.UserId = c.LecturerUser.Id; c.Me.Role = Role.Lecturer;
        await c.Evals.SaveAsync(new EvaluationRequest(c.Internship.Id, EvaluatorRole.LecturerReport, UniformScores(EvaluatorRole.LecturerReport, 8.0m), "OK", true, null), default);
        c.Me.UserId = c.ReviewerUser.Id; c.Me.Role = Role.Lecturer;
        await c.Evals.SaveAsync(new EvaluationRequest(c.Internship.Id, EvaluatorRole.Reviewer, UniformScores(EvaluatorRole.Reviewer, 8.0m), "OK", true, null), default);

        c.Me.UserId = c.Admin.Id; c.Me.Role = Role.Admin;
        await c.Evals.FinalizeAsync(c.Internship.Id, default);
        await c.Evals.PublishOneAsync(c.Internship.Id, default);

        // Thiếu lý do -> 400
        await Assert.ThrowsAsync<BadRequestException>(() => c.Evals.UnlockAsync(c.Internship.Id, new UnlockRequest("   "), default));

        // Có chứng nhận Blockchain hiệu lực -> chặn mở khóa cho đến khi thu hồi (BR-19)
        var cert = await c.Blockchain.IssueCertificateAsync(c.Internship.Id, default);
        await c.Blockchain.ProcessQueueAsync(default);
        await Assert.ThrowsAsync<ConflictException>(() => c.Evals.UnlockAsync(c.Internship.Id, new UnlockRequest("Phúc khảo điểm"), default));

        // Thu hồi chứng nhận rồi mở khóa -> thành công, ghi AuditLog & UnlockReason (BR-15)
        await c.Blockchain.RevokeAsync(cert.Id, new RevokeRequest("Phúc khảo", false), default);
        await c.Evals.UnlockAsync(c.Internship.Id, new UnlockRequest("Phúc khảo điểm báo cáo"), default);

        var updated = await c.Db.Internships.Include(x => x.Evaluations).SingleAsync(x => x.Id == c.Internship.Id);
        Assert.False(updated.IsScoreLocked);
        Assert.False(updated.IsScorePublished);
        Assert.Equal(InternshipStatus.Grading, updated.Status);
        Assert.All(updated.Evaluations, e =>
        {
            Assert.False(e.IsLocked);
            Assert.True(e.IsDraft);
            Assert.Equal("Phúc khảo điểm báo cáo", e.UnlockReason);
            Assert.Equal(c.Admin.Id, e.UnlockedByUserId);
        });
        Assert.Contains(await c.Db.AuditLogs.Where(a => a.Action == "UnlockScore").Select(a => a.Reason).ToListAsync(),
            r => r == "Phúc khảo điểm báo cáo");
    }

    [Fact]
    public async Task FinalizeAsync_blocks_while_evaluations_are_draft_after_unlock_and_succeeds_after_resubmit()
    {
        var c = await CreateAsync(InternshipType.Tttn);
        var id = c.Internship.Id;

        c.Me.UserId = c.CompanyUser.Id; c.Me.Role = Role.CompanyMember;
        await c.Evals.SaveAsync(new EvaluationRequest(id, EvaluatorRole.Company, UniformScores(EvaluatorRole.Company, 8.0m), "OK", true, null), default);
        c.Me.UserId = c.LecturerUser.Id; c.Me.Role = Role.Lecturer;
        await c.Evals.SaveAsync(new EvaluationRequest(id, EvaluatorRole.LecturerReport, UniformScores(EvaluatorRole.LecturerReport, 8.0m), "OK", true, null), default);
        c.Me.UserId = c.ReviewerUser.Id; c.Me.Role = Role.Lecturer;
        await c.Evals.SaveAsync(new EvaluationRequest(id, EvaluatorRole.Reviewer, UniformScores(EvaluatorRole.Reviewer, 8.0m), "OK", true, null), default);

        c.Me.UserId = c.Admin.Id; c.Me.Role = Role.Admin;
        await c.Evals.FinalizeAsync(id, default);
        await c.Evals.PublishOneAsync(id, default);
        await c.Evals.UnlockAsync(id, new UnlockRequest("Phúc khảo"), default);

        // Cột điểm cũ vẫn còn nhưng 3 phiếu đang nháp -> chặn chốt nhầm điểm cũ
        var ex = await Assert.ThrowsAsync<ConflictException>(() => c.Evals.FinalizeAsync(id, default));
        Assert.Contains("nháp", ex.Message);

        // DN nộp lại 1 phiếu, vẫn còn 2 phiếu nháp -> vẫn chặn
        c.Me.UserId = c.CompanyUser.Id; c.Me.Role = Role.CompanyMember;
        await c.Evals.SaveAsync(new EvaluationRequest(id, EvaluatorRole.Company, UniformScores(EvaluatorRole.Company, 9.0m), "Đã sửa", true, null), default);
        c.Me.UserId = c.Admin.Id; c.Me.Role = Role.Admin;
        await Assert.ThrowsAsync<ConflictException>(() => c.Evals.FinalizeAsync(id, default));

        // Nộp lại đủ các phiếu -> chốt thành công với điểm mới
        c.Me.UserId = c.LecturerUser.Id; c.Me.Role = Role.Lecturer;
        await c.Evals.SaveAsync(new EvaluationRequest(id, EvaluatorRole.LecturerReport, UniformScores(EvaluatorRole.LecturerReport, 8.0m), "OK", true, null), default);
        c.Me.UserId = c.ReviewerUser.Id; c.Me.Role = Role.Lecturer;
        await c.Evals.SaveAsync(new EvaluationRequest(id, EvaluatorRole.Reviewer, UniformScores(EvaluatorRole.Reviewer, 8.0m), "OK", true, null), default);

        c.Me.UserId = c.Admin.Id; c.Me.Role = Role.Admin;
        var res = await c.Evals.FinalizeAsync(id, default);
        // 0.3*9.0 + 0.3*8.0 + 0.4*8.0 = 2.7 + 2.4 + 3.2 = 8.3
        Assert.True(res.Passed);
        Assert.Equal(8.3m, res.FinalScore);
    }
}
