using Internship.Application.Abstractions;
using Internship.Application.Common.Options;
using Internship.Application.Services;
using Internship.Application.Services.Extraction;
using Internship.Application.Services.Rag;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Infrastructure.Extraction;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Internship.Application.UnitTests.Extraction;

public sealed class DocumentExtractionServiceTests
{
    private static readonly byte[] ValidJpg = [0xff, 0xd8, 0xff, 0xe0, 0x00, 0x10, 0x4a, 0x46, 0x49, 0x46];

    private static (DocumentExtractionService Svc, Internship.Infrastructure.Persistence.AppDbContext Db, FakeCurrentUser Me, MemoryStorage Storage, FakeTimeProvider Clock) CreateSut(
        IDocumentExtractionProvider? customProvider = null,
        Action<DocumentExtractionOptions>? configure = null)
    {
        var db = TestDb.Create();
        var (student, _) = TestDb.AddStudent(db, "0023414259");
        db.SaveChanges();

        var me = new FakeCurrentUser(student.Id, Role.Student);
        var storage = new MemoryStorage();
        var opt = new DocumentExtractionOptions { Provider = "modal", ModelVersion = "qwen3.5-4b-bf16", ConsentRequired = true, MaxActiveJobsPerUser = 3 };
        configure?.Invoke(opt);
        var opts = Options.Create(opt);
        var clock = new FakeTimeProvider();
        var ragOpts = TestDb.Rag();
        var indexer = new KnowledgeIndexer(db, new LocalHashingEmbeddingProvider(256), new NoopVectorStore(), new RagQueryCache(), ragOpts, clock, NullLogger<KnowledgeIndexer>.Instance);
        var svc = new DocumentExtractionService(
            db, me, storage,
            new StubPdfInspector(),
            customProvider ?? new FakeExtractionProvider(),
            indexer,
            new Notifier(db, me),
            opts,
            clock,
            NullLogger<DocumentExtractionService>.Instance);
        return (svc, db, me, storage, clock);
    }

    private static async Task<Attachment> AddAttachmentAsync(Internship.Infrastructure.Persistence.AppDbContext db, MemoryStorage storage, Guid ownerId, string fileName, byte[] content, string category = "acceptance")
    {
        var saved = await storage.SaveAsync(new MemoryStream(content), fileName, category);
        var att = new Attachment { UploadedByUserId = ownerId, Category = category, FileName = fileName, StoredPath = saved.StoredPath, ContentType = "image/jpeg", SizeBytes = saved.SizeBytes, Sha256Hash = saved.Sha256 };
        db.Attachments.Add(att);
        await db.SaveChangesAsync();
        return att;
    }

