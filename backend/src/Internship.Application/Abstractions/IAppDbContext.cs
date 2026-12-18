using System.Data;
using Internship.Domain.Entities;
using InternshipEntity = Internship.Domain.Entities.Internship;
using JobApplication = Internship.Domain.Entities.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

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
    Task<IDbContextTransaction?> BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken = default);
    Task LockStudentApplicationsAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task<bool> TryReserveJobPostQuotaAsync(Guid jobPostId, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
