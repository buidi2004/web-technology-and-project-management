using Internship.Modules.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Internship.Infrastructure;

// TV1's ONE AppDbContext implements this interface; no second production context.
public interface IStudentsDbContext
{
    DbSet<StudentProfile> StudentProfiles { get; }
    DbSet<StudentSkill> StudentSkills { get; }
    DbSet<StudentProvince> StudentProvinces { get; }
    DbSet<StudentMode> StudentModes { get; }
    DbSet<StudentCv> StudentCvs { get; }
    DatabaseFacade Database { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
