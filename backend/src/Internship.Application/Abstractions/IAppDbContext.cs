using Internship.Domain.Entities;
using InternshipEntity = Internship.Domain.Entities.Internship;
using JobApplication = Internship.Domain.Entities.Application;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Abstractions;

/// <summary>Cổng truy cập dữ liệu của tầng Application. Infrastructure cài đặt bằng EF Core.</summary>
public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<StudentProfile> Students { get; }
    DbSet<LecturerProfile> Lecturers { get; }
    DbSet<Company> Companies { get; }
    DbSet<CompanyMember> CompanyMembers { get; }
    DbSet<InternshipPeriod> Periods { get; }
    DbSet<JobPost> JobPosts { get; }
    DbSet<JobApplication> Applications { get; }
    DbSet<InternshipEntity> Internships { get; }
    DbSet<WeeklyLog> WeeklyLogs { get; }
    DbSet<ReportSubmission> Reports { get; }
    DbSet<Evaluation> Evaluations { get; }
    DbSet<Meeting> Meetings { get; }
    DbSet<CompanyFeedback> CompanyFeedbacks { get; }
    DbSet<ChangeRequest> ChangeRequests { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<NotificationEmailOutbox> NotificationEmailOutboxes { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<Attachment> Attachments { get; }
    DbSet<FormTemplate> FormTemplates { get; }
    DbSet<BlockchainRecord> BlockchainRecords { get; }
    DbSet<BlockchainIssuer> BlockchainIssuers { get; }
    DbSet<PortalNews> PortalNews { get; }
    DbSet<GalleryPhoto> GalleryPhotos { get; }
    DbSet<KbDocument> KbDocuments { get; }
    DbSet<KbChunk> KbChunks { get; }
    DbSet<ChatSession> ChatSessions { get; }
    DbSet<ChatMessage> ChatMessages { get; }
    DbSet<DocumentExtractionJob> DocumentExtractionJobs { get; }
    // Serialize limits and offer acceptance across all requests for the same student.
    Task HoldJobPostForApplicationAsync(Guid jobPostId, CancellationToken ct);
    Task<T> WithStudentLockAsync<T>(Guid studentId, Func<Task<T>> action, CancellationToken ct);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
