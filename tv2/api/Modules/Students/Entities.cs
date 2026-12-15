using Internship.SharedContracts;

namespace Internship.Modules.Students;

public sealed class StudentProfile
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = "";
    public string MajorCode { get; set; } = "";
    public int YearOfStudy { get; set; }
    public string? YearOfStudyOther { get; set; }
    public string Bio { get; set; } = "";
    public DateOnly? PreferredStartDate { get; set; }
    public int? PreferredDurationWeeks { get; set; }
    public Guid? DefaultCvId { get; set; }
    public long Version { get; set; } = 1;
    public List<StudentSkill> Skills { get; set; } = [];
    public List<StudentProvince> Provinces { get; set; } = [];
    public List<StudentMode> Modes { get; set; } = [];
}
public sealed class StudentSkill
{ public Guid UserId { get; set; } public string SkillCode { get; set; } = ""; public string? ProofUrl { get; set; } }
public sealed class StudentProvince
{ public Guid UserId { get; set; } public string ProvinceCode { get; set; } = ""; public string? CityCodesJson { get; set; } }
public sealed class StudentMode
{ public Guid UserId { get; set; } public WorkMode WorkMode { get; set; } }
public sealed class StudentCv
{
    public Guid Id { get; set; }
    public Guid StudentUserId { get; set; }
    public string FileKey { get; set; } = "";
    public string Filename { get; set; } = "";
    public string ContentType { get; set; } = "application/pdf";
    public long SizeBytes { get; set; }
    public string Sha256 { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? ArchivedAt { get; set; }
    public string? DisplayName { get; set; }
    public string? PrivateNote { get; set; }
    public CvRef ToRef() => new(Id, StudentUserId, Filename, SizeBytes, CreatedAt, ArchivedAt);
    public OwnerCvDto ToOwnerDto() => new(Id, StudentUserId, Filename, SizeBytes, CreatedAt, ArchivedAt, DisplayName, PrivateNote);
}
