using Internship.Domain.Common;
using Internship.Domain.Enums;

namespace Internship.Domain.Entities;

public class User : Entity
{
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public Role Role { get; set; } = Role.Student;
    public UserStatus Status { get; set; } = UserStatus.Active;
    public bool EmailVerified { get; set; } = true;
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutEndUtc { get; set; }

    public void MarkCredentialsChanged(DateTime utcNow)
    {
        UpdatedAt = UpdatedAt is { } previous && previous >= utcNow ? previous.AddTicks(1) : utcNow;
    }

    public StudentProfile? StudentProfile { get; set; }
    public LecturerProfile? LecturerProfile { get; set; }
    public CompanyMember? CompanyMember { get; set; }
}

public class StudentProfile
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string StudentCode { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public string Major { get; set; } = string.Empty;
    public int Credits { get; set; }
    public bool HasPassedTtcs { get; set; }
    public string? Skills { get; set; }
    public string? Bio { get; set; }
    public string? CvUrl { get; set; }
    /// <summary>Tuân thủ Luật Bảo vệ dữ liệu cá nhân: SV đồng ý chia sẻ CV cho DN.</summary>
    public bool CvShareConsent { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Application> Applications { get; set; } = new List<Application>();
    public ICollection<Internship> Internships { get; set; } = new List<Internship>();
}

public class LecturerProfile
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string LecturerCode { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string? Specialization { get; set; }
    public string? AvatarUrl { get; set; }
    public int MaxStudents { get; set; } = 15;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Internship> SupervisedInternships { get; set; } = new List<Internship>();
    public ICollection<Internship> ReviewedInternships { get; set; } = new List<Internship>();
}

public class Company : Entity
{
    public string TaxCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Industry { get; set; }
    public string? Website { get; set; }
    public string? Description { get; set; }
    public string? LogoUrl { get; set; }
    public string RepresentativeName { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public string? ContactPhone { get; set; }
    public string? ProofDocumentUrl { get; set; }
    public CompanyVerifyStatus VerifyStatus { get; set; } = CompanyVerifyStatus.Pending;
    public string? VerifyNote { get; set; }
    public Guid? VerifiedByUserId { get; set; }
    public DateTime? VerifiedAt { get; set; }

    public ICollection<CompanyMember> Members { get; set; } = new List<CompanyMember>();
    public ICollection<JobPost> JobPosts { get; set; } = new List<JobPost>();
    public ICollection<Internship> Internships { get; set; } = new List<Internship>();
}

public class CompanyMember
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public CompanyMemberRole MemberRole { get; set; } = CompanyMemberRole.Hr;
    public string Position { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
