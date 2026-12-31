using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.UnitTests.Blockchain;

/// <summary>Kiểm thử phân hệ chứng nhận số (BA §2 / §15.9): BR-17..BR-21, hàng đợi bất đồng bộ, thu hồi & cấp lại, xác minh công khai.</summary>
public class BlockchainServiceTests
{
    private sealed record Ctx(AppDbContext Db, FakeCurrentUser Me, FakeChain Chain, MemoryStorage Storage, BlockchainService Svc);

    private static async Task<(Ctx C, Domain.Entities.Internship Passed)> SetupAsync(InternshipStatus status = InternshipStatus.Passed, bool published = true, bool locked = true)
    {
        var db = TestDb.Create();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        db.Users.Add(admin);
        var (_, student) = TestDb.AddStudent(db, "sv001");
        var period = TestDb.AddPeriod(db);
        var internship = TestDb.AddInternship(db, period, student, status, published, locked, 8.5m);
        await db.SaveChangesAsync();

        var me = new FakeCurrentUser(admin.Id, Role.Admin);
        var chain = new FakeChain();
        var storage = new MemoryStorage();
        var svc = new BlockchainService(db, me, new Notifier(db, me), chain, storage, TimeProvider.System,
            new FileService(db, me, storage, TestDb.CreateInternshipService(db, me)));
        return (new Ctx(db, me, chain, storage, svc), internship);
    }

    [Theory]
    [InlineData(InternshipStatus.Grading, true, true)]
    [InlineData(InternshipStatus.Passed, false, true)]
    [InlineData(InternshipStatus.Passed, true, false)]
    [InlineData(InternshipStatus.Failed, true, true)]
    public async Task Issue_requires_passed_published_and_locked_BR17(InternshipStatus status, bool published, bool locked)
    {
        var (c, i) = await SetupAsync(status, published, locked);
        await Assert.ThrowsAsync<ConflictException>(() => c.Svc.IssueCertificateAsync(i.Id, default));
        Assert.False(await c.Db.BlockchainRecords.AnyAsync());
    }

