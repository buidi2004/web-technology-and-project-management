using System.Diagnostics;
using System.Text.Json;
using Internship.Application.Abstractions;
using Internship.Application.Common.Options;
using Internship.Application.Services.Extraction;
using Internship.Application.Services.Rag;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Internship.Application.Services;

/// <summary>
/// Quản lý luồng OCR & Vision nhóm P1:
/// - P1.1: Giấy tiếp nhận thực tập (SV nộp + bảng đối chiếu 3 cột cho Giáo vụ)
/// - P1.2: Giấy phép ĐKKD doanh nghiệp (chỉ kích hoạt sau khi DN nộp đăng ký, không mở ẩn danh)
/// - P1.3A: OCR PDF scan/hybrid cho kho tri thức RAG (Admin duyệt trước khi lập chỉ mục Qdrant)
/// Không lưu ảnh/nội dung OCR vào log ứng dụng để bảo vệ dữ liệu cá nhân.
/// </summary>
public sealed class DocumentExtractionService(
    IAppDbContext db,
    ICurrentUserService me,
    IFileStorage storage,
    IPdfTextInspector pdfInspector,
    IDocumentExtractionProvider provider,
    KnowledgeIndexer knowledgeIndexer,
    Notifier notifier,
    IOptions<DocumentExtractionOptions> options,
    TimeProvider clock,
    ILogger<DocumentExtractionService> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private DocumentExtractionOptions O => options.Value;

    public async Task<ExtractionJobDto> CreateAsync(CreateExtractionRequest req, CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var isAdmin = me.Role == Role.Admin;

        switch (req.TaskType)
        {
            case ExtractionTaskType.AcceptanceLetter:
                if (me.Role is not (Role.Student or Role.Admin))
                    throw new ForbiddenException("Chỉ sinh viên hoặc giáo vụ mới tạo tác vụ bóc tách giấy tiếp nhận.");
                break;
            case ExtractionTaskType.BusinessLicense:
            case ExtractionTaskType.KbOcr:
                if (!isAdmin)
                    throw new ForbiddenException("Chỉ giáo vụ mới được kích hoạt tác vụ OCR này.");
                break;
            default:
                throw new BadRequestException("Loại tác vụ OCR không hợp lệ.");
        }

        if (O.ConsentRequired && !req.ConsentGranted)
            throw new BadRequestException("Vui lòng xác nhận đồng ý xử lý tài liệu bằng AI/OCR trước khi quét (bạn vẫn có thể nhập tay bình thường).");

        var attachment = Guard.Found(await db.Attachments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == req.FileId, ct), "Tệp đính kèm");
        if (!isAdmin && attachment.UploadedByUserId != uid)
            throw new ForbiddenException("Bạn không có quyền chạy OCR cho tệp của người khác.");

        var maxBytes = req.TaskType == ExtractionTaskType.KbOcr ? O.MaxKbBytes : O.MaxDocumentBytes;
        if (attachment.SizeBytes <= 0 || attachment.SizeBytes > maxBytes)
            throw new BadRequestException($"Dung lượng tệp phải từ 1 byte đến {maxBytes >> 20} MB.");

        if (!provider.IsEnabled && req.TaskType != ExtractionTaskType.KbOcr)
            throw new BadRequestException("Dịch vụ OCR chưa được kích hoạt trên máy chủ — vui lòng nhập thông tin thủ công.");

        if (!isAdmin && O.MaxActiveJobsPerUser > 0)
        {
            var activeCount = await db.DocumentExtractionJobs.AsNoTracking()
                .CountAsync(j => j.OwnerUserId == uid &&
                                 (j.Status == ExtractionJobStatus.Pending || j.Status == ExtractionJobStatus.Processing), ct);
            if (activeCount >= O.MaxActiveJobsPerUser)
                throw new ConflictException($"Bạn đang có {activeCount} tác vụ OCR chưa hoàn tất. Vui lòng chờ xử lý xong trước khi gửi thêm.");
        }

        await ValidateMagicBytesAsync(attachment, ct);

        return await CreateJobInternalAsync(attachment, req.TaskType, uid, req.EntityType, req.EntityId, req.ConsentGranted, ct);
    }

    /// <summary>Kích hoạt job nền P1.2 từ server sau khi DN đã đăng ký hoặc nộp lại giấy phép (không mở ẩn danh).</summary>
    public async Task<Guid?> TryCreateForCompanyProofAsync(Guid companyId, CancellationToken ct)
    {
        if (!provider.IsEnabled) return null;

        var company = await db.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == companyId, ct);
        if (company is null || !TryParseFileId(company.ProofDocumentUrl, out var fileId)) return null;

        var attachment = await db.Attachments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == fileId, ct);
        if (attachment is null) return null;

        var job = await CreateJobInternalAsync(
            attachment,
            ExtractionTaskType.BusinessLicense,
            ownerUserId: null,
            entityType: "Company",
            entityId: company.Id,
            consentGranted: true,
            ct);
        return job.Id;
    }

    /// <summary>Kích hoạt OCR cho tài liệu PDF scan/hybrid trong kho tri thức RAG (P1.3A).</summary>
    public async Task<ExtractionJobDto> CreateForKbDocumentAsync(Guid documentId, CancellationToken ct)
    {
        if (me.Role != Role.Admin)
            throw new ForbiddenException("Chỉ giáo vụ mới được chạy OCR tài liệu kho tri thức.");

        var doc = Guard.Found(await db.KbDocuments.FirstOrDefaultAsync(d => d.Id == documentId, ct), "Tài liệu tri thức");
        if (!TryParseFileId(doc.FileUrl, out var fileId))
            throw new BadRequestException("Tài liệu này chưa có tệp đính kèm để OCR.");

        var attachment = Guard.Found(await db.Attachments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == fileId, ct), "Tệp tài liệu");
        var jobDto = await CreateJobInternalAsync(
            attachment,
            ExtractionTaskType.KbOcr,
            me.GetRequiredUserId(),
            entityType: "KbDocument",
            entityId: doc.Id,
            consentGranted: true,
            ct);

        doc.OcrStatus = jobDto.Status == ExtractionJobStatus.Succeeded ? "NeedsApproval" : "PendingOcr";
        doc.OcrPageCount = jobDto.OcrPageCount;
        doc.LastExtractionJobId = jobDto.Id;
        await db.SaveChangesAsync(ct);
        return jobDto;
    }

    public async Task<ExtractionJobDto> GetAsync(Guid jobId, CancellationToken ct)
    {
        var job = Guard.Found(await db.DocumentExtractionJobs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == jobId, ct), "Tác vụ OCR");
        EnsureCanRead(job);
        return await ToDtoWithComparisonAsync(job, ct);
    }

    public async Task<ExtractionJobDto?> GetLatestForEntityAsync(string entityType, Guid entityId, CancellationToken ct)
    {
        var normalized = entityType.Trim();
        var job = await db.DocumentExtractionJobs.AsNoTracking()
            .Where(x => x.EntityType == normalized && x.EntityId == entityId)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);
        if (job is null) return null;
        EnsureCanRead(job);
        return await ToDtoWithComparisonAsync(job, ct);
    }

    /// <summary>Ghi FinalJson (dữ liệu SV nộp hoặc Giáo vụ chốt) để đo Field Accuracy ngay trên 1 bảng duy nhất.</summary>
    public async Task<ExtractionJobDto> RecordFinalAsync(Guid jobId, RecordFinalExtractionRequest req, CancellationToken ct)
    {
        var job = Guard.Found(await db.DocumentExtractionJobs.FirstOrDefaultAsync(x => x.Id == jobId, ct), "Tác vụ OCR");
        EnsureCanRead(job);
        job.FinalJson = ExtractionValidator.Serialize(req.FinalFields);
        job.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        return await ToDtoWithComparisonAsync(job, ct);
    }

    /// <summary>Giáo vụ xác nhận/chỉnh sửa nội dung OCR rồi mới lập chỉ mục vào Qdrant (P1.3A).</summary>
    public async Task<KbDocumentDto> ApproveKbOcrAsync(Guid documentId, ApproveKbOcrRequest req, CancellationToken ct)
    {
        if (me.Role != Role.Admin)
            throw new ForbiddenException("Chỉ giáo vụ mới được duyệt nội dung OCR kho tri thức.");
        Guard.Require(!string.IsNullOrWhiteSpace(req.Content), "Nội dung OCR đã duyệt không được để trống.");

        var doc = Guard.Found(await db.KbDocuments.FirstOrDefaultAsync(d => d.Id == documentId, ct), "Tài liệu tri thức");
        doc.Content = req.Content.Trim();
        if (req.Summary is not null) doc.Summary = req.Summary.Trim();
        doc.OcrStatus = "Ready";
        doc.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        doc.UpdatedByUserId = me.UserId;

        if (doc.LastExtractionJobId is { } jobId)
        {
            var job = await db.DocumentExtractionJobs.FirstOrDefaultAsync(j => j.Id == jobId, ct);
            if (job is not null)
            {
                job.FinalJson = ExtractionValidator.Serialize(new { charCount = doc.Content.Length, approved = true });
                job.Status = ExtractionJobStatus.Succeeded;
                job.UpdatedAt = doc.UpdatedAt;
            }
        }

        var points = await knowledgeIndexer.IndexAsync(doc, ct);
        notifier.Audit("ApproveKbOcr", "KbDocument", doc.Id, newValues: new { doc.Title, doc.OcrStatus, chunks = doc.ChunkCount });
        await db.SaveChangesAsync(ct);
        await knowledgeIndexer.SyncDocumentAsync(doc.Id, points, ct);

        return new KbDocumentDto(
            doc.Id, doc.Title, doc.Category, KbVisibility.Split(doc.VisibilityRoles), doc.FileName, doc.FileUrl,
            doc.Summary, doc.Content, doc.IsActive, doc.ChunkCount, doc.EmbeddingModel, doc.IndexedAt,
            doc.UpdatedByName, doc.UpdatedAt ?? doc.CreatedAt,
            doc.ExtractionMode, doc.OcrStatus, doc.OcrPageCount, doc.LastExtractionJobId);
    }

    /// <summary>Được gọi bởi DocumentExtractionWorker (SQL table chính là hàng đợi, không cần Redis).</summary>
    public async Task<int> ProcessPendingAsync(int maxItems, CancellationToken ct)
    {
        await RecoverStaleProcessingJobsAsync(ct);

        var pending = await db.DocumentExtractionJobs
            .Where(j => j.Status == ExtractionJobStatus.Pending && j.ConsentGranted)
            .OrderBy(j => j.CreatedAt)
            .Take(Math.Clamp(maxItems, 1, 10))
            .ToListAsync(ct);

        var processed = 0;
        foreach (var job in pending)
        {
            if (ct.IsCancellationRequested) break;
            await ProcessSingleJobAsync(job, ct);
            processed++;
        }
        return processed;
    }

    /// <summary>Tự khôi phục job kẹt Processing nếu container api restart giữa chừng (CI/CD redeploy).</summary>
    private async Task RecoverStaleProcessingJobsAsync(CancellationToken ct)
    {
        var staleCutoff = clock.GetUtcNow().UtcDateTime.AddSeconds(-(Math.Clamp(O.TimeoutSeconds, 30, 300) + 60));
        var stale = await db.DocumentExtractionJobs
            .Where(j => j.Status == ExtractionJobStatus.Processing && (j.UpdatedAt ?? j.CreatedAt) < staleCutoff)
            .Take(10)
            .ToListAsync(ct);
        if (stale.Count == 0) return;

        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var job in stale)
        {
            job.Status = job.AttemptCount <= O.MaxRetries ? ExtractionJobStatus.Pending : ExtractionJobStatus.Failed;
            job.Error = job.Status == ExtractionJobStatus.Failed ? "Quá thời gian xử lý sau khi khởi động lại dịch vụ." : "Tự động xếp hàng lại sau khi dịch vụ khởi động lại.";
            job.UpdatedAt = now;
            logger.LogWarning("Khôi phục job OCR bị kẹt Processing: {JobId} -> {Status}", job.Id, job.Status);
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<ExtractionStatsDto> StatsAsync(CancellationToken ct)
    {
        if (me.Role != Role.Admin)
            throw new ForbiddenException("Chỉ giáo vụ mới xem được thống kê OCR.");

        var jobs = await db.DocumentExtractionJobs.AsNoTracking()
            .Select(j => new { j.TaskType, j.Status, j.CacheHit, j.LatencyMs, j.AiJson, j.FinalJson })
            .ToListAsync(ct);

        var byTask = Enum.GetValues<ExtractionTaskType>()
            .Select(t =>
            {
                var group = jobs.Where(j => j.TaskType == t).ToList();
                return new ExtractionTaskStatDto(
                    t.ToString(),
                    group.Count,
                    group.Count(x => x.Status == ExtractionJobStatus.Succeeded),
                    group.Count(x => x.Status == ExtractionJobStatus.NeedsReview),
                    group.Count(x => x.Status == ExtractionJobStatus.Failed),
                    group.Count(x => x.Status is ExtractionJobStatus.Pending or ExtractionJobStatus.Processing));
            }).ToList();

        var completed = jobs.Where(j => j.LatencyMs > 0).ToList();
        var avgLatency = completed.Count == 0 ? 0 : Math.Round(completed.Average(j => j.LatencyMs), 1);
        var accuracies = ExtractionValidator.ComputeFieldAccuracies(
            jobs.Where(j => j.TaskType != ExtractionTaskType.KbOcr).Select(j => (j.AiJson, j.FinalJson)));

        return new ExtractionStatsDto(
            jobs.Count,
            jobs.Count(j => j.CacheHit),
            jobs.Count(j => j.Status is ExtractionJobStatus.Pending or ExtractionJobStatus.Processing),
            jobs.Count(j => j.Status == ExtractionJobStatus.Failed),
            avgLatency,
            provider.ProviderName,
            O.ModelVersion,
            O.ConsentRequired,
            byTask,
            accuracies);
    }

    private async Task<ExtractionJobDto> CreateJobInternalAsync(
        Attachment attachment,
        ExtractionTaskType taskType,
        Guid? ownerUserId,
        string? entityType,
        Guid? entityId,
        bool consentGranted,
        CancellationToken ct)
    {
        var activeModel = ActiveModelKey();
        // Chống tạo trùng job khi đã có kết quả khớp SHA-256 + TaskType + PromptVersion + provider/model hiện hành.
        var cached = await db.DocumentExtractionJobs.AsNoTracking()
            .Where(j => j.FileHash == attachment.Sha256Hash
                        && j.TaskType == taskType
                        && j.PromptVersion == O.PromptVersion
                        && j.ModelVersion == activeModel
                        && (j.Status == ExtractionJobStatus.Succeeded || j.Status == ExtractionJobStatus.NeedsReview))
            .OrderByDescending(j => j.CompletedAt)
            .FirstOrDefaultAsync(ct);

        if (cached is not null)
        {
            var reused = new DocumentExtractionJob
            {
                TaskType = taskType,
                FileId = attachment.Id,
                FileHash = attachment.Sha256Hash,
                OwnerUserId = ownerUserId,
                EntityType = entityType,
                EntityId = entityId,
                ConsentGranted = consentGranted,
                ConsentAtUtc = consentGranted ? clock.GetUtcNow().UtcDateTime : null,
                Status = cached.Status,
                RawText = cached.RawText,
                AiJson = cached.AiJson,
                FlagsJson = cached.FlagsJson,
                ModelVersion = cached.ModelVersion,
                PromptVersion = cached.PromptVersion,
                LatencyMs = 0,
                PageCount = cached.PageCount,
                OcrPageCount = cached.OcrPageCount,
                AttemptCount = 0,
                CacheHit = true,
                CompletedAt = clock.GetUtcNow().UtcDateTime
            };
            db.DocumentExtractionJobs.Add(reused);
            await db.SaveChangesAsync(ct);
            return await ToDtoWithComparisonAsync(reused, ct);
        }

        // Lọc sơ bộ trên CPU đối với PDF để ghi nhận số trang & chế độ Digital/Scanned/Hybrid
        var pageCount = 1;
        var ocrPageCount = 1;
        if (IsPdf(attachment.FileName))
        {
            await using var s = storage.Open(attachment.StoredPath);
            var info = pdfInspector.Inspect(s, O.MinDigitalCharsPerPage, O.MaxPdfPages);
            pageCount = info.PageCount;
            ocrPageCount = info.OcrPageCount;
        }

        var job = new DocumentExtractionJob
        {
            TaskType = taskType,
            FileId = attachment.Id,
            FileHash = attachment.Sha256Hash,
            OwnerUserId = ownerUserId,
            EntityType = entityType,
            EntityId = entityId,
            ConsentGranted = consentGranted,
            ConsentAtUtc = consentGranted ? clock.GetUtcNow().UtcDateTime : null,
            Status = consentGranted ? ExtractionJobStatus.Pending : ExtractionJobStatus.SkippedConsent,
            ModelVersion = ActiveModelKey(),
            PromptVersion = O.PromptVersion,
            PageCount = pageCount,
            OcrPageCount = ocrPageCount
        };
        db.DocumentExtractionJobs.Add(job);
        await db.SaveChangesAsync(ct);
        return await ToDtoWithComparisonAsync(job, ct);
    }

    private async Task ProcessSingleJobAsync(DocumentExtractionJob job, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        job.Status = ExtractionJobStatus.Processing;
        job.AttemptCount++;
        job.UpdatedAt = now;
        await db.SaveChangesAsync(ct);

        var sw = Stopwatch.StartNew();
        try
        {
            var att = await db.Attachments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == job.FileId, ct)
                ?? throw new NotFoundException("Tệp vật lý không tồn tại.");

            byte[] bytes;
            await using (var fs = storage.Open(att.StoredPath))
            await using (var ms = new MemoryStream())
            {
                await fs.CopyToAsync(ms, ct);
                bytes = ms.ToArray();
            }

            string? existingDigitalText = null;
            IReadOnlyList<int> targetPages = [];
            var pageCount = 1;
            var ocrPageCount = 1;
            var mode = "Scanned";

            if (IsPdf(att.FileName))
            {
                using var pdfStream = new MemoryStream(bytes);
                var info = pdfInspector.Inspect(pdfStream, O.MinDigitalCharsPerPage, O.MaxPdfPages);
                pageCount = info.PageCount;
                ocrPageCount = info.OcrPageCount;
                mode = info.Mode;
                targetPages = info.PagesNeedingOcr;
                if (!string.IsNullOrWhiteSpace(info.CombinedText))
                    existingDigitalText = info.CombinedText;
            }

            // Nếu là P1.3A và PDF hoàn toàn digital → bỏ qua GPU, trả text CPU ngay!
            if (job.TaskType == ExtractionTaskType.KbOcr && mode == "Digital" && !string.IsNullOrWhiteSpace(existingDigitalText))
            {
                sw.Stop();
                job.RawText = existingDigitalText;
                job.AiJson = ExtractionValidator.Serialize(new { mode = "Digital", pages = pageCount, ocrPages = 0 });
                job.FlagsJson = ExtractionValidator.Serialize(Array.Empty<ExtractionFlag>());
                job.PageCount = pageCount;
                job.OcrPageCount = 0;
                job.LatencyMs = (int)sw.ElapsedMilliseconds;
                job.ModelVersion = "cpu-pdfpig";
                job.Status = ExtractionJobStatus.Succeeded;
                job.CompletedAt = clock.GetUtcNow().UtcDateTime;
                await SyncKbStatusAsync(job, mode, 0, ct);
                await db.SaveChangesAsync(ct);
                return;
            }

            var result = await provider.ExtractAsync(
                new ExtractionProviderRequest(
                    job.TaskType,
                    att.FileName,
                    att.ContentType,
                    bytes,
                    existingDigitalText,
                    targetPages,
                    O.PromptVersion),
                ct);

            sw.Stop();
            job.RawText = string.IsNullOrWhiteSpace(existingDigitalText)
                ? result.RawText
                : string.Join("\n\n", new[] { existingDigitalText, result.RawText }.Where(s => !string.IsNullOrWhiteSpace(s)));
            job.ModelVersion = ActiveModelKey();
            job.LatencyMs = result.LatencyMs > 0 ? result.LatencyMs : (int)sw.ElapsedMilliseconds;
            // Ghi nhận bộ nhớ đã dùng xong (hữu ích khi giới hạn RAM container 1 GB trên VPS 4 GB)
            Array.Clear(bytes, 0, bytes.Length);
            job.PageCount = Math.Max(pageCount, result.PageCount);
            job.OcrPageCount = result.OcrPageCount > 0 ? result.OcrPageCount : ocrPageCount;

            var hasRedOrYellow = false;
            var flags = new List<ExtractionFlag>();
            foreach (var warning in result.Warnings)
                flags.Add(new("image", "yellow", "QUALITY_WARNING", warning));

            if (job.TaskType == ExtractionTaskType.AcceptanceLetter)
            {
                var parsed = DeserializeSafe<AcceptanceLetterFields>(result.StructuredJson) ?? new AcceptanceLetterFields();
                var normalized = ExtractionValidator.NormalizeAcceptance(parsed);
                job.AiJson = ExtractionValidator.Serialize(normalized);
                var (valFlags, _) = await BuildAcceptanceValidationAsync(job, normalized, ct);
                flags.AddRange(valFlags);
                hasRedOrYellow = flags.Any(f => f.Severity is "red" or "yellow");
            }
            else if (job.TaskType == ExtractionTaskType.BusinessLicense)
            {
                var parsed = DeserializeSafe<BusinessLicenseFields>(result.StructuredJson) ?? new BusinessLicenseFields();
                var normalized = ExtractionValidator.NormalizeBusinessLicense(parsed);
                job.AiJson = ExtractionValidator.Serialize(normalized);
                var (valFlags, _) = await BuildBusinessLicenseValidationAsync(job, normalized, ct);
                flags.AddRange(valFlags);
                hasRedOrYellow = flags.Any(f => f.Severity is "red" or "yellow");
            }
            else
            {
                job.AiJson = result.StructuredJson;
                await SyncKbStatusAsync(job, mode, job.OcrPageCount, ct);
            }

            job.FlagsJson = ExtractionValidator.Serialize(flags);
            job.Status = hasRedOrYellow ? ExtractionJobStatus.NeedsReview : ExtractionJobStatus.Succeeded;
            job.Error = null;
            job.CompletedAt = clock.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync(ct);

            // Không ghi nội dung OCR/PII vào log!
            logger.LogInformation("Hoàn tất job OCR {JobId} ({TaskType}, {Status}, {LatencyMs}ms, {Model})",
                job.Id, job.TaskType, job.Status, job.LatencyMs, job.ModelVersion);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            sw.Stop();
            job.LatencyMs = (int)sw.ElapsedMilliseconds;
            job.Error = ex.Message.Length > 400 ? ex.Message[..400] : ex.Message;
            job.Status = job.AttemptCount <= O.MaxRetries ? ExtractionJobStatus.Pending : ExtractionJobStatus.Failed;
            job.UpdatedAt = clock.GetUtcNow().UtcDateTime;
            if (job.TaskType == ExtractionTaskType.KbOcr && job.Status == ExtractionJobStatus.Failed && job.EntityId is { } kbId)
            {
                var doc = await db.KbDocuments.FirstOrDefaultAsync(d => d.Id == kbId, ct);
                if (doc is not null) doc.OcrStatus = "OcrFailed";
            }
            await db.SaveChangesAsync(ct);
            logger.LogWarning("Job OCR {JobId} ({TaskType}) lỗi lần {Attempt}: {ErrorType}",
                job.Id, job.TaskType, job.AttemptCount, ex.GetType().Name);
        }
    }

    private async Task SyncKbStatusAsync(DocumentExtractionJob job, string mode, int ocrPages, CancellationToken ct)
    {
        if (job.EntityType != "KbDocument" || job.EntityId is not { } docId) return;
        var doc = await db.KbDocuments.FirstOrDefaultAsync(d => d.Id == docId, ct);
        if (doc is null) return;
        doc.ExtractionMode = mode;
        doc.OcrPageCount = ocrPages;
        doc.OcrStatus = "NeedsApproval";
        doc.LastExtractionJobId = job.Id;
        doc.UpdatedAt = clock.GetUtcNow().UtcDateTime;
    }

    private async Task<ExtractionJobDto> ToDtoWithComparisonAsync(DocumentExtractionJob job, CancellationToken ct)
    {
        var flags = DeserializeSafe<List<ExtractionFlag>>(job.FlagsJson) ?? [];
        var comparison = new List<ExtractionComparisonRow>();

        if (!string.IsNullOrWhiteSpace(job.AiJson))
        {
            if (job.TaskType == ExtractionTaskType.AcceptanceLetter)
            {
                var ai = DeserializeSafe<AcceptanceLetterFields>(job.AiJson) ?? new AcceptanceLetterFields();
                var (valFlags, rows) = await BuildAcceptanceValidationAsync(job, ai, ct);
                if (flags.Count == 0) flags = valFlags.ToList();
                comparison = rows.ToList();
            }
            else if (job.TaskType == ExtractionTaskType.BusinessLicense)
            {
                var ai = DeserializeSafe<BusinessLicenseFields>(job.AiJson) ?? new BusinessLicenseFields();
                var (valFlags, rows) = await BuildBusinessLicenseValidationAsync(job, ai, ct);
                if (flags.Count == 0) flags = valFlags.ToList();
                comparison = rows.ToList();
            }
        }

        return new ExtractionJobDto(
            job.Id, job.TaskType, job.FileId, job.FileHash, job.EntityType, job.EntityId, job.ConsentGranted,
            job.Status, job.RawText, job.AiJson, job.FinalJson, flags, comparison,
            job.ModelVersion, job.PromptVersion, job.LatencyMs, job.PageCount, job.OcrPageCount,
            job.AttemptCount, job.CacheHit, job.Error, job.CreatedAt, job.CompletedAt);
    }

    private async Task<(IReadOnlyList<ExtractionFlag> Flags, IReadOnlyList<ExtractionComparisonRow> Rows)>
        BuildAcceptanceValidationAsync(DocumentExtractionJob job, AcceptanceLetterFields ai, CancellationToken ct)
    {
        Dictionary<string, string?>? declared = null;
        string? studentCode = null, studentName = null;
        DateTime? periodStart = null, periodEnd = null;

        if (job.EntityType == "Internship" && job.EntityId is { } internId)
        {
            var intern = await db.Internships.AsNoTracking()
                .Include(i => i.Student).ThenInclude(s => s.User)
                .Include(i => i.Period)
                .FirstOrDefaultAsync(i => i.Id == internId, ct);
            if (intern is not null)
            {
                studentCode = intern.Student.StudentCode;
                studentName = intern.Student.User.FullName;
                periodStart = intern.Period.StartDate;
                periodEnd = intern.Period.EndDate;
                declared = new(StringComparer.OrdinalIgnoreCase)
                {
                    ["companyName"] = intern.CompanyName,
                    ["companyTaxCode"] = intern.CompanyTaxCode,
                    ["workAddress"] = intern.WorkAddress,
                    ["positionTitle"] = intern.PositionTitle,
                    ["mentorName"] = intern.MentorName,
                    ["mentorEmail"] = intern.MentorEmail,
                    ["mentorPhone"] = intern.MentorPhone,
                    ["startDate"] = intern.StartDate.ToString("yyyy-MM-dd"),
                    ["endDate"] = intern.EndDate.ToString("yyyy-MM-dd")
                };
            }
        }
        else if (job.OwnerUserId is { } uid)
        {
            var student = await db.Students.AsNoTracking().Include(s => s.User).FirstOrDefaultAsync(s => s.UserId == uid, ct);
            if (student is not null)
            {
                studentCode = student.StudentCode;
                studentName = student.User.FullName;
            }
        }

        var taxExists = !string.IsNullOrWhiteSpace(ai.CompanyTaxCode) &&
                        await db.Companies.AsNoTracking().AnyAsync(c => c.TaxCode == ai.CompanyTaxCode && c.VerifyStatus == CompanyVerifyStatus.Verified, ct);

        return ExtractionValidator.ValidateAcceptance(ai, job.RawText, declared, studentCode, studentName, periodStart, periodEnd, taxExists);
    }

    private async Task<(IReadOnlyList<ExtractionFlag> Flags, IReadOnlyList<ExtractionComparisonRow> Rows)>
        BuildBusinessLicenseValidationAsync(DocumentExtractionJob job, BusinessLicenseFields ai, CancellationToken ct)
    {
        Dictionary<string, string?>? declared = null;
        var currentCompanyId = job.EntityType == "Company" ? job.EntityId : null;

        if (currentCompanyId is { } cid)
        {
            var c = await db.Companies.AsNoTracking().FirstOrDefaultAsync(x => x.Id == cid, ct);
            if (c is not null)
            {
                declared = new(StringComparer.OrdinalIgnoreCase)
                {
                    ["taxCode"] = c.TaxCode,
                    ["name"] = c.Name,
                    ["address"] = c.Address,
                    ["representativeName"] = c.RepresentativeName
                };
            }
        }

        var duplicateTax = !string.IsNullOrWhiteSpace(ai.TaxCode) &&
                           await db.Companies.AsNoTracking().AnyAsync(c => c.TaxCode == ai.TaxCode && c.Id != currentCompanyId, ct);

        return ExtractionValidator.ValidateBusinessLicense(ai, job.RawText, declared, duplicateTax);
    }

    private string ActiveModelKey() =>
        string.Equals(provider.ProviderName, "gemini", StringComparison.OrdinalIgnoreCase)
            ? (string.IsNullOrWhiteSpace(O.GeminiModel) ? "gemini-2.5-flash" : O.GeminiModel.Trim())
            : string.Equals(provider.ProviderName, "modal", StringComparison.OrdinalIgnoreCase)
                ? O.ModelVersion
                : provider.ProviderName;

    private async Task ValidateMagicBytesAsync(Attachment attachment, CancellationToken ct)
    {
        var ext = Path.GetExtension(attachment.FileName).ToLowerInvariant();
        if (ext is not (".pdf" or ".jpg" or ".jpeg" or ".png"))
            throw new BadRequestException("OCR chỉ hỗ trợ tệp PDF, JPG hoặc PNG.");

        await using var stream = storage.Open(attachment.StoredPath);
        var header = new byte[8];
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        if (read < 4)
            throw new BadRequestException("Tệp tải lên quá nhỏ hoặc bị hỏng.");

        var valid = ext switch
        {
            ".pdf" => header.AsSpan(0, read).StartsWith("%PDF-"u8),
            ".jpg" or ".jpeg" => read >= 3 && header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff,
            ".png" => read >= 8 && header is [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a],
            _ => false
        };
        Guard.Require(valid, "Nội dung tệp không khớp định dạng (magic bytes không hợp lệ).");
    }

    private void EnsureCanRead(DocumentExtractionJob job)
    {
        if (me.Role == Role.Admin) return;
        var uid = me.GetRequiredUserId();
        if (job.OwnerUserId != uid)
            throw new ForbiddenException("Bạn không có quyền xem kết quả OCR này.");
    }

    private static bool TryParseFileId(string? url, out Guid fileId)
    {
        const string prefix = "/api/files/";
        fileId = Guid.Empty;
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
        return Guid.TryParse(url[prefix.Length..].Split('?')[0], out fileId);
    }

    private static bool IsPdf(string fileName) =>
        string.Equals(Path.GetExtension(fileName), ".pdf", StringComparison.OrdinalIgnoreCase);

    private static T? DeserializeSafe<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return default;
        try { return JsonSerializer.Deserialize<T>(json, Json); }
        catch (JsonException) { return default; }
    }
}