    [Fact]
    public async Task CreateAsync_RejectsWithoutConsent()
    {
        var (svc, db, me, storage, _) = CreateSut();
        var att = await AddAttachmentAsync(db, storage, me.GetRequiredUserId(), "giay.jpg", ValidJpg);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            svc.CreateAsync(new CreateExtractionRequest(att.Id, ExtractionTaskType.AcceptanceLetter, ConsentGranted: false), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_FailsClosed_WhenProviderDisabled()
    {
        var (svc, db, me, storage, _) = CreateSut(new DisabledDocumentExtractionProvider());
        var att = await AddAttachmentAsync(db, storage, me.GetRequiredUserId(), "giay.jpg", ValidJpg);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            svc.CreateAsync(new CreateExtractionRequest(att.Id, ExtractionTaskType.AcceptanceLetter, ConsentGranted: true), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_BlocksMislabeledMagicBytes()
    {
        var (svc, db, me, storage, _) = CreateSut();
        var att = await AddAttachmentAsync(db, storage, me.GetRequiredUserId(), "fake.pdf", "not a pdf file content"u8.ToArray());

        await Assert.ThrowsAsync<BadRequestException>(() =>
            svc.CreateAsync(new CreateExtractionRequest(att.Id, ExtractionTaskType.AcceptanceLetter, ConsentGranted: true), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_EnforcesPerUserActiveJobCap()
    {
        var (svc, db, me, storage, _) = CreateSut(configure: o => o.MaxActiveJobsPerUser = 2);
        var uid = me.GetRequiredUserId();
        var a1 = await AddAttachmentAsync(db, storage, uid, "g1.jpg", [.. ValidJpg, 1]);
        var a2 = await AddAttachmentAsync(db, storage, uid, "g2.jpg", [.. ValidJpg, 2]);
        var a3 = await AddAttachmentAsync(db, storage, uid, "g3.jpg", [.. ValidJpg, 3]);

        await svc.CreateAsync(new CreateExtractionRequest(a1.Id, ExtractionTaskType.AcceptanceLetter, ConsentGranted: true), CancellationToken.None);
        await svc.CreateAsync(new CreateExtractionRequest(a2.Id, ExtractionTaskType.AcceptanceLetter, ConsentGranted: true), CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() =>
            svc.CreateAsync(new CreateExtractionRequest(a3.Id, ExtractionTaskType.AcceptanceLetter, ConsentGranted: true), CancellationToken.None));
    }

    [Fact]
    public async Task ProcessPending_CachesSameSha256_AndRecordsFinalJson()
    {
        var (svc, db, me, storage, _) = CreateSut();
        var att = await AddAttachmentAsync(db, storage, me.GetRequiredUserId(), "giay.jpg", [.. ValidJpg, 9]);

        var first = await svc.CreateAsync(new CreateExtractionRequest(att.Id, ExtractionTaskType.AcceptanceLetter, ConsentGranted: true), CancellationToken.None);
        Assert.Equal(ExtractionJobStatus.Pending, first.Status);

        var count = await svc.ProcessPendingAsync(1, CancellationToken.None);
        Assert.Equal(1, count);

        var done = await svc.GetAsync(first.Id, CancellationToken.None);
        Assert.True(done.Status is ExtractionJobStatus.Succeeded or ExtractionJobStatus.NeedsReview);
        Assert.NotNull(done.AiJson);

        var second = await svc.CreateAsync(new CreateExtractionRequest(att.Id, ExtractionTaskType.AcceptanceLetter, ConsentGranted: true), CancellationToken.None);
        Assert.True(second.CacheHit);

        var withFinal = await svc.RecordFinalAsync(first.Id, new RecordFinalExtractionRequest(new Dictionary<string, string?> { ["companyTaxCode"] = "0312345678" }), CancellationToken.None);
        Assert.NotNull(withFinal.FinalJson);
    }

    [Fact]
    public async Task ProcessPending_RecoversStaleProcessingJob()
    {
        var (svc, db, me, storage, clock) = CreateSut();
        var att = await AddAttachmentAsync(db, storage, me.GetRequiredUserId(), "stale.jpg", [.. ValidJpg, 7]);
        var job = await svc.CreateAsync(new CreateExtractionRequest(att.Id, ExtractionTaskType.AcceptanceLetter, ConsentGranted: true), CancellationToken.None);

        var entity = db.DocumentExtractionJobs.First(j => j.Id == job.Id);
        entity.Status = ExtractionJobStatus.Processing;
        entity.AttemptCount = 1;
        entity.UpdatedAt = clock.GetUtcNow().UtcDateTime.AddMinutes(-10);
        await db.SaveChangesAsync();

        var processed = await svc.ProcessPendingAsync(1, CancellationToken.None);
        Assert.Equal(1, processed);

        var recovered = await svc.GetAsync(job.Id, CancellationToken.None);
        Assert.True(recovered.Status is ExtractionJobStatus.Succeeded or ExtractionJobStatus.NeedsReview);
        Assert.Equal(2, recovered.AttemptCount);
    }

    [Fact]
    public async Task GetAsync_BlocksOtherStudent()
    {
        var (svc, db, me, storage, _) = CreateSut();
        var (other, _) = TestDb.AddStudent(db, "0023499999");
        var att = await AddAttachmentAsync(db, storage, me.GetRequiredUserId(), "giay.jpg", ValidJpg);

        var job = await svc.CreateAsync(new CreateExtractionRequest(att.Id, ExtractionTaskType.AcceptanceLetter, ConsentGranted: true), CancellationToken.None);
        me.UserId = other.Id;

        await Assert.ThrowsAsync<ForbiddenException>(() => svc.GetAsync(job.Id, CancellationToken.None));
    }

    private sealed class FakeExtractionProvider : IDocumentExtractionProvider
    {
        public string ProviderName => "modal";
        public bool IsEnabled => true;
        public Task<ExtractionProviderResult> ExtractAsync(ExtractionProviderRequest request, CancellationToken ct = default) =>
            Task.FromResult(new ExtractionProviderResult(
                "FPT Software MST 0312345678 email mentor@fpt.vn",
                ExtractionValidator.Serialize(new AcceptanceLetterFields(
                    CompanyName: "FPT Software",
                    CompanyTaxCode: "0312345678",
                    WorkAddress: "Phường 1, Cao Lãnh, Đồng Tháp",
                    MentorName: "Nguyễn Mentor",
                    MentorEmail: "mentor@fpt.vn")),
                "Qwen/Qwen3.5-4B",
                120,
                1,
                1,
                []));
    }

    private sealed class StubPdfInspector : IPdfTextInspector
    {
        public PdfInspectionResult Inspect(Stream pdfStream, int minCharsPerPage, int maxPages) =>
            new(1, 1, "Scanned", "", [1], [new PdfPageInspection(1, 0, true, "")]);
    }

    private sealed class NoopVectorStore : IVectorStore
    {
        public string ProviderName => "noop";
        public Task<VectorStoreHealth> HealthAsync(CancellationToken ct = default) => Task.FromResult(new VectorStoreHealth("noop", true, "kb", 0, "ok"));
        public Task EnsureCollectionAsync(int dimensions, CancellationToken ct = default) => Task.CompletedTask;
        public Task UpsertAsync(IReadOnlyList<VectorPoint> points, CancellationToken ct = default) => Task.CompletedTask;
        public Task SetDocumentActiveAsync(Guid documentId, bool isActive, CancellationToken ct = default) => Task.CompletedTask;
        public Task DeleteByDocumentAsync(Guid documentId, CancellationToken ct = default) => Task.CompletedTask;
        public Task ClearAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyList<VectorSearchHit>> SearchAsync(float[] queryVector, string role, string embeddingModel, int topK, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<VectorSearchHit>>([]);
    }
}
