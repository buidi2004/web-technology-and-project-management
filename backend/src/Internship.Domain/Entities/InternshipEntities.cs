using Internship.Domain.Common;
using Internship.Domain.Enums;

namespace Internship.Domain.Entities;

public class Internship : Entity
{
    public Guid PeriodId { get; set; }
    public InternshipPeriod Period { get; set; } = null!;

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }

    public Guid? ApplicationId { get; set; }

    public Guid? LecturerId { get; set; }
    public LecturerProfile? Lecturer { get; set; }

    public Guid? ReviewerId { get; set; }
    public LecturerProfile? Reviewer { get; set; }

    public Guid? MentorUserId { get; set; }

    public InternshipSource Source { get; set; }
    public InternshipStatus Status { get; set; } = InternshipStatus.Draft;

    public string CompanyName { get; set; } = string.Empty;
    public string? CompanyTaxCode { get; set; }
    public string WorkAddress { get; set; } = string.Empty;
    public string PositionTitle { get; set; } = string.Empty;
    public string MentorName { get; set; } = string.Empty;
    public string MentorEmail { get; set; } = string.Empty;
    public string? MentorPhone { get; set; }
    public string? AcceptanceLetterUrl { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public string? ReviewNote { get; set; }
    public string? EligibilityExceptionReason { get; set; }
    public string? CancellationReason { get; set; }

    public decimal? CompanyScore { get; set; }
    public decimal? ProcessScore { get; set; }
    public decimal? ReportScore { get; set; }
    public decimal? ReviewerScore { get; set; }
    public decimal? FinalScore { get; set; }
    public bool IsScorePublished { get; set; }
    public DateTime? ScorePublishedAt { get; set; }
    public bool IsScoreLocked { get; set; }

    public ICollection<WeeklyLog> WeeklyLogs { get; set; } = new List<WeeklyLog>();
    public ICollection<ReportSubmission> Reports { get; set; } = new List<ReportSubmission>();
    public ICollection<Evaluation> Evaluations { get; set; } = new List<Evaluation>();
    public ICollection<Meeting> Meetings { get; set; } = new List<Meeting>();
    public ICollection<ChangeRequest> ChangeRequests { get; set; } = new List<ChangeRequest>();
    public ICollection<BlockchainRecord> BlockchainRecords { get; set; } = new List<BlockchainRecord>();

    public int TotalWeeks => Math.Max(1, (int)Math.Ceiling((EndDate.Date - StartDate.Date).TotalDays / 7.0));
}

public class WeeklyLog : Entity
{
    public Guid InternshipId { get; set; }
    public Internship Internship { get; set; } = null!;

    public int WeekNo { get; set; }
    public string TasksDone { get; set; } = string.Empty;
    public string Results { get; set; } = string.Empty;
    public string? Difficulties { get; set; }
    public string? NextWeekPlan { get; set; }
    public string? AttachmentUrl { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public bool IsLate { get; set; }
    public WeeklyLogStatus Status { get; set; } = WeeklyLogStatus.Submitted;

    public bool MentorConfirmed { get; set; }
    public DateTime? MentorConfirmedAt { get; set; }
    public string? MentorNote { get; set; }

    public string? LecturerComment { get; set; }
    public DateTime? LecturerReviewedAt { get; set; }
}

public class ReportSubmission : Entity
{
    public Guid InternshipId { get; set; }
    public Internship Internship { get; set; } = null!;

    public ReportType Type { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string FileSha256 { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    public ReportStatus Status { get; set; } = ReportStatus.Submitted;
    public string? Feedback { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public bool IsLocked { get; set; }
}

public class Evaluation : Entity
{
    public Guid InternshipId { get; set; }
    public Internship Internship { get; set; } = null!;

    public Guid EvaluatorId { get; set; }
    public EvaluatorRole EvaluatorRole { get; set; }
    public string CriteriaJson { get; set; } = "[]";
    public decimal Score { get; set; }
    public string? Comment { get; set; }
    public string? SignedFileUrl { get; set; }
    public bool IsDraft { get; set; } = true;
    public bool IsLocked { get; set; }
    public DateTime? SubmittedAt { get; set; }

    public string? UnlockReason { get; set; }
    public Guid? UnlockedByUserId { get; set; }
    public DateTime? UnlockedAt { get; set; }
}

public class Meeting : Entity
{
    public Guid InternshipId { get; set; }
    public Internship Internship { get; set; } = null!;

    public Guid LecturerId { get; set; }
    public DateTime ScheduledAt { get; set; }
    public string LocationOrLink { get; set; } = string.Empty;
    public string Agenda { get; set; } = string.Empty;
    public string? Minutes { get; set; }
}

public class CompanyFeedback : Entity
{
    public Guid InternshipId { get; set; }
    public Internship Internship { get; set; } = null!;

    public Guid StudentId { get; set; }
    public Guid CompanyId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
}
