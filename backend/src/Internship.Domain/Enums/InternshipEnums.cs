namespace Internship.Domain.Enums;

public enum Role
{
    Student,
    Lecturer,
    CompanyMember,
    Admin
}

public enum UserStatus
{
    Active,
    PendingVerification,
    Locked,
    Inactive
}

public enum CompanyVerifyStatus
{
    Pending,
    Verified,
    Rejected,
    Locked
}

public enum CompanyMemberRole
{
    Admin,
    Hr,
    Mentor
}

public enum InternshipType
{
    Ttcs,
    Tttn
}

public enum PeriodStatus
{
    Draft,
    Open,
    Closed
}

public enum WorkMode
{
    Onsite,
    Hybrid,
    Remote
}

public enum JobPostStatus
{
    Draft,
    PendingApproval,
    Open,
    QuotaReached,
    Expired,
    Closed,
    Rejected
}

public enum ApplicationStatus
{
    Sent,
    UnderReview,
    Interview,
    Offered,
    Accepted,
    Rejected,
    Withdrawn,
    Expired
}

public enum InternshipSource
{
    SystemOffer,
    SelfFound,
    FacultyAssigned
}

public enum InternshipStatus
{
    Draft,
    Pending,
    NeedsRevision,
    Approved,
    Active,
    Grading,
    Passed,
    Failed,
    Rejected,
    Cancelled
}

public enum WeeklyLogStatus
{
    Submitted,
    Late,
    Approved,
    NeedsRevision
}

public enum ReportType
{
    Proposal,
    FinalReport
}

public enum ReportStatus
{
    Submitted,
    Approved,
    NeedsRevision,
    Locked
}

public enum EvaluatorRole
{
    Company,
    LecturerProcess,
    LecturerReport,
    Reviewer
}

public enum ChangeRequestType
{
    ChangeCompany,
    CancelInternship
}

public enum ChangeRequestStatus
{
    Pending,
    LecturerApproved,
    Approved,
    Rejected
}

public enum NotificationChannel
{
    Web,
    Email,
    Both
}

public enum BlockchainRecordType
{
    Certificate,
    FinalReportHash,
    EvaluationHash
}

public enum BlockchainRecordStatus
{
    Queued,
    Sent,
    Confirmed,
    Failed,
    Revoked
}

public enum VerificationOutcome
{
    Valid,
    Revoked,
    Mismatch,
    NotFound
}

public enum ExtractionTaskType
{
    AcceptanceLetter,
    BusinessLicense,
    KbOcr
}

public enum ExtractionJobStatus
{
    Pending,
    Processing,
    Succeeded,
    NeedsReview,
    Failed,
    SkippedConsent
}
