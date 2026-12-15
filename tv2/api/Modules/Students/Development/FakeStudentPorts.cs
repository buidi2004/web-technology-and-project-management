using Internship.SharedContracts;
using Microsoft.Extensions.Hosting;

namespace Internship.Modules.Students.Development;

/// <summary>Consumer fixture for M4/M5 only. Never register in Integration/Production.</summary>
public sealed class FakeStudentPorts : IStudentReadPort, ICvReadPort
{
    public static readonly Guid StudentId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    public static readonly Guid CvId = Guid.Parse("20000000-0000-0000-0000-000000000001");
    private readonly string fixturePath;
    public bool MissingStudent { get; init; }
    public bool ArchivedCv { get; init; }
    public FakeStudentPorts(IHostEnvironment environment, string fixturePath)
    {
        if (!environment.IsDevelopment()) throw new InvalidOperationException("FakeStudentPorts is Development-only.");
        this.fixturePath = fixturePath;
    }
    public Task<StudentMatch?> GetMatchAsync(Guid userId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<StudentMatch?>(MissingStudent || userId != StudentId ? null : new(StudentId, "Nguyễn Minh An (hư cấu)", "DEMO2026001", "IT", ["PYTHON", "SQL", "GIT"], ["HN"], [WorkMode.HYBRID], new DateOnly(2027, 1, 1), 12, true));
    }
    public async Task<StudentSummary?> GetSummaryAsync(Guid userId, CancellationToken ct)
    { var m = await GetMatchAsync(userId, ct); return m is null ? null : new(m.StudentUserId, m.FullName, m.MajorCode); }
    public Task<StudentMatch?> LockStudentAsync(Guid userId, CancellationToken ct) => GetMatchAsync(userId, ct);
    public Task<CvRef?> GetOwnedAsync(Guid cvId, Guid userId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<CvRef?>(cvId != CvId || userId != StudentId ? null : new(CvId, StudentId, "cv-demo-frontend.pdf", new FileInfo(fixturePath).Length, new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc), ArchivedCv ? new DateTime(2026, 12, 12, 1, 0, 0, DateTimeKind.Utc) : null));
    }
    public async Task<CvRef?> LockOwnedForApplyAsync(Guid cvId, Guid userId, CancellationToken ct)
    { var cv = await GetOwnedAsync(cvId, userId, ct); if (cv?.ArchivedAt != null) throw new ModuleError(409, "CV_NOT_SELECTABLE", "CV đã lưu trữ."); return cv; }
    public Task<CvContent?> OpenContentAsync(Guid cvId, CancellationToken ct)
    { ct.ThrowIfCancellationRequested(); return Task.FromResult<CvContent?>(cvId == CvId ? new(File.OpenRead(fixturePath), "cv-demo-frontend.pdf") : null); }
}
