using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record CertificateDto(Guid Id, Guid InternshipId, Guid StudentId, string StudentName, string StudentCode, BlockchainRecordType RecordType,
    string RecordId, string DataHash, string? TxHash, int ChainId, string ContractAddress, BlockchainRecordStatus Status, string? FailureReason,
    int RetryCount, Guid? ReplacedById, string? RevokeReason, string FileUrl, string VerifyUrl, DateTime? ConfirmedAt, DateTime? RevokedAt, DateTime CreatedAt);
public sealed record RevokeRequest(string Reason, bool Reissue);
public sealed record VerifyRequest(string RecordId, string DataHash);
public sealed record VerifyResult(VerificationOutcome Outcome, string Message, string RecordIdHex, string DataHashHex, string? TxHash,
    string? StudentName, string? CompanyName, string? PeriodName, Guid? StudentId, DateTime? IssuedAt, DateTime? RevokedAt,
    string? RevokeReason, string ContractAddress, int ChainId);
public sealed record IssuerDto(Guid Id, string WalletAddress, string Label, bool IsActive, DateTime GrantedAt, DateTime? RevokedAt, string? RevokeReason);
public sealed record GrantIssuerRequest(string WalletAddress, string Label);

/// <summary>BR-17..BR-21: chứng nhận xác thực bằng blockchain. Chỉ mã định danh ngẫu nhiên + SHA-256 mới lên chuỗi.</summary>
public sealed class BlockchainService(IAppDbContext db, ICurrentUserService me, Notifier notifier, IBlockchainGateway chain, IFileStorage storage,
    TimeProvider clock, FileService files)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = false };
    private const string VerifyPath = "/verify";

    private static string RandomHex(int bytes) => Convert.ToHexString(RandomNumberGenerator.GetBytes(bytes)).ToLowerInvariant();
    public static string Sha256Hex(byte[] data) => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

    private static CertificateDto ToDto(BlockchainRecord b, Guid studentId, string studentName, string studentCode) => new(b.Id, b.InternshipId, studentId, studentName,
        studentCode, b.RecordType, b.RecordIdHex, b.DataHashHex, b.TxHash, b.ChainId, b.ContractAddress, b.Status, b.FailureReason, b.RetryCount,
        b.ReplacedById, b.RevokeReason, b.FileUrl ?? "", $"{VerifyPath}?recordId={b.RecordIdHex}", b.ConfirmedAt, b.RevokedAt, b.CreatedAt);

    /// <summary>UC-BC-01.</summary>
    public async Task<CertificateDto> IssueCertificateAsync(Guid internshipId, CancellationToken ct) => await IssueCoreAsync(internshipId, null, ct);

    private async Task<CertificateDto> IssueCoreAsync(Guid internshipId, Guid? replacesId, CancellationToken ct, string? precomputedRecordId = null, bool saveChanges = true)
    {
        var i = Guard.Found(await db.Internships.Include(x => x.Period).Include(x => x.Student).ThenInclude(s => s.User)
            .FirstOrDefaultAsync(x => x.Id == internshipId, ct), "Đăng ký thực tập");
        if (i.Status != InternshipStatus.Passed || !i.IsScorePublished || !i.IsScoreLocked)
            throw new ConflictException("Chỉ cấp chứng nhận khi SV đạt và điểm đã công bố, khóa (BR-17)");
        var active = await db.BlockchainRecords.AnyAsync(b => b.InternshipId == i.Id && b.RecordType == BlockchainRecordType.Certificate &&
            b.Status != BlockchainRecordStatus.Revoked && b.Id != replacesId, ct);
        if (active) throw new ConflictException("Sinh viên đã có chứng nhận hiệu lực. Hãy thu hồi trước khi cấp lại (BR-19)");

        var recordId = precomputedRecordId ?? RandomHex(32);
        var salt = RandomHex(16);
        var now = clock.GetUtcNow().UtcDateTime;
        // Nội dung chứng nhận (file hash). Dữ liệu cá nhân chỉ nằm trong file, không lên chuỗi (BR-18).
        var doc = new
        {
            type = "InternshipCertificate", recordId, salt, studentName = i.Student.User.FullName, studentCode = i.Student.StudentCode,
            company = i.CompanyName, position = i.PositionTitle, period = i.Period.Name, from = i.StartDate.ToString("yyyy-MM-dd"),
            to = i.EndDate.ToString("yyyy-MM-dd"), finalScore = i.FinalScore, issuedAt = now.ToString("O"), contract = chain.ContractAddress
        };
        var bytes = JsonSerializer.SerializeToUtf8Bytes(doc, Json);
        await using var ms = new MemoryStream(bytes);
        var stored = await storage.SaveAsync(ms, $"certificate-{i.Student.StudentCode}-{recordId[..8]}.json", "certificate", ct);
        var att = new Attachment { UploadedByUserId = me.GetRequiredUserId(), Category = "certificate", FileName = $"certificate-{i.Student.StudentCode}.json",
            StoredPath = stored.StoredPath, ContentType = "application/json", SizeBytes = stored.SizeBytes, Sha256Hash = stored.Sha256 };
        db.Attachments.Add(att);

        var rec = new BlockchainRecord
        {
            InternshipId = i.Id, RecordType = BlockchainRecordType.Certificate, RecordIdHex = recordId, SaltHex = salt,
            FileUrl = $"/api/files/{att.Id}", DataHashHex = stored.Sha256, ChainId = chain.ChainId, ContractAddress = chain.ContractAddress,
            Status = BlockchainRecordStatus.Queued, IssuedByUserId = me.GetRequiredUserId()
        };
        db.BlockchainRecords.Add(rec);
        if (replacesId is { } rid) (await db.BlockchainRecords.FirstAsync(b => b.Id == rid, ct)).ReplacedById = rec.Id;
        else
        {
            // Cấp lại sau khi thu hồi + mở khóa sửa điểm (BR-19): liên kết bản thu hồi gần nhất chưa có bản thay thế.
            var lastRevoked = await db.BlockchainRecords
                .Where(b => b.InternshipId == i.Id && b.RecordType == BlockchainRecordType.Certificate && b.Status == BlockchainRecordStatus.Revoked && b.ReplacedById == null)
                .OrderByDescending(b => b.RevokedAt).FirstOrDefaultAsync(ct);
            if (lastRevoked is not null) lastRevoked.ReplacedById = rec.Id;
        }
        notifier.Audit("IssueCertificate", "BlockchainRecord", rec.Id, newValues: new { recordId });
        if (saveChanges) await db.SaveChangesAsync(ct);
        return ToDto(rec, i.StudentId, i.Student.User.FullName, i.Student.StudentCode);
    }

    public async Task<int> IssueBatchAsync(Guid periodId, CancellationToken ct)
    {
        var ids = await db.Internships.Where(i => i.PeriodId == periodId && i.Status == InternshipStatus.Passed && i.IsScorePublished && i.IsScoreLocked &&
            !db.BlockchainRecords.Any(b => b.InternshipId == i.Id && b.RecordType == BlockchainRecordType.Certificate && b.Status != BlockchainRecordStatus.Revoked))
            .Select(i => i.Id).ToListAsync(ct);
        foreach (var id in ids) await IssueCoreAsync(id, null, ct);
        return ids.Count;
    }

    /// <summary>BC-04: ghi mã băm báo cáo cuối hoặc phiếu đánh giá.</summary>
    public async Task<CertificateDto> AnchorHashAsync(Guid internshipId, BlockchainRecordType type, CancellationToken ct)
    {
        if (type == BlockchainRecordType.Certificate) throw new BadRequestException("Dùng API cấp chứng nhận");
        var i = Guard.Found(await db.Internships.Include(x => x.Student).ThenInclude(s => s.User).FirstOrDefaultAsync(x => x.Id == internshipId, ct), "Đăng ký thực tập");
        string hash;
        if (type == BlockchainRecordType.FinalReportHash)
        {
            var rep = await db.Reports.Where(r => r.InternshipId == i.Id && r.Type == ReportType.FinalReport).OrderByDescending(r => r.Version).FirstOrDefaultAsync(ct)
                ?? throw new ConflictException("Chưa có báo cáo cuối");
            hash = rep.FileSha256;
        }
        else
        {
            var evals = await db.Evaluations.Where(e => e.InternshipId == i.Id && e.IsLocked).OrderBy(e => e.EvaluatorRole).Select(e => new { e.EvaluatorRole, e.Score, e.CriteriaJson, e.SubmittedAt }).ToListAsync(ct);
            if (evals.Count == 0) throw new ConflictException("Chưa có phiếu đánh giá đã nộp");
            hash = Sha256Hex(JsonSerializer.SerializeToUtf8Bytes(evals, Json));
        }
        var rec = new BlockchainRecord
        {
            InternshipId = i.Id, RecordType = type, RecordIdHex = RandomHex(32), SaltHex = RandomHex(16), DataHashHex = hash, ChainId = chain.ChainId,
            ContractAddress = chain.ContractAddress, IssuedByUserId = me.GetRequiredUserId()
        };
        db.BlockchainRecords.Add(rec);
        await db.SaveChangesAsync(ct);
        return ToDto(rec, i.StudentId, i.Student.User.FullName, i.Student.StudentCode);
    }

    /// <summary>Worker: gửi các bản ghi chờ ghi lên chuỗi (bất đồng bộ, BR-20).</summary>
    public async Task<int> ProcessQueueAsync(CancellationToken ct)
    {
        var batch = await db.BlockchainRecords.Where(b => b.Status == BlockchainRecordStatus.Queued).OrderBy(b => b.CreatedAt).Take(20).ToListAsync(ct);
        if (batch.Count == 0) return 0;

        // Danh sách ví được phép phát hành ít khi đổi — lấy một lần cho cả lô thay vì mỗi bản ghi.
        var issuerAddresses = await db.BlockchainIssuers.Where(x => x.IsActive).Select(x => x.WalletAddress).ToListAsync(ct);
        var issuerAuthorized = chain.IssuerAddress.Length == 0 ||
            issuerAddresses.Any(x => string.Equals(x, chain.IssuerAddress, StringComparison.OrdinalIgnoreCase));

        // Tải trước ánh xạ InternshipId → StudentId trong 1 truy vấn duy nhất thay vì N truy vấn trong vòng lặp.
        var certInternshipIds = batch.Where(b => b.RecordType == BlockchainRecordType.Certificate)
            .Select(b => b.InternshipId).Distinct().ToList();
        var studentIdByInternship = certInternshipIds.Count == 0
            ? new Dictionary<Guid, Guid>()
            : await db.Internships.AsNoTracking()
                .Where(i => certInternshipIds.Contains(i.Id))
                .Select(i => new { i.Id, i.StudentId })
                .ToDictionaryAsync(x => x.Id, x => x.StudentId, ct);

        int ok = 0;
        foreach (var b in batch)
        {
            try
            {
                if (!issuerAuthorized)
                    throw new InvalidOperationException("Ví ký giao dịch chưa được cấp quyền phát hành (AD-12)");
                b.Status = BlockchainRecordStatus.Sent;
                var existing = await chain.GetAsync(b.RecordIdHex, ct); // tránh ghi trùng khi gửi lại
                if (existing.Exists && !string.Equals(existing.DataHashHex, b.DataHashHex, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("RecordId đã tồn tại trên chain với mã băm khác");
                // A read-only chain lookup cannot recover the original transaction hash; never invent one.
                if (!existing.Exists) b.TxHash = await chain.IssueAsync(b.RecordIdHex, b.DataHashHex, ct);
                b.Status = BlockchainRecordStatus.Confirmed; b.ConfirmedAt = clock.GetUtcNow().UtcDateTime; b.FailureReason = null;
                if (b.RecordType == BlockchainRecordType.Certificate && studentIdByInternship.TryGetValue(b.InternshipId, out var sid))
                    notifier.Notify(sid, "Chứng nhận thực tập đã được cấp", "Bạn có thể tải chứng nhận và chia sẻ link xác minh.", "CertificateIssued", b.Id.ToString());
                ok++;
            }
            catch (Exception ex)
            {
                b.Status = BlockchainRecordStatus.Failed; b.FailureReason = ex.Message; b.RetryCount++;
                await notifier.NotifyRoleAsync(Role.Admin, "Ghi blockchain thất bại", ex.Message, "BlockchainFailed", b.Id.ToString(), ct);
            }
            await db.SaveChangesAsync(ct);
        }
        return ok;
    }

    public async Task RetryAsync(Guid recordId, CancellationToken ct)
    {
        var b = Guard.Found(await db.BlockchainRecords.FirstOrDefaultAsync(x => x.Id == recordId, ct), "Bản ghi blockchain");
        if (b.Status != BlockchainRecordStatus.Failed) throw new ConflictException("Chỉ gửi lại được giao dịch lỗi");
        b.Status = BlockchainRecordStatus.Queued;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>UC-BC-03: thu hồi, tùy chọn cấp lại (liên kết 2 bản, nguyên tử: chỉ lưu bản mới khi thu hồi on-chain thành công).</summary>
    public async Task<CertificateDto?> RevokeAsync(Guid recordId, RevokeRequest r, CancellationToken ct)
    {
        Guard.Require(!string.IsNullOrWhiteSpace(r.Reason), "Phải nhập lý do thu hồi");
        var b = Guard.Found(await db.BlockchainRecords.FirstOrDefaultAsync(x => x.Id == recordId, ct), "Bản ghi blockchain");
        if (b.Status == BlockchainRecordStatus.Revoked) throw new ConflictException("Bản ghi đã thu hồi");
        if (r.Reissue && b.RecordType != BlockchainRecordType.Certificate)
            throw new BadRequestException("Chỉ hỗ trợ cấp lại cho chứng nhận thực tập");

        // Kiểm tra điều kiện BR-17 trước khi gọi giao dịch thu hồi on-chain nếu có yêu cầu cấp lại.
        string? replacedRecordId = null;
        if (r.Reissue)
        {
            var internship = Guard.Found(await db.Internships.AsNoTracking().FirstOrDefaultAsync(x => x.Id == b.InternshipId, ct), "Đăng ký thực tập");
            if (internship.Status != InternshipStatus.Passed || !internship.IsScorePublished || !internship.IsScoreLocked)
                throw new ConflictException("Chỉ cấp lại chứng nhận khi SV đạt và điểm đã công bố, khóa (BR-17)");
            replacedRecordId = RandomHex(32);
        }

        if (b.Status == BlockchainRecordStatus.Confirmed)
        {
            try
            {
                var onChain = await chain.GetAsync(b.RecordIdHex, ct);
                if (!onChain.Exists) throw new InvalidOperationException("Không tìm thấy bản ghi trên chain");
                if (!onChain.Revoked) await chain.RevokeAsync(b.RecordIdHex, replacedRecordId, ct);
            }
            catch (Exception ex) { throw new ConflictException("Không gọi được blockchain để thu hồi: " + ex.Message); }
        }

        CertificateDto? fresh = null;
        if (r.Reissue) fresh = await IssueCoreAsync(b.InternshipId, b.Id, ct, precomputedRecordId: replacedRecordId, saveChanges: false);
        b.Status = BlockchainRecordStatus.Revoked; b.RevokeReason = r.Reason; b.RevokedAt = clock.GetUtcNow().UtcDateTime;
        if (fresh is not null) b.ReplacedById = fresh.Id;
        var sid = await db.Internships.Where(i => i.Id == b.InternshipId).Select(i => i.StudentId).FirstAsync(ct);
        notifier.Notify(sid, "Chứng nhận bị thu hồi", r.Reason, "CertificateRevoked", b.Id.ToString());
        notifier.Audit("RevokeCertificate", "BlockchainRecord", b.Id, reason: r.Reason);
        await db.SaveChangesAsync(ct);
        return fresh;
    }

    public async Task<IReadOnlyList<CertificateDto>> ListAsync(BlockchainRecordStatus? status, CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var q = db.BlockchainRecords.AsNoTracking();
        if (me.Role == Role.Student) q = q.Where(b => b.Internship.StudentId == uid && b.RecordType == BlockchainRecordType.Certificate);
        else if (me.Role == Role.Lecturer) q = q.Where(b => b.Internship.LecturerId == uid);
        else if (me.Role == Role.CompanyMember)
        {
            var cid = await notifier.CompanyIdOfAsync(uid, ct);
            q = q.Where(b => b.Internship.CompanyId == cid && b.RecordType == BlockchainRecordType.Certificate);
        }
        if (status.HasValue) q = q.Where(b => b.Status == status);
        var rows = await q.OrderByDescending(b => b.CreatedAt).Take(500)
            .Select(b => new
            {
                b.Id, b.InternshipId, b.RecordType, b.RecordIdHex, b.DataHashHex, b.TxHash, b.ChainId, b.ContractAddress,
                b.Status, b.FileUrl, b.FailureReason, b.RetryCount, b.ReplacedById, b.RevokeReason,
                b.CreatedAt, b.ConfirmedAt, b.RevokedAt,
                b.Internship.StudentId,
                StudentName = b.Internship.Student.User.FullName,
                b.Internship.Student.StudentCode
            })
            .ToListAsync(ct);
        return rows.Select(b => new CertificateDto(
            b.Id, b.InternshipId, b.StudentId, b.StudentName, b.StudentCode, b.RecordType,
            b.RecordIdHex, b.DataHashHex, b.TxHash, b.ChainId, b.ContractAddress, b.Status, b.FailureReason,
            b.RetryCount, b.ReplacedById, b.RevokeReason, b.FileUrl ?? "", $"{VerifyPath}?recordId={b.RecordIdHex}",
            b.ConfirmedAt, b.RevokedAt, b.CreatedAt)).ToList();
    }

    /// <summary>UC-BC-02: xác minh công khai. Trình duyệt băm file rồi gửi dataHash.</summary>
    public async Task<VerifyResult> VerifyAsync(VerifyRequest r, CancellationToken ct)
    {
        var rid = (r.RecordId ?? "").Trim().ToLowerInvariant().Replace("0x", "");
        var hash = (r.DataHash ?? "").Trim().ToLowerInvariant().Replace("0x", "");
        Guard.Require(System.Text.RegularExpressions.Regex.IsMatch(hash, "^[0-9a-f]{64}$"), "Phải cung cấp SHA-256 hợp lệ của tệp");
        Guard.Require(System.Text.RegularExpressions.Regex.IsMatch(rid, "^[0-9a-f]{64}$"), "Mã chứng nhận không hợp lệ");
        var rec = await chain.GetAsync(rid, ct);

        VerificationOutcome outcome;
        string msg;
        if (!rec.Exists) { outcome = VerificationOutcome.NotFound; msg = "Không tìm thấy mã định danh trên chuỗi"; }
        else if (!string.Equals(rec.DataHashHex, hash, StringComparison.OrdinalIgnoreCase)) { outcome = VerificationOutcome.Mismatch; msg = "Tệp khác với bản gốc đã ghi trên chuỗi"; }
        else if (rec.Revoked) { outcome = VerificationOutcome.Revoked; msg = "Chứng nhận đã bị thu hồi"; }
        else { outcome = VerificationOutcome.Valid; msg = "Chứng nhận hợp lệ"; }

        // Chỉ truy vấn metadata SQL Server khi hợp lệ hoặc thu hồi (tránh JOIN 5 bảng thừa với NotFound / Mismatch).
        if (outcome is not (VerificationOutcome.Valid or VerificationOutcome.Revoked))
            return new VerifyResult(outcome, msg, rid, rec.DataHashHex, null, null, null, null,
                null, rec.IssuedAtUtc, rec.RevokedAtUtc, null, chain.ContractAddress, chain.ChainId);

        var meta = await LoadVerifyMetaAsync(rid, ct);
        return new VerifyResult(outcome, msg, rid, rec.DataHashHex, meta?.TxHash, meta?.StudentName, meta?.CompanyName, meta?.PeriodName,
            meta?.StudentId, rec.IssuedAtUtc, rec.RevokedAtUtc, meta?.RevokeReason, chain.ContractAddress, chain.ChainId);
    }

    /// <summary>Xác minh mã và trạng thái trên chain mà không đối chiếu nội dung tệp.</summary>
    public async Task<VerifyResult> VerifyRecordAsync(string recordId, CancellationToken ct)
    {
        var rid = (recordId ?? "").Trim().ToLowerInvariant().Replace("0x", "");
        Guard.Require(System.Text.RegularExpressions.Regex.IsMatch(rid, "^[0-9a-f]{64}$"), "Mã chứng nhận không hợp lệ");
        var rec = await chain.GetAsync(rid, ct);
        var outcome = !rec.Exists ? VerificationOutcome.NotFound : rec.Revoked ? VerificationOutcome.Revoked : VerificationOutcome.Valid;
        var message = outcome switch
        {
            VerificationOutcome.NotFound => "Không tìm thấy mã định danh trên chuỗi",
            VerificationOutcome.Revoked => "Chứng nhận đã bị thu hồi",
            _ => "Mã chứng nhận tồn tại trên chuỗi"
        };
        if (outcome is not (VerificationOutcome.Valid or VerificationOutcome.Revoked))
            return new VerifyResult(outcome, message, rid, rec.DataHashHex, null, null, null, null,
                null, rec.IssuedAtUtc, rec.RevokedAtUtc, null, chain.ContractAddress, chain.ChainId);

        var meta = await LoadVerifyMetaAsync(rid, ct);
        return new VerifyResult(outcome, message, rid, rec.DataHashHex, meta?.TxHash,
            meta?.StudentName, meta?.CompanyName, meta?.PeriodName,
            meta?.StudentId, rec.IssuedAtUtc, rec.RevokedAtUtc, meta?.RevokeReason, chain.ContractAddress, chain.ChainId);
    }

    private sealed record VerifyMeta(string? TxHash, string? RevokeReason, Guid StudentId, string StudentName, string CompanyName, string PeriodName);

    private Task<VerifyMeta?> LoadVerifyMetaAsync(string rid, CancellationToken ct) =>
        db.BlockchainRecords.AsNoTracking()
            .Where(b => b.RecordIdHex == rid)
            .Select(b => new VerifyMeta(b.TxHash, b.RevokeReason, b.Internship.StudentId, b.Internship.Student.User.FullName, b.Internship.CompanyName, b.Internship.Period.Name))
            .FirstOrDefaultAsync(ct);

    /// <summary>Xác minh bằng cách tải tệp lên (server băm).</summary>
    public async Task<VerifyResult> VerifyFileAsync(string recordId, Stream file, CancellationToken ct)
    {
        // Băm trực tiếp trên stream, không nạp cả tệp vào bộ nhớ.
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(file, ct)).ToLowerInvariant();
        return await VerifyAsync(new VerifyRequest(recordId, hash), ct);
    }

    public async Task<(Stream Stream, string FileName)> DownloadAsync(Guid recordId, CancellationToken ct)
    {
        var b = Guard.Found(await db.BlockchainRecords.AsNoTracking()
            .Where(x => x.Id == recordId)
            .Select(x => new { x.FileUrl, x.Internship.StudentId, x.Internship.LecturerId, x.Internship.CompanyId })
            .FirstOrDefaultAsync(ct), "Chứng nhận");
        var uid = me.GetRequiredUserId();
        if (me.Role == Role.Student && b.StudentId != uid) throw new ForbiddenException("Không phải chứng nhận của bạn");
        if (me.Role == Role.Lecturer && b.LecturerId != uid) throw new ForbiddenException("Sinh viên không thuộc phạm vi hướng dẫn của bạn");
        if (me.Role == Role.CompanyMember && (b.CompanyId is null || b.CompanyId != await notifier.CompanyIdOfAsync(uid, ct)))
            throw new ForbiddenException("Chứng nhận không thuộc doanh nghiệp của bạn");
        if (string.IsNullOrEmpty(b.FileUrl)) throw new NotFoundException("Bản ghi này không có tệp chứng nhận");
        var fileId = Guid.Parse(b.FileUrl!.Split('/').Last());
        return await files.OpenAsync(fileId, ct);
    }

    // AD-12: quản lý quyền phát hành
    public async Task<IReadOnlyList<IssuerDto>> IssuersAsync(CancellationToken ct) =>
        await db.BlockchainIssuers.AsNoTracking().OrderByDescending(i => i.GrantedAt)
            .Select(i => new IssuerDto(i.Id, i.WalletAddress, i.Label, i.IsActive, i.GrantedAt, i.RevokedAt, i.RevokeReason)).ToListAsync(ct);

    public async Task<IssuerDto> GrantIssuerAsync(GrantIssuerRequest r, CancellationToken ct)
    {
        var walletAddress = (r.WalletAddress ?? "").Trim();
        var label = (r.Label ?? "").Trim();
        Guard.Require(System.Text.RegularExpressions.Regex.IsMatch(walletAddress, "^0x[0-9a-fA-F]{40}$"), "Địa chỉ ví không hợp lệ");
        Guard.Require(!string.IsNullOrWhiteSpace(label), "Phải nhập nhãn ví");
        if (chain.IssuerAddress.Length > 0 && !string.Equals(walletAddress, chain.IssuerAddress, StringComparison.OrdinalIgnoreCase))
            throw new ConflictException("Backend hiện chỉ có thể ký bằng ví được cấu hình");
        var normalizedWallet = walletAddress.ToLowerInvariant();
        if (await db.BlockchainIssuers.AnyAsync(i => i.WalletAddress.ToLower() == normalizedWallet && i.IsActive, ct)) throw new ConflictException("Ví đã được cấp quyền");
        await chain.SetIssuerAsync(walletAddress, true, ct);
        var i = new BlockchainIssuer { WalletAddress = walletAddress, Label = label, GrantedByUserId = me.GetRequiredUserId() };
        db.BlockchainIssuers.Add(i);
        notifier.Audit("GrantIssuer", "BlockchainIssuer", i.Id, newValues: new { r.WalletAddress });
        await db.SaveChangesAsync(ct);
        return new IssuerDto(i.Id, i.WalletAddress, i.Label, i.IsActive, i.GrantedAt, null, null);
    }

    public async Task RevokeIssuerAsync(Guid id, string reason, CancellationToken ct)
    {
        Guard.Require(!string.IsNullOrWhiteSpace(reason), "Phải nhập lý do");
        var i = Guard.Found(await db.BlockchainIssuers.FirstOrDefaultAsync(x => x.Id == id, ct), "Quyền phát hành");
        if (!i.IsActive) throw new ConflictException("Ví phát hành đã bị thu hồi trước đó");
        await chain.SetIssuerAsync(i.WalletAddress, false, ct);
        i.IsActive = false; i.RevokedAt = clock.GetUtcNow().UtcDateTime; i.RevokeReason = reason;
        notifier.Audit("RevokeIssuer", "BlockchainIssuer", i.Id, reason: reason);
        await db.SaveChangesAsync(ct);
    }
}
