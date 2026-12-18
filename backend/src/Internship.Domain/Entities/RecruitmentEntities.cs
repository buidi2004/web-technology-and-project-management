using System.Text.Json;
using Internship.Domain.Common;
using Internship.Domain.Enums;

namespace Internship.Domain.Entities;

/// <summary>Cấu hình quy chế theo từng đợt thực tập (linh hoạt theo từng trường/khóa).</summary>
public sealed class PeriodConfig
{
    public int MinCredits { get; set; } = 70;
    public bool RequirePassedTtcs { get; set; }
    public int MinDurationWeeks { get; set; } = 6;
    public int MaxDurationWeeks { get; set; } = 8;
    public bool RequireProposal { get; set; }
    public int MinLogPercent { get; set; } = 80;
    public int MaxApplicationsPerStudent { get; set; } = 5;
    public int OfferExpiryDays { get; set; } = 3;
    public int MaxStudentsPerLecturer { get; set; } = 15;
    public int MaxReviewStudents { get; set; } = 15;
    public int ChangeCompanyWindowWeeks { get; set; } = 2;
    public int EvaluationOpenBeforeEndDays { get; set; } = 7;

    // Công thức điểm (tổng các thành phần áp dụng = 1.0)
    public decimal CompanyWeight { get; set; } = 0.4m;
    public decimal ProcessWeight { get; set; } = 0.2m;
    public decimal ReportWeight { get; set; } = 0.4m;
    public decimal ReviewerWeight { get; set; } = 0.0m;
    public decimal PassScore { get; set; } = 5.0m;

    public static PeriodConfig DefaultFor(InternshipType type) => type switch
    {
        InternshipType.Ttcs => new PeriodConfig
        {
            MinCredits = 70,
            RequirePassedTtcs = false,
            MinDurationWeeks = 6,
            MaxDurationWeeks = 8,
            RequireProposal = false,
            CompanyWeight = 0.4m,
            ProcessWeight = 0.2m,
            ReportWeight = 0.4m,
            ReviewerWeight = 0.0m
        },
        InternshipType.Tttn => new PeriodConfig
        {
            MinCredits = 110,
            RequirePassedTtcs = true,
            MinDurationWeeks = 10,
            MaxDurationWeeks = 15,
            RequireProposal = true,
            CompanyWeight = 0.3m,
            ProcessWeight = 0.0m,
            ReportWeight = 0.3m,
            ReviewerWeight = 0.4m
        },
        _ => new PeriodConfig()
    };
}

public class InternshipPeriod : Entity
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string Name { get; set; } = string.Empty;
    public InternshipType Type { get; set; }
    public PeriodStatus Status { get; set; } = PeriodStatus.Draft;
    public DateTime RegisterStart { get; set; }
    public DateTime RegisterEnd { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime ReportDeadline { get; set; }
    public DateTime GradingDeadline { get; set; }

    private string _configJson = "{}";
    private PeriodConfig? _config;

    /// <summary>JSON quy chế; gán giá trị sẽ xóa cache đã giải tuần tự hóa.</summary>
    public string ConfigJson
    {
        get => _configJson;
        set
        {
            _configJson = value;
            _config = null;
        }
    }

    public ICollection<JobPost> JobPosts { get; set; } = new List<JobPost>();
    public ICollection<Internship> Internships { get; set; } = new List<Internship>();

    /// <summary>Quy chế đã giải tuần tự hóa, cache theo instance để tránh deserialize lặp lại.</summary>
    public PeriodConfig GetConfig() => _config ??= ReadConfig();

    private PeriodConfig ReadConfig()
    {
        if (string.IsNullOrWhiteSpace(_configJson) || _configJson == "{}")
            return PeriodConfig.DefaultFor(Type);

        return JsonSerializer.Deserialize<PeriodConfig>(_configJson, JsonOptions)
            ?? PeriodConfig.DefaultFor(Type);
    }

    public void SetConfig(PeriodConfig config)
    {
        ConfigJson = JsonSerializer.Serialize(config, JsonOptions);
    }
}

public class JobPost : Entity
{
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public Guid PeriodId { get; set; }
    public InternshipPeriod Period { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public InternshipType InternshipType { get; set; }
    public string Major { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Requirements { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public WorkMode WorkMode { get; set; } = WorkMode.Onsite;
    public string? Allowance { get; set; }
    public int Quota { get; set; }
    public int AcceptedCount { get; set; }
    public DateTime Deadline { get; set; }
    public JobPostStatus Status { get; set; } = JobPostStatus.Draft;
    public string? RejectionReason { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }

    /// <summary>Optimistic concurrency token; BR-08 được bảo vệ bằng cập nhật chỉ tiêu nguyên tử.</summary>
    public byte[] RowVersion { get; set; } = [];

    public ICollection<Application> Applications { get; set; } = new List<Application>();

    public int RemainingQuota => Math.Max(0, Quota - AcceptedCount);
}

public class Application : Entity
{
    public Guid JobPostId { get; set; }
    public JobPost JobPost { get; set; } = null!;

    public Guid StudentId { get; set; }
    public StudentProfile Student { get; set; } = null!;

    public string CvUrl { get; set; } = string.Empty;
    public string? CoverLetter { get; set; }
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Sent;
    public DateTime? InterviewAt { get; set; }
    public string? InterviewLocation { get; set; }
    public string? InterviewNote { get; set; }
    public DateTime? OfferedAt { get; set; }
    public DateTime? OfferExpiresAt { get; set; }
    public string? OfferPositionTitle { get; set; }
    public Guid? OfferMentorUserId { get; set; }
    public string? OfferMentorName { get; set; }
    public DateTime? OfferStartDate { get; set; }
    public DateTime? OfferEndDate { get; set; }
    public DateTime? RespondedAt { get; set; }
    public string? RejectionReason { get; set; }
}