    [Fact]
    public async Task Issue_queues_record_without_pii_and_returns_immediately_BR18_BR20()
    {
        var (c, i) = await SetupAsync();
        var dto = await c.Svc.IssueCertificateAsync(i.Id, default);

        Assert.Equal(BlockchainRecordStatus.Queued, dto.Status);
        Assert.Matches("^[0-9a-f]{64}$", dto.RecordId);
        Assert.Matches("^[0-9a-f]{64}$", dto.DataHash);
        Assert.Equal(0, c.Chain.IssueCalls); // chưa gửi giao dịch trong request
        Assert.DoesNotContain("sv001", dto.RecordId, StringComparison.OrdinalIgnoreCase);
        // Mã băm khớp file chứng nhận đã lưu (file chứa PII, chuỗi chỉ giữ hash).
        var file = Assert.Single(c.Storage.Files.Values);
        Assert.Equal(dto.DataHash, BlockchainService.Sha256Hex(file));
        Assert.Contains("sv001", System.Text.Encoding.UTF8.GetString(file), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Cannot_issue_twice_while_active_certificate_exists_BR19()
    {
        var (c, i) = await SetupAsync();
        await c.Svc.IssueCertificateAsync(i.Id, default);
        await Assert.ThrowsAsync<ConflictException>(() => c.Svc.IssueCertificateAsync(i.Id, default));
    }

    [Fact]
    public async Task Worker_moves_queued_to_confirmed_and_notifies_student()
    {
        var (c, i) = await SetupAsync();
        var dto = await c.Svc.IssueCertificateAsync(i.Id, default);

        var ok = await c.Svc.ProcessQueueAsync(default);

        Assert.Equal(1, ok);
        var rec = await c.Db.BlockchainRecords.SingleAsync();
        Assert.Equal(BlockchainRecordStatus.Confirmed, rec.Status);
        Assert.NotNull(rec.TxHash);
        Assert.NotNull(rec.ConfirmedAt);
        Assert.Equal(dto.DataHash, c.Chain.Records[dto.RecordId].Hash);
        Assert.Contains(await c.Db.Notifications.ToListAsync(), n => n.UserId == i.StudentId && n.Type == "CertificateIssued");
    }

    [Fact]
    public async Task Failed_transaction_can_be_retried_without_double_write()
    {
        var (c, i) = await SetupAsync();
        await c.Svc.IssueCertificateAsync(i.Id, default);
        c.Chain.FailNextIssue = true;

        Assert.Equal(0, await c.Svc.ProcessQueueAsync(default));
        var rec = await c.Db.BlockchainRecords.SingleAsync();
        Assert.Equal(BlockchainRecordStatus.Failed, rec.Status);
        Assert.Equal(1, rec.RetryCount);
        Assert.Contains("RPC timeout", rec.FailureReason);
        Assert.Contains(await c.Db.Notifications.ToListAsync(), n => n.Type == "BlockchainFailed");

        await c.Svc.RetryAsync(rec.Id, default);
        Assert.Equal(BlockchainRecordStatus.Queued, rec.Status);
        Assert.Equal(1, await c.Svc.ProcessQueueAsync(default));
        Assert.Equal(BlockchainRecordStatus.Confirmed, rec.Status);
        Assert.Single(c.Chain.Records);
    }

    [Fact]
    public async Task Retry_skips_issue_call_when_record_already_on_chain()
    {
        var (c, i) = await SetupAsync();
        var dto = await c.Svc.IssueCertificateAsync(i.Id, default);
        // Giao dịch thực ra đã lên chuỗi nhưng backend mất phản hồi.
        c.Chain.Records[dto.RecordId] = (dto.DataHash, false, null);

        Assert.Equal(1, await c.Svc.ProcessQueueAsync(default));
        Assert.Equal(0, c.Chain.IssueCalls);
        Assert.Equal(BlockchainRecordStatus.Confirmed, (await c.Db.BlockchainRecords.SingleAsync()).Status);
    }

    [Fact]
    public async Task Retry_only_allowed_for_failed_records()
    {
        var (c, i) = await SetupAsync();
        var dto = await c.Svc.IssueCertificateAsync(i.Id, default);
        await Assert.ThrowsAsync<ConflictException>(() => c.Svc.RetryAsync(dto.Id, default));
    }

    [Fact]
    public async Task Revoke_and_reissue_links_records_on_chain_and_db_BR19()
    {
        var (c, i) = await SetupAsync();
        var old = await c.Svc.IssueCertificateAsync(i.Id, default);
        await c.Svc.ProcessQueueAsync(default);

        await Assert.ThrowsAsync<BadRequestException>(() => c.Svc.RevokeAsync(old.Id, new RevokeRequest(" ", true), default));
        var fresh = await c.Svc.RevokeAsync(old.Id, new RevokeRequest("Sửa điểm sau phúc khảo", true), default);

        Assert.NotNull(fresh);
        var oldRec = await c.Db.BlockchainRecords.SingleAsync(b => b.Id == old.Id);
        Assert.Equal(BlockchainRecordStatus.Revoked, oldRec.Status);
        Assert.Equal(fresh!.Id, oldRec.ReplacedById);
        Assert.True(c.Chain.Records[old.RecordId].Revoked);
        Assert.Equal(fresh.RecordId, c.Chain.Records[old.RecordId].ReplacedBy);
        Assert.Equal(BlockchainRecordStatus.Queued, fresh.Status);
        Assert.Contains(await c.Db.Notifications.ToListAsync(), n => n.Type == "CertificateRevoked");
        await Assert.ThrowsAsync<ConflictException>(() => c.Svc.RevokeAsync(old.Id, new RevokeRequest("lần 2", false), default));
    }

    [Fact]
    public async Task Public_verify_returns_valid_mismatch_revoked_and_not_found()
    {
        var (c, i) = await SetupAsync();
        var dto = await c.Svc.IssueCertificateAsync(i.Id, default);
        await c.Svc.ProcessQueueAsync(default);
        c.Me.UserId = null; c.Me.Role = null; // bên xác minh không đăng nhập

        var valid = await c.Svc.VerifyAsync(new VerifyRequest(dto.RecordId, dto.DataHash), default);
        Assert.Equal(VerificationOutcome.Valid, valid.Outcome);
        Assert.Equal("SV sv001", valid.StudentName);

        var mismatch = await c.Svc.VerifyAsync(new VerifyRequest(dto.RecordId, new string('0', 64)), default);
        Assert.Equal(VerificationOutcome.Mismatch, mismatch.Outcome);
        Assert.Null(mismatch.StudentName); // không lộ thông tin khi file không khớp

        var missing = await c.Svc.VerifyAsync(new VerifyRequest(new string('f', 64), dto.DataHash), default);
        Assert.Equal(VerificationOutcome.NotFound, missing.Outcome);

        var file = new MemoryStream(Assert.Single(c.Storage.Files.Values));
        Assert.Equal(VerificationOutcome.Valid, (await c.Svc.VerifyFileAsync(dto.RecordId, file, default)).Outcome);

        c.Me.UserId = (await c.Db.Users.SingleAsync(u => u.Role == Role.Admin)).Id; c.Me.Role = Role.Admin;
        await c.Svc.RevokeAsync(dto.Id, new RevokeRequest("Thu hồi", false), default);
        Assert.Equal(VerificationOutcome.Revoked, (await c.Svc.VerifyAsync(new VerifyRequest(dto.RecordId, dto.DataHash), default)).Outcome);

        await Assert.ThrowsAsync<BadRequestException>(() => c.Svc.VerifyAsync(new VerifyRequest("abc", dto.DataHash), default));
    }

    [Fact]
    public async Task Issuer_wallet_management_validates_and_audits_BR21()
    {
        var (c, _) = await SetupAsync();
        await Assert.ThrowsAsync<BadRequestException>(() => c.Svc.GrantIssuerAsync(new GrantIssuerRequest("not-a-wallet", "x"), default));
        var issuer = await c.Svc.GrantIssuerAsync(new GrantIssuerRequest("0x1111111111111111111111111111111111111111", "Ví trường"), default);
        await Assert.ThrowsAsync<ConflictException>(() => c.Svc.GrantIssuerAsync(new GrantIssuerRequest("0x1111111111111111111111111111111111111111", "Trùng"), default));

        await c.Svc.RevokeIssuerAsync(issuer.Id, "Lộ khóa", default);
        var list = await c.Svc.IssuersAsync(default);
        Assert.False(Assert.Single(list).IsActive);
        Assert.Contains(await c.Db.AuditLogs.Select(a => a.Action).ToListAsync(), a => a == "RevokeIssuer");
    }

    [Fact]
    public async Task Unlocking_scores_requires_revoking_active_certificate_then_reissue_links_replaced_by_BR19()
    {
        var (c, i) = await SetupAsync();
        var notifier = new Notifier(c.Db, c.Me);
        var periods = new PeriodService(c.Db, notifier, TimeProvider.System, c.Me);
        var evals = new EvaluationService(c.Db, c.Me, notifier, new InternshipService(c.Db, c.Me, notifier, periods, TimeProvider.System),
            new FileService(c.Db, c.Me, c.Storage, TestDb.CreateInternshipService(c.Db, c.Me)), TimeProvider.System);
        var old = await c.Svc.IssueCertificateAsync(i.Id, default);
        await c.Svc.ProcessQueueAsync(default);

        // Đã ghi chuỗi: không được mở khóa sửa điểm khi chưa thu hồi.
        await Assert.ThrowsAsync<ConflictException>(() => evals.UnlockAsync(i.Id, new UnlockRequest("Phúc khảo"), default));
        Assert.True((await c.Db.Internships.SingleAsync(x => x.Id == i.Id)).IsScoreLocked);

        await c.Svc.RevokeAsync(old.Id, new RevokeRequest("Phúc khảo điểm", false), default);
        await evals.UnlockAsync(i.Id, new UnlockRequest("Phúc khảo"), default);
        var internship = await c.Db.Internships.SingleAsync(x => x.Id == i.Id);
        Assert.False(internship.IsScoreLocked);

        // Công bố + khóa lại rồi cấp mới: bản thu hồi tự trỏ replaced_by sang bản mới.
        internship.Status = InternshipStatus.Passed; internship.IsScorePublished = true; internship.IsScoreLocked = true; internship.FinalScore = 9.0m;
        await c.Db.SaveChangesAsync();
        var fresh = await c.Svc.IssueCertificateAsync(i.Id, default);
        Assert.Equal(fresh.Id, (await c.Db.BlockchainRecords.SingleAsync(b => b.Id == old.Id)).ReplacedById);
    }

    [Fact]
    public async Task Download_is_scoped_to_owner_supervisor_company_or_admin()
    {
        var (c, i) = await SetupAsync();
        var dto = await c.Svc.IssueCertificateAsync(i.Id, default);
        var (stream, _) = await c.Svc.DownloadAsync(dto.Id, default);
        Assert.True(stream.Length > 0);

        c.Me.UserId = i.StudentId; c.Me.Role = Role.Student;
        Assert.True((await c.Svc.DownloadAsync(dto.Id, default)).Stream.Length > 0);

        c.Me.UserId = Guid.NewGuid(); c.Me.Role = Role.Student;
        await Assert.ThrowsAsync<ForbiddenException>(() => c.Svc.DownloadAsync(dto.Id, default));
        c.Me.Role = Role.Lecturer;
        await Assert.ThrowsAsync<ForbiddenException>(() => c.Svc.DownloadAsync(dto.Id, default));
        c.Me.Role = Role.CompanyMember;
        await Assert.ThrowsAsync<ForbiddenException>(() => c.Svc.DownloadAsync(dto.Id, default));
    }

    [Fact]
    public async Task Issue_batch_issues_only_eligible_internships_once()
    {
        var (c, i) = await SetupAsync();
        var (_, s2) = TestDb.AddStudent(c.Db, "sv002");
        TestDb.AddInternship(c.Db, i.Period, s2, InternshipStatus.Passed, published: true, locked: false);
        await c.Db.SaveChangesAsync();

        Assert.Equal(1, await c.Svc.IssueBatchAsync(i.PeriodId, default));
        Assert.Equal(0, await c.Svc.IssueBatchAsync(i.PeriodId, default));
    }

    [Fact]
    public async Task Revoke_with_reissue_is_atomic_when_chain_revoke_fails()
    {
        var (c, i) = await SetupAsync();
        var old = await c.Svc.IssueCertificateAsync(i.Id, default);
        await c.Svc.ProcessQueueAsync(default);

        c.Chain.FailNextRevoke = true;
        await Assert.ThrowsAsync<ConflictException>(() => c.Svc.RevokeAsync(old.Id, new RevokeRequest("Phúc khảo", true), default));

        // Tuyệt đối không tạo bản mới mồ côi khi thu hồi on-chain thất bại; bản cũ vẫn Confirmed.
        var all = await c.Db.BlockchainRecords.ToListAsync();
        var only = Assert.Single(all);
        Assert.Equal(old.Id, only.Id);
        Assert.Equal(BlockchainRecordStatus.Confirmed, only.Status);
    }

    [Fact]
    public async Task Issuer_duplicate_case_insensitive_and_double_revoke_throw_conflict()
    {
        var (c, _) = await SetupAsync();
        var granted = await c.Svc.GrantIssuerAsync(new GrantIssuerRequest("0xAbCdEf0123456789012345678901234567890123", "Ví A"), default);
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Svc.GrantIssuerAsync(new GrantIssuerRequest("0xabcdef0123456789012345678901234567890123", "Ví trùng"), default));

        await c.Svc.RevokeIssuerAsync(granted.Id, "Thu hồi lần 1", default);
        await Assert.ThrowsAsync<ConflictException>(() => c.Svc.RevokeIssuerAsync(granted.Id, "Thu hồi lần 2", default));
    }

    [Fact]
    public async Task VerifyRecord_returns_null_metadata_on_not_found_and_ProcessQueue_notifies_all_students()
    {
        var (c, i1) = await SetupAsync();
        var (_, s2) = TestDb.AddStudent(c.Db, "sv002");
        var i2 = TestDb.AddInternship(c.Db, i1.Period, s2, InternshipStatus.Passed, published: true, locked: true, 9.0m);
        await c.Db.SaveChangesAsync();

        var d1 = await c.Svc.IssueCertificateAsync(i1.Id, default);
        var d2 = await c.Svc.IssueCertificateAsync(i2.Id, default);
        Assert.Equal(2, await c.Svc.ProcessQueueAsync(default));

        var notifs = await c.Db.Notifications.Where(n => n.Type == "CertificateIssued").Select(n => n.UserId).ToListAsync();
        Assert.Contains(i1.StudentId, notifs);
        Assert.Contains(i2.StudentId, notifs);

        c.Me.UserId = null; c.Me.Role = null;
        var missing = await c.Svc.VerifyRecordAsync(new string('e', 64), default);
        Assert.Equal(VerificationOutcome.NotFound, missing.Outcome);
        Assert.Null(missing.StudentName);
        Assert.Null(missing.TxHash);

        var valid = await c.Svc.VerifyRecordAsync(d1.RecordId, default);
        Assert.Equal(VerificationOutcome.Valid, valid.Outcome);
        Assert.Equal("SV sv001", valid.StudentName);
        Assert.Equal(d2.RecordId, (await c.Svc.VerifyRecordAsync(d2.RecordId, default)).RecordIdHex);
    }
}
