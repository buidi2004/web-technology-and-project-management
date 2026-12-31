using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using InternshipEntity = Internship.Domain.Entities.Internship;
using JobApplication = Internship.Domain.Entities.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Internship.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    private static readonly ValueConverter<DateTime, DateTime> UtcConverter =
        new(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private static readonly ValueConverter<DateTime?, DateTime?> NullableUtcConverter =
        new(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

    public DbSet<User> Users => Set<User>();
    public DbSet<StudentProfile> Students => Set<StudentProfile>();
    public DbSet<LecturerProfile> Lecturers => Set<LecturerProfile>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanyMember> CompanyMembers => Set<CompanyMember>();
    public DbSet<InternshipPeriod> Periods => Set<InternshipPeriod>();
    public DbSet<JobPost> JobPosts => Set<JobPost>();
    public DbSet<JobApplication> Applications => Set<JobApplication>();
    public DbSet<InternshipEntity> Internships => Set<InternshipEntity>();
    public DbSet<WeeklyLog> WeeklyLogs => Set<WeeklyLog>();
    public DbSet<ReportSubmission> Reports => Set<ReportSubmission>();
    public DbSet<Evaluation> Evaluations => Set<Evaluation>();
    public DbSet<Meeting> Meetings => Set<Meeting>();
    public DbSet<CompanyFeedback> CompanyFeedbacks => Set<CompanyFeedback>();
    public DbSet<ChangeRequest> ChangeRequests => Set<ChangeRequest>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationEmailOutbox> NotificationEmailOutboxes => Set<NotificationEmailOutbox>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<FormTemplate> FormTemplates => Set<FormTemplate>();
    public DbSet<BlockchainRecord> BlockchainRecords => Set<BlockchainRecord>();
    public DbSet<BlockchainIssuer> BlockchainIssuers => Set<BlockchainIssuer>();
    public DbSet<PortalNews> PortalNews => Set<PortalNews>();
    public DbSet<GalleryPhoto> GalleryPhotos => Set<GalleryPhoto>();
    public DbSet<KbDocument> KbDocuments => Set<KbDocument>();
    public DbSet<KbChunk> KbChunks => Set<KbChunk>();
    public DbSet<ChatSession> ChatSessions => Set<ChatSession>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<DocumentExtractionJob> DocumentExtractionJobs => Set<DocumentExtractionJob>();

    public async Task HoldJobPostForApplicationAsync(Guid jobPostId, CancellationToken ct)
    {
        if (!Database.IsSqlServer()) return;
        // Hold the shared lock until the student transaction commits. Closing the post must wait.
        await Database.ExecuteSqlInterpolatedAsync(
            $"SELECT [Id] FROM [JobPosts] WITH (HOLDLOCK) WHERE [Id] = {jobPostId}", ct);
    }

    public async Task<T> WithStudentLockAsync<T>(Guid studentId, Func<Task<T>> action, CancellationToken ct)
    {
        if (!Database.IsSqlServer()) return await action();

        // Lock just this student until commit. Different students still contend on JobPost.RowVersion.
        return await Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            ChangeTracker.Clear();
            await using var transaction = await Database.BeginTransactionAsync(ct);
            await Database.ExecuteSqlInterpolatedAsync(
                $"SELECT [UserId] FROM [Students] WITH (UPDLOCK, HOLDLOCK) WHERE [UserId] = {studentId}", ct);
            var result = await action();
            await transaction.CommitAsync(ct);
            return result;
        });
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.Username).IsUnique();
            e.HasIndex(x => new { x.Role, x.Status });
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Username).HasMaxLength(100);
            e.Property(x => x.FullName).HasMaxLength(200);
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.FailedLoginCount).IsConcurrencyToken();
            e.Property(x => x.LockoutEndUtc).IsConcurrencyToken();
            e.Property(x => x.UpdatedAt).IsConcurrencyToken();
            e.HasOne(x => x.StudentProfile).WithOne(x => x.User).HasForeignKey<StudentProfile>(x => x.UserId);
            e.HasOne(x => x.LecturerProfile).WithOne(x => x.User).HasForeignKey<LecturerProfile>(x => x.UserId);
            e.HasOne(x => x.CompanyMember).WithOne(x => x.User).HasForeignKey<CompanyMember>(x => x.UserId);
        });

        b.Entity<StudentProfile>(e =>
        {
            e.HasKey(x => x.UserId);
            e.HasIndex(x => x.StudentCode).IsUnique();
            e.Property(x => x.StudentCode).HasMaxLength(50);
        });
        b.Entity<LecturerProfile>(e =>
        {
            e.HasKey(x => x.UserId);
            e.HasIndex(x => x.LecturerCode).IsUnique();
            e.Property(x => x.LecturerCode).HasMaxLength(50);
        });
        b.Entity<CompanyMember>(e =>
        {
            e.HasKey(x => x.UserId);
            e.HasIndex(x => x.CompanyId);
            e.HasOne(x => x.Company).WithMany(x => x.Members).HasForeignKey(x => x.CompanyId);
            e.Property(x => x.MemberRole).HasConversion<string>().HasMaxLength(30);
        });
        b.Entity<Attachment>().Property(x => x.UploadedByUserId).IsConcurrencyToken();
        b.Entity<Company>(e =>
        {
            e.HasIndex(x => x.TaxCode).IsUnique();
            e.HasIndex(x => x.VerifyStatus);
            e.Property(x => x.TaxCode).HasMaxLength(20);
            e.Property(x => x.VerifyStatus).HasConversion<string>().HasMaxLength(30).IsConcurrencyToken();
        });
        b.Entity<InternshipPeriod>(e =>
        {
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.ReportDeadline);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).IsConcurrencyToken();
            e.Property(x => x.UpdatedAt).IsConcurrencyToken();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        });
        b.Entity<JobPost>(e =>
        {
            e.HasIndex(x => new { x.Status, x.Deadline });
            e.HasIndex(x => new { x.CompanyId, x.Status });
            e.HasIndex(x => x.PeriodId);
            e.Property(x => x.InternshipType).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.WorkMode).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.Ignore(x => x.RemainingQuota);
        });
        b.Entity<JobApplication>(e =>
        {
            e.HasIndex(x => new { x.JobPostId, x.StudentId }).IsUnique();
            e.Property(x => x.Status).IsConcurrencyToken();
            e.HasIndex(x => new { x.JobPostId, x.Status });
            e.HasIndex(x => new { x.StudentId, x.Status });
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.OfferPositionTitle).HasMaxLength(200);
            e.Property(x => x.OfferMentorName).HasMaxLength(200);
            e.HasOne(x => x.Student).WithMany(x => x.Applications).HasForeignKey(x => x.StudentId);
        });
        b.Entity<InternshipEntity>(e =>
        {
            e.HasIndex(x => new { x.PeriodId, x.Status });
            e.HasIndex(x => new { x.Status, x.StartDate });
            e.HasIndex(x => x.StudentId);
            e.HasIndex(x => x.LecturerId);
            e.HasIndex(x => x.ReviewerId);
            e.HasIndex(x => x.CompanyId);
            e.Property(x => x.Source).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.HasOne(x => x.Student).WithMany(x => x.Internships).HasForeignKey(x => x.StudentId);
            e.HasOne(x => x.Lecturer).WithMany(x => x.SupervisedInternships).HasForeignKey(x => x.LecturerId);
            e.HasOne(x => x.Reviewer).WithMany(x => x.ReviewedInternships).HasForeignKey(x => x.ReviewerId);
            e.Ignore(x => x.TotalWeeks);
            e.Property(x => x.CompanyScore).HasPrecision(4, 2);
            e.Property(x => x.ProcessScore).HasPrecision(4, 2);
            e.Property(x => x.ReportScore).HasPrecision(4, 2);
            e.Property(x => x.ReviewerScore).HasPrecision(4, 2);
            e.Property(x => x.FinalScore).HasPrecision(4, 1);
        });
        b.Entity<WeeklyLog>(e =>
        {
            e.HasIndex(x => new { x.InternshipId, x.WeekNo }).IsUnique();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        });
        b.Entity<ReportSubmission>(e =>
        {
            e.HasIndex(x => new { x.InternshipId, x.Type });
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        });
        b.Entity<Evaluation>(e =>
        {
            e.HasIndex(x => new { x.InternshipId, x.EvaluatorRole }).IsUnique();
            e.Property(x => x.EvaluatorRole).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Score).HasPrecision(4, 2);
        });
        b.Entity<ChangeRequest>(e =>
        {
            e.HasIndex(x => new { x.InternshipId, x.Status });
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        });
        b.Entity<Meeting>(e =>
        {
            e.HasIndex(x => new { x.InternshipId, x.ScheduledAt });
            e.Property(x => x.LocationOrLink).HasMaxLength(300);
        });
        b.Entity<CompanyFeedback>(e =>
        {
            e.HasIndex(x => x.InternshipId).IsUnique();
        });
        b.Entity<Notification>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.IsRead });
            e.HasIndex(x => new { x.UserId, x.CreatedAt });
            e.Property(x => x.Channel).HasConversion<string>().HasMaxLength(20);
        });
        b.Entity<NotificationEmailOutbox>(e =>
        {
            e.HasIndex(x => new { x.SentAt, x.LastAttemptAt });
            e.HasOne<Notification>().WithOne()
                .HasForeignKey<NotificationEmailOutbox>(x => x.NotificationId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<AuditLog>(e =>
        {
            e.HasIndex(x => new { x.EntityType, x.EntityId });
            e.HasIndex(x => x.CreatedAt);
        });
        b.Entity<BlockchainRecord>(e =>
        {
            e.HasIndex(x => x.RecordIdHex).IsUnique();
            e.HasIndex(x => new { x.Status, x.CreatedAt });
            e.HasIndex(x => new { x.InternshipId, x.RecordType, x.Status });
            e.HasIndex(x => x.InternshipId);
            e.Property(x => x.RecordType).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.RecordIdHex).HasMaxLength(80);
            e.HasOne(x => x.ReplacedBy).WithMany().HasForeignKey(x => x.ReplacedById);
        });

        // ---- RAG Chatbot (TV1): kb_documents, kb_chunks, chat_sessions, chat_messages ----
        b.Entity<KbDocument>(e =>
        {
            e.ToTable("kb_documents");
            e.HasIndex(x => x.IsActive);
            e.Property(x => x.Title).HasMaxLength(300);
            e.Property(x => x.Category).HasMaxLength(50);
            e.Property(x => x.VisibilityRoles).HasMaxLength(200);
            e.Property(x => x.FileName).HasMaxLength(300);
            e.Property(x => x.EmbeddingModel).HasMaxLength(100);
            e.Property(x => x.UpdatedByName).HasMaxLength(200);
            e.Property(x => x.ExtractionMode).HasMaxLength(20);
            e.Property(x => x.OcrStatus).HasMaxLength(30);
        });
        b.Entity<KbChunk>(e =>
        {
            e.ToTable("kb_chunks");
            e.HasIndex(x => new { x.DocumentId, x.ChunkIndex }).IsUnique();
            e.HasIndex(x => x.EmbeddingModel);
            e.Property(x => x.EmbeddingModel).HasMaxLength(100);
            e.HasOne(x => x.Document).WithMany(x => x.Chunks).HasForeignKey(x => x.DocumentId);
        });
        b.Entity<ChatSession>(e =>
        {
            e.ToTable("chat_sessions");
            e.HasIndex(x => new { x.UserId, x.LastMessageAt });
            e.Property(x => x.Role).HasMaxLength(30);
            e.Property(x => x.Title).HasMaxLength(200);
        });
        b.Entity<ChatMessage>(e =>
        {
            e.ToTable("chat_messages");
            e.HasIndex(x => new { x.SessionId, x.CreatedAt });
            e.HasIndex(x => new { x.Sender, x.CreatedAt });
            e.Property(x => x.Sender).HasMaxLength(20);
            e.HasOne(x => x.Session).WithMany(x => x.Messages).HasForeignKey(x => x.SessionId);
        });
        // ---- OCR & Vision P1: bảng hàng đợi kiêm lưu vết kết quả + đối chiếu ----
        b.Entity<DocumentExtractionJob>(e =>
        {
            e.ToTable("document_extraction_jobs");
            e.HasIndex(x => new { x.Status, x.CreatedAt });
            e.HasIndex(x => new { x.FileHash, x.TaskType, x.ModelVersion, x.PromptVersion });
            e.HasIndex(x => new { x.EntityType, x.EntityId, x.CreatedAt });
            e.HasIndex(x => new { x.OwnerUserId, x.CreatedAt });
            e.Property(x => x.TaskType).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.FileHash).HasMaxLength(128);
            e.Property(x => x.EntityType).HasMaxLength(40);
            e.Property(x => x.ModelVersion).HasMaxLength(80);
            e.Property(x => x.PromptVersion).HasMaxLength(40);
            e.Property(x => x.Error).HasMaxLength(500);
        });

        foreach (var fk in b.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
        // Đoạn văn / tin nhắn là dữ liệu phụ thuộc: xóa tài liệu hoặc phiên thì xóa theo.
        b.Entity<KbChunk>().HasOne(x => x.Document).WithMany(x => x.Chunks).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ChatMessage>().HasOne(x => x.Session).WithMany(x => x.Messages).OnDelete(DeleteBehavior.Cascade);

        // SQL Server datetime2 không lưu Kind — luôn đọc ra Utc.
        foreach (var p in b.Model.GetEntityTypes().SelectMany(t => t.GetProperties()))
        {
            if (p.ClrType == typeof(DateTime)) p.SetValueConverter(UtcConverter);
            else if (p.ClrType == typeof(DateTime?)) p.SetValueConverter(NullableUtcConverter);
                    }

        base.OnModelCreating(b);
    }
}
