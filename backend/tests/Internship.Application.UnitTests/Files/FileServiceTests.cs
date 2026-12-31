using System.Text;
using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;

namespace Internship.Application.UnitTests.Files;

public class FileServiceTests
{
    [Fact]
    public async Task OpenAsync_allows_linked_report_owner_and_denies_an_unrelated_student()
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var storage = new MemoryStorage();
        var internships = TestDb.CreateInternshipService(db, me);
        var files = new FileService(db, me, storage, internships);
        var (owner, student) = TestDb.AddStudent(db, "FILE_OWNER");
        var (other, _) = TestDb.AddStudent(db, "FILE_OTHER");
        var period = TestDb.AddPeriod(db);
        var internship = TestDb.AddInternship(db, period, student, InternshipStatus.Active);
        me.UserId = owner.Id;
        me.Role = Role.Student;

        using var content = new MemoryStream(Encoding.UTF8.GetBytes("report"));
        var attachment = await files.UploadAsync(content, "report.pdf", content.Length, "report", default);
        db.Reports.Add(new ReportSubmission
        {
            InternshipId = internship.Id,
            Type = ReportType.FinalReport,
            FileUrl = attachment.Url,
            FileName = attachment.FileName,
            FileSizeBytes = attachment.SizeBytes,
            FileSha256 = attachment.Sha256,
            Status = ReportStatus.Submitted
        });
        await db.SaveChangesAsync();

        var (stream, fileName) = await files.OpenAsync(attachment.Id, default);
        using (stream)
        {
            Assert.Equal("report.pdf", fileName);
            Assert.Equal("report", await new StreamReader(stream).ReadToEndAsync());
        }

        me.UserId = other.Id;
        await Assert.ThrowsAsync<ForbiddenException>(() => files.OpenAsync(attachment.Id, default));
    }
}
