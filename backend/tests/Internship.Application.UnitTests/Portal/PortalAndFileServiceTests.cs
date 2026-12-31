using System.Security.Cryptography;
using System.Text;
using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Infrastructure.Identity;
using Internship.Infrastructure.Persistence;
using Internship.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Internship.Application.UnitTests.Portal;

public sealed class PortalAndFileServiceTests
{
    [Theory]
    [InlineData("cv", "Ho_So_SV001.PDF", "application/pdf")]
    [InlineData("cv", "CV_Nguyen_Van_A.DOCX", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [InlineData("acceptance", "giay-tiep-nhan.pdf", "application/pdf")]
    [InlineData("acceptance", "scan-tiep-nhan.JPG", "image/jpeg")]
    [InlineData("log", "minh-chung-tuan-1.PNG", "image/png")]
    [InlineData("log", "nhat-ky-tuan-2.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [InlineData("report", "bao-cao-cuoi-ky.pdf", "application/pdf")]
    [InlineData("proposal", "de-cuong-tttn.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [InlineData("evaluation", "phieu-danh-gia-mentor.jpeg", "image/jpeg")]
    [InlineData("company", "giay-phep-dkkd.png", "image/png")]
    [InlineData("form", "bieu-mau-khoa-2026.pdf", "application/pdf")]
    public async Task FileService_accepts_all_8_valid_categories_computes_sha256_and_resolves_content_type(
        string category,
        string fileName,
        string expectedContentType)
    {
        using var db = TestDb.Create();
        var (student, _) = TestDb.AddStudent(db, "SV101");
        await db.SaveChangesAsync();

        var me = new FakeCurrentUser(student.Id, Role.Student);
        var storage = new MemoryStorage();
        var svc = new FileService(db, me, storage, TestDb.CreateInternshipService(db, me));

        var rawPayload = Encoding.UTF8.GetBytes($"DThU test payload for {category}:{fileName}");
        var payload = category == "company" && fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            ? new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.Concat(rawPayload).ToArray()
            : rawPayload;
        var expectedSha = Convert.ToHexString(SHA256.HashData(payload)).ToLowerInvariant();

        await using var ms = new MemoryStream(payload);
        var dto = await svc.UploadAsync(ms, $@"..\uploads\{fileName}", payload.Length, $" {category.ToUpperInvariant()} ", CancellationToken.None);

        Assert.Equal(fileName, dto.FileName);
        Assert.Equal(category, dto.Category);
        Assert.Equal(payload.Length, dto.SizeBytes);
        Assert.Equal(64, dto.Sha256.Length);
        Assert.Equal(expectedSha, dto.Sha256);
        Assert.Equal($"/api/files/{dto.Id}", dto.Url);

        var (opened, openedName, contentType) = await svc.OpenWithContentTypeAsync(dto.Id, CancellationToken.None);
        await using (opened)
        {
            using var reader = new MemoryStream();
            await opened.CopyToAsync(reader);
            Assert.Equal(payload, reader.ToArray());
        }
        Assert.Equal(fileName, openedName);
        Assert.Equal(expectedContentType, contentType);
    }

    [Theory]
    [InlineData("cv", "malware.exe")]
    [InlineData("cv", "anh-chan-dung.png")]
    [InlineData("report", "script.bat")]
    [InlineData("proposal", "anh-chup.jpg")]
    [InlineData("form", "anh-bieu-mau.jpeg")]
    [InlineData("company", "tai-lieu.docx")]
    [InlineData("unknown_cat", "valid.pdf")]
    public async Task FileService_rejects_disallowed_extensions_and_unknown_categories(string category, string fileName)
    {
        using var db = TestDb.Create();
        var (student, _) = TestDb.AddStudent(db, "SV102");
        await db.SaveChangesAsync();

        var me = new FakeCurrentUser(student.Id, Role.Student);
        var svc = new FileService(db, me, new MemoryStorage(), TestDb.CreateInternshipService(db, me));
        var bytes = Encoding.UTF8.GetBytes("invalid file test");
        await using var ms = new MemoryStream(bytes);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            svc.UploadAsync(ms, fileName, bytes.Length, category, CancellationToken.None));
    }

    [Theory]
    [InlineData("cv", 5)]
    [InlineData("form", 10)]
    [InlineData("report", 20)]
    [InlineData("proposal", 20)]
    public async Task FileService_enforces_exact_size_boundaries_per_category(string category, int maxMegabytes)
    {
        using var db = TestDb.Create();
        var (student, _) = TestDb.AddStudent(db, "SV103");
        await db.SaveChangesAsync();

        var me = new FakeCurrentUser(student.Id, Role.Student);
        var svc = new FileService(db, me, new MemoryStorage(), TestDb.CreateInternshipService(db, me));
        var maxBytes = maxMegabytes << 20;

        // 1. Tệp rỗng (0 byte) -> từ chối
        await using (var emptyStream = new MemoryStream([]))
        {
            await Assert.ThrowsAsync<BadRequestException>(() =>
                svc.UploadAsync(emptyStream, "empty.pdf", 0, category, CancellationToken.None));
        }

        // 2. Vượt ngưỡng đúng 1 byte -> từ chối ngay trước khi lưu
        await using (var overStream = new MemoryStream([1, 2, 3]))
        {
            await Assert.ThrowsAsync<BadRequestException>(() =>
                svc.UploadAsync(overStream, "oversize.pdf", maxBytes + 1L, category, CancellationToken.None));
        }

        // 3. Đúng bằng ngưỡng biên tối đa -> chấp nhận
        var exactPayload = new byte[maxBytes];
        exactPayload[0] = 0x25; // '%'
        await using var exactStream = new MemoryStream(exactPayload);
        var ok = await svc.UploadAsync(exactStream, "boundary.pdf", exactPayload.Length, category, CancellationToken.None);
        Assert.Equal(maxBytes, ok.SizeBytes);
    }

    [Fact]
    public async Task FileService_supports_anonymous_company_proof_upload_but_requires_auth_for_other_categories()
    {
        using var db = TestDb.Create();
        var anonUser = new FakeCurrentUser(null, null);
        var svc = new FileService(db, anonUser, new MemoryStorage(), TestDb.CreateInternshipService(db, anonUser));
        var bytes = Encoding.UTF8.GetBytes("%PDF-1.4 DKKD");

        await using (var s1 = new MemoryStream(bytes))
        {
            await Assert.ThrowsAsync<UnauthorizedException>(() =>
                svc.UploadAsync(s1, "cv.pdf", bytes.Length, "cv", CancellationToken.None, anonymousOk: false));
        }

        await using var s2 = new MemoryStream(bytes);
        var companyDoc = await svc.UploadAsync(s2, "dkkd.pdf", bytes.Length, "company", CancellationToken.None, anonymousOk: true);
        Assert.Equal("company", companyDoc.Category);
    }

    [Fact]
    public async Task FileService_blocks_idor_between_students_and_companies_while_allowing_authorized_actors()
    {
        using var db = TestDb.Create();
        var period = TestDb.AddPeriod(db, InternshipType.Tttn, PeriodStatus.Open);
        var (sv1User, sv1) = TestDb.AddStudent(db, "SV201");
        var (sv2User, _) = TestDb.AddStudent(db, "SV202");
        var (gvAssigned, _) = TestDb.AddLecturer(db, "GV201");
        var (gvOther, _) = TestDb.AddLecturer(db, "GV202");
        var (co1, co1Member, _) = TestDb.AddCompany(db, "FPT DThU", "0101111111");
        var (_, co2Member, _) = TestDb.AddCompany(db, "VNPT DThU", "0102222222");
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        db.Users.Add(admin);

        var internship = TestDb.AddInternship(db, period, sv1, InternshipStatus.Draft);
        internship.CompanyId = co1.Id;
        internship.LecturerId = gvAssigned.Id;
        await db.SaveChangesAsync();

        var storage = new MemoryStorage();
        var me = new FakeCurrentUser(sv1User.Id, Role.Student);
        var files = new FileService(db, me, storage, TestDb.CreateInternshipService(db, me));

        // SV1 tải lên giấy tiếp nhận và báo cáo riêng tư
        var bytes = Encoding.UTF8.GetBytes("%PDF-1.4 Private Internship Document");
        await using var accStream = new MemoryStream(bytes);
        var accDto = await files.UploadAsync(accStream, "tiep-nhan-sv1.pdf", bytes.Length, "acceptance", CancellationToken.None);
        internship.AcceptanceLetterUrl = accDto.Url;

        // Admin tải lên biểu mẫu dùng chung (category = form)
        me.UserId = admin.Id;
        me.Role = Role.Admin;
        await using var formStream = new MemoryStream(bytes);
        var formDto = await files.UploadAsync(formStream, "mau-de-cuong.docx", bytes.Length, "form", CancellationToken.None);
        db.FormTemplates.Add(new FormTemplate
        {
            Title = "Mẫu đề cương TTTN",
            Category = "TTTN",
            FileUrl = formDto.Url,
            UploadedByUserId = admin.Id,
        });
        await db.SaveChangesAsync();

        // 1. SV2 (không liên quan) cố tình truy cập tệp riêng tư của SV1 -> 403 Forbidden (chống IDOR)
        me.UserId = sv2User.Id;
        me.Role = Role.Student;
        await Assert.ThrowsAsync<ForbiddenException>(() => files.OpenAsync(accDto.Id, CancellationToken.None));

        // 2. Nhưng SV2 tải biểu mẫu khoa (category = form) -> được phép
        var (formOpened, _) = await files.OpenAsync(formDto.Id, CancellationToken.None);
        await formOpened.DisposeAsync();

        // 3. GVHD được phân công cho SV1 được phép đọc; GV không phân công bị chặn 403
        me.UserId = gvAssigned.Id;
        me.Role = Role.Lecturer;
        var (gvOpened, _) = await files.OpenAsync(accDto.Id, CancellationToken.None);
        await gvOpened.DisposeAsync();

        me.UserId = gvOther.Id;
        me.Role = Role.Lecturer;
        await Assert.ThrowsAsync<ForbiddenException>(() => files.OpenAsync(accDto.Id, CancellationToken.None));

        // 4. Hồ sơ đang ở trạng thái Draft -> Doanh nghiệp co1 chưa được đọc tệp nháp của SV1
        me.UserId = co1Member.Id;
        me.Role = Role.CompanyMember;
        await Assert.ThrowsAsync<ForbiddenException>(() => files.OpenAsync(accDto.Id, CancellationToken.None));

        // Khi hồ sơ chuyển sang Active -> co1 đọc được, nhưng co2 (doanh nghiệp khác) vẫn bị chặn 403
        internship.Status = InternshipStatus.Active;
        await db.SaveChangesAsync();

        var (co1Opened, _) = await files.OpenAsync(accDto.Id, CancellationToken.None);
        await co1Opened.DisposeAsync();

        me.UserId = co2Member.Id;
        me.Role = Role.CompanyMember;
        await Assert.ThrowsAsync<ForbiddenException>(() => files.OpenAsync(accDto.Id, CancellationToken.None));

        // 5. Giáo vụ (Admin) luôn được phép hậu kiểm mọi tệp
        me.UserId = admin.Id;
        me.Role = Role.Admin;
        var (adminOpened, _) = await files.OpenAsync(accDto.Id, CancellationToken.None);
        await adminOpened.DisposeAsync();
    }

    [Fact]
    public async Task PortalService_isolates_unpublished_drafts_and_records_crud_audit_logs()
    {
        using var db = TestDb.Create();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        db.Users.Add(admin);
        TestDb.AddCompany(db, "Verified Partner", "0301234567", CompanyVerifyStatus.Verified);
        TestDb.AddCompany(db, "Pending Partner", "0309999999", CompanyVerifyStatus.Pending);
        await db.SaveChangesAsync();

        var me = new FakeCurrentUser(admin.Id, Role.Admin);
        var notifier = new Notifier(db, me);
        var portal = new PortalService(db, me, notifier);

        var pubNews = await portal.CreateNewsAsync(
            new PortalNewsRequest(
                "Thông báo mở đợt TTTN HK2",
                "Thông báo",
                "Tóm tắt đợt TTTN",
                "Nội dung chi tiết kèm ![Ảnh](/images/dthu/crawl/sample.jpg)",
                "/images/dthu/dthu-09.png",
                DateTime.UtcNow,
                IsPublished: true,
                IsFeatured: true,
                AuthorName: "Phòng Đào tạo"),
            CancellationToken.None);

        var draftNews = await portal.CreateNewsAsync(
            new PortalNewsRequest(
                "Bản nháp nội bộ chưa công bố",
                "Tin tức",
                "Tóm tắt nháp",
                "Nội dung nháp",
                "/images/dthu/dthu-10.png",
                DateTime.UtcNow,
                IsPublished: false,
                IsFeatured: false,
                AuthorName: null),
            CancellationToken.None);

        var pubPhoto = await portal.CreatePhotoAsync(
            new GalleryPhotoRequest(
                "Lễ ký kết hợp tác DN",
                "Hội thảo & Doanh nghiệp",
                "Sinh viên DThU giao lưu doanh nghiệp",
                "/images/dthu/dthu-16.jpg",
                "12/2026",
                IsPublished: true,
                SortOrder: 1),
            CancellationToken.None);

        var draftPhoto = await portal.CreatePhotoAsync(
            new GalleryPhotoRequest(
                "Ảnh nháp chưa duyệt",
                "Hoạt động khoa",
                "Chờ biên tập",
                "/images/dthu/dthu-17.jpg",
                "12/2026",
                IsPublished: false,
                SortOrder: 2),
            CancellationToken.None);

        // Khách công khai gọi GET /api/public/portal -> chỉ thấy mục IsPublished = true & DN Verified
        var publicView = await portal.GetPublicAsync(CancellationToken.None);
        Assert.Single(publicView.News);
        Assert.Equal(pubNews.Id, publicView.News[0].Id);
        Assert.Single(publicView.Gallery);
        Assert.Equal(pubPhoto.Id, publicView.Gallery[0].Id);
        Assert.Single(publicView.Companies);
        Assert.Equal(1, publicView.Stats.VerifiedCompanies);

        // Giáo vụ gọi Admin List -> thấy đủ cả bài nháp và bài đã xuất bản
        Assert.Equal(2, (await portal.ListNewsAsync(CancellationToken.None)).Count);
        Assert.Equal(2, (await portal.ListGalleryAsync(CancellationToken.None)).Count);

        // Cập nhật bài nháp sang xuất bản -> xuất hiện ngay trên cổng công khai
        await portal.UpdateNewsAsync(
            draftNews.Id,
            new PortalNewsRequest(
                "Bài viết chính thức sau biên tập",
                "Sự kiện",
                "Đã duyệt xuất bản",
                "Nội dung sự kiện chính thức",
                "/images/dthu/dthu-10.png",
                null,
                IsPublished: true,
                IsFeatured: false,
                AuthorName: "Khoa CN&KT"),
            CancellationToken.None);

        await portal.UpdatePhotoAsync(
            draftPhoto.Id,
            new GalleryPhotoRequest(
                "Ảnh hoạt động đã duyệt",
                "Hoạt động khoa",
                "Đã xuất bản",
                "/images/dthu/dthu-17.jpg",
                "12/2026",
                IsPublished: true,
                SortOrder: 2),
            CancellationToken.None);

        var afterPublish = await portal.GetPublicAsync(CancellationToken.None);
        Assert.Equal(2, afterPublish.News.Count);
        Assert.Equal(2, afterPublish.Gallery.Count);

        // Xóa bài viết & ảnh
        await portal.DeleteNewsAsync(draftNews.Id, CancellationToken.None);
        await portal.DeletePhotoAsync(draftPhoto.Id, CancellationToken.None);

        var afterDelete = await portal.GetPublicAsync(CancellationToken.None);
        Assert.Single(afterDelete.News);
        Assert.Single(afterDelete.Gallery);

        // Kiểm chứng AuditLogs ghi đầy đủ thao tác Portal
        Assert.True(db.AuditLogs.Count() >= 8);
    }

    [Fact]
    public async Task AdminService_manages_form_templates_and_filters_audit_logs_by_action_and_entity_type()
    {
        using var db = TestDb.Create();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        var me = new FakeCurrentUser(admin.Id, Role.Admin);
        var storage = new MemoryStorage();
        var files = new FileService(db, me, storage, TestDb.CreateInternshipService(db, me));
        var notifier = new Notifier(db, me);
        var adminSvc = new AdminService(db, me, files, notifier);

        // Upload 1 tệp biểu mẫu hợp lệ và 1 tệp CV
        var pdfBytes = Encoding.UTF8.GetBytes("%PDF-1.4 Official Form Template");
        await using var sForm = new MemoryStream(pdfBytes);
        var formAttachment = await files.UploadAsync(sForm, "mau-tttn.pdf", pdfBytes.Length, "form", CancellationToken.None);

        await using var sCv = new MemoryStream(pdfBytes);
        var cvAttachment = await files.UploadAsync(sCv, "cv-sv.pdf", pdfBytes.Length, "cv", CancellationToken.None);

        // Không cho phép gắn tệp khác category "form" làm biểu mẫu khoa
        await Assert.ThrowsAsync<BadRequestException>(() =>
            adminSvc.AddFormAsync(new FormTemplateRequest("Biểu mẫu sai loại", "TTTN", null, cvAttachment.Id), CancellationToken.None));

        var createdForm = await adminSvc.AddFormAsync(
            new FormTemplateRequest("Mẫu đề cương TTTN 2026", "TTTN", "Áp dụng cho khóa 2023", formAttachment.Id),
            CancellationToken.None);

        Assert.Equal($"/api/files/{formAttachment.Id}", createdForm.FileUrl);
        Assert.Equal(admin.Id, createdForm.UploadedByUserId);

        var forms = await adminSvc.FormsAsync(CancellationToken.None);
        Assert.Single(forms);
        Assert.Equal("Mẫu đề cương TTTN 2026", forms[0].Title);

        // Ghi thêm các AuditLog từ các phân hệ TV1, TV2, TV3, TV5 để kiểm chứng bộ lọc BR-16
        var targetEvalId = Guid.NewGuid();
        notifier.Audit("OpenPeriod", "InternshipPeriod", Guid.NewGuid());
        notifier.Audit("VerifyCompany", "Company", Guid.NewGuid(), reason: "Đủ giấy phép ĐKKD");
        notifier.Audit("UnlockEvaluation", "Evaluation", targetEvalId, reason: "Điều chỉnh điểm thành phần");
        notifier.Audit("IssueCertificate", "BlockchainRecord", Guid.NewGuid());
        await db.SaveChangesAsync();

        // Lọc theo action (không phân biệt hoa/thường)
        var unlockLogs = await adminSvc.AuditAsync("unlockevaluation", null, null, 1, 20, CancellationToken.None);
        Assert.Equal(1, unlockLogs.Total);
        Assert.Equal("UnlockEvaluation", unlockLogs.Items[0].Action);
        Assert.Equal("Điều chỉnh điểm thành phần", unlockLogs.Items[0].Reason);

        // Lọc theo entityType + entityId
        var evalById = await adminSvc.AuditAsync(null, "Evaluation", targetEvalId.ToString(), 1, 20, CancellationToken.None);
        Assert.Equal(1, evalById.Total);
        Assert.Equal(targetEvalId.ToString(), evalById.Items[0].EntityId);

        // Lọc nhật ký thêm biểu mẫu
        var formLogs = await adminSvc.AuditAsync("AddFormTemplate", "FormTemplate", null, 1, 20, CancellationToken.None);
        Assert.Equal(1, formLogs.Total);
    }

    [Fact]
    public async Task OpenAsync_blocks_applicant_cv_when_withdrawn_unconsented_or_company_locked()
    {
        using var db = TestDb.Create();
        var (uSv, sv) = TestDb.AddStudent(db, "SV_CV_GUARD");
        sv.CvShareConsent = true;
        var (company, uCo, _) = TestDb.AddCompany(db, "CV Guard Corp", "0305556667", memberRole: CompanyMemberRole.Hr);
        var period = TestDb.AddPeriod(db, InternshipType.Tttn);
        var post = TestDb.AddJobPost(db, period, company);
        await db.SaveChangesAsync();

        var me = new FakeCurrentUser(uSv.Id, Role.Student);
        var files = new FileService(db, me, new MemoryStorage(), TestDb.CreateInternshipService(db, me));
        var pdfBytes = Encoding.UTF8.GetBytes("%PDF-1.4 Student CV");
        await using var sCv = new MemoryStream(pdfBytes);
        var cv = await files.UploadAsync(sCv, "cv.pdf", pdfBytes.Length, "cv", CancellationToken.None);

        var app = new Domain.Entities.Application
        {
            JobPostId = post.Id, JobPost = post, StudentId = uSv.Id, Student = sv,
            CvUrl = cv.Url, Status = ApplicationStatus.UnderReview
        };
        db.Applications.Add(app);
        await db.SaveChangesAsync();

        // Đơn đang xử lý + đồng ý chia sẻ + DN Verified -> đọc được
        me.UserId = uCo.Id;
        me.Role = Role.CompanyMember;
        var (stream, _) = await files.OpenAsync(cv.Id, CancellationToken.None);
        Assert.True(stream.Length > 0);

        // SV tắt CvShareConsent -> chặn 403
        sv.CvShareConsent = false;
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ForbiddenException>(() => files.OpenAsync(cv.Id, CancellationToken.None));

        // Bật lại consent nhưng đơn đã rút -> chặn 403
        sv.CvShareConsent = true;
        app.Status = ApplicationStatus.Withdrawn;
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ForbiddenException>(() => files.OpenAsync(cv.Id, CancellationToken.None));

        // Đơn đang xử lý nhưng DN bị Locked -> chặn 403
        app.Status = ApplicationStatus.UnderReview;
        company.VerifyStatus = CompanyVerifyStatus.Locked;
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ForbiddenException>(() => files.OpenAsync(cv.Id, CancellationToken.None));

        // Admin không được vượt rào tải CV sinh viên ngay cả khi đơn đang xử lý và DN Verified -> chặn 403
        company.VerifyStatus = CompanyVerifyStatus.Verified;
        var admin = new User { Email = "admin_cv_guard@dthu.edu.vn", Username = "admin_cv_guard", FullName = "Admin CV", Role = Role.Admin };
        db.Users.Add(admin);
        await db.SaveChangesAsync();
        me.UserId = admin.Id;
        me.Role = Role.Admin;
        await Assert.ThrowsAsync<ForbiddenException>(() => files.OpenAsync(cv.Id, CancellationToken.None));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("/images/../appsettings.json")]
    [InlineData("ftp://example.com/a.jpg")]
    public async Task PortalService_rejects_unsafe_image_urls(string unsafeUrl)
    {
        using var db = TestDb.Create();
        var admin = new User { Email = "admin_url@dthu.edu.vn", Username = "admin_url", FullName = "Admin URL", Role = Role.Admin };
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        var me = new FakeCurrentUser(admin.Id, Role.Admin);
        var portal = new PortalService(db, me, new Notifier(db, me));

        await Assert.ThrowsAsync<BadRequestException>(() => portal.CreateNewsAsync(
            new PortalNewsRequest("Tin XSS", "Tin tức", "Tóm tắt", "Nội dung", unsafeUrl, null, true, false, null),
            CancellationToken.None));

        await Assert.ThrowsAsync<BadRequestException>(() => portal.CreatePhotoAsync(
            new GalleryPhotoRequest("Ảnh XSS", "Hoạt động khoa", "Mô tả", unsafeUrl, "12/2026", true, 1),
            CancellationToken.None));
    }

    [Fact]
    public async Task FileService_with_real_LocalFileStorage_cleans_up_spoofed_oversized_stream_and_maps_missing_file_to_404()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"dthu_tv4_storage_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:Root"] = tempRoot })
                .Build();
            var storage = new LocalFileStorage(config);

            using var db = TestDb.Create();
            var admin = new User { Email = "admin_storage@dthu.edu.vn", Username = "admin_storage", FullName = "Admin Storage", Role = Role.Admin };
            db.Users.Add(admin);
            await db.SaveChangesAsync();

            var me = new FakeCurrentUser(admin.Id, Role.Admin);
            var files = new FileService(db, me, storage, TestDb.CreateInternshipService(db, me));

            // 1. Giả mạo length=10 nhưng stream thực tế 6 MB (> 5 MB giới hạn CV) -> từ chối & không để rác trên ổ đĩa
            var oversized = new byte[6 * 1024 * 1024];
            await using (var spoofStream = new MemoryStream(oversized))
            {
                await Assert.ThrowsAsync<BadRequestException>(() =>
                    files.UploadAsync(spoofStream, "fake-cv.pdf", 10, "cv", CancellationToken.None));
            }
            Assert.Empty(Directory.EnumerateFiles(tempRoot, "*", SearchOption.AllDirectories));
            Assert.Equal(0, await db.Attachments.CountAsync());

            // 2. Upload tệp .docx hợp lệ xuống disk thật, kiểm tra SHA-256 và MIME
            var docxBytes = Encoding.UTF8.GetBytes("PK\x03\x04RealFormTemplateContent");
            var expectedSha = Convert.ToHexString(SHA256.HashData(docxBytes)).ToLowerInvariant();
            AttachmentDto uploaded;
            await using (var formStream = new MemoryStream(docxBytes))
            {
                uploaded = await files.UploadAsync(formStream, "mau-bao-cao-tttn.docx", docxBytes.Length, "form", CancellationToken.None);
            }
            Assert.Equal(expectedSha, uploaded.Sha256);

            var att = await db.Attachments.SingleAsync(a => a.Id == uploaded.Id);
            var physicalPath = Path.Combine(tempRoot, att.StoredPath);
            Assert.True(File.Exists(physicalPath));

            // 3. Xóa tệp vật lý -> trả NotFoundException (404) thay vì FileNotFoundException (500)
            File.Delete(physicalPath);
            await Assert.ThrowsAsync<NotFoundException>(() => files.OpenWithContentTypeAsync(uploaded.Id, CancellationToken.None));
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task EndToEnd_real_dthu_seed_portal_forms_files_and_audit_flow()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"dthu_tv4_e2e_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:Root"] = tempRoot })
                .Build();
            var storage = new LocalFileStorage(config);

            using var db = TestDb.Create();
            await new DbSeeder(db, new PasswordHasher()).SeedAsync();

            var admin = await db.Users.SingleAsync(u => u.Username == "admin");
            var sv1 = await db.Users.SingleAsync(u => u.Username == "sv001");

            var adminMe = new FakeCurrentUser(admin.Id, Role.Admin);
            var adminNotifier = new Notifier(db, adminMe);
            var portal = new PortalService(db, adminMe, adminNotifier);
            var adminFiles = new FileService(db, adminMe, storage, TestDb.CreateInternshipService(db, adminMe));
            var adminSvc = new AdminService(db, adminMe, adminFiles, adminNotifier);

            // 1. Dữ liệu thật DThU trên Portal công khai
            var publicPortal = await portal.GetPublicAsync(CancellationToken.None);
            Assert.True(publicPortal.News.Count >= 60);
            Assert.True(publicPortal.Gallery.Count >= 52);
            Assert.True(publicPortal.Companies.Count >= 180);
            Assert.True(publicPortal.Stats.OpenJobs >= 200);
            Assert.All(publicPortal.News, n => Assert.True(n.IsPublished));
            Assert.All(publicPortal.Gallery, g => Assert.True(g.IsPublished));

            // 2. Tạo tin nháp -> cách ly khỏi trang công khai -> xuất bản -> xóa
            var draftNews = await portal.CreateNewsAsync(
                new PortalNewsRequest(
                    "Tin E2E TV4 Dữ liệu thật",
                    "Thông báo",
                    "Kiểm tra vòng đời nháp/xuất bản",
                    "Nội dung kiểm thử E2E TV4.",
                    "/images/dthu/dthu-09.png",
                    null,
                    IsPublished: false,
                    IsFeatured: true,
                    AuthorName: "Phòng Đào tạo"),
                CancellationToken.None);

            var afterDraft = await portal.GetPublicAsync(CancellationToken.None);
            Assert.DoesNotContain(afterDraft.News, n => n.Id == draftNews.Id);

            var published = await portal.UpdateNewsAsync(
                draftNews.Id,
                new PortalNewsRequest(
                    "Tin E2E TV4 Đã xuất bản",
                    "Thông báo",
                    "Kiểm tra vòng đời nháp/xuất bản",
                    "Nội dung cập nhật E2E TV4.",
                    "https://dthu.edu.vn/images/sample.jpg",
                    null,
                    IsPublished: true,
                    IsFeatured: true,
                    AuthorName: "Phòng Đào tạo"),
                CancellationToken.None);
            Assert.True(published.IsPublished);

            var afterPublish = await portal.GetPublicAsync(CancellationToken.None);
            Assert.Contains(afterPublish.News, n => n.Id == draftNews.Id && n.Title == "Tin E2E TV4 Đã xuất bản");

            await portal.DeleteNewsAsync(draftNews.Id, CancellationToken.None);
            var afterDelete = await portal.GetPublicAsync(CancellationToken.None);
            Assert.DoesNotContain(afterDelete.News, n => n.Id == draftNews.Id);

            // 3. Upload biểu mẫu .docx thật -> công bố -> SV thật (sv001) tải về đúng byte & đúng MIME
            var formBytes = Encoding.UTF8.GetBytes("PK\x03\x04DThU_TTTN_Real_Docx_Payload_2026");
            AttachmentDto formFile;
            await using (var fs = new MemoryStream(formBytes))
            {
                formFile = await adminFiles.UploadAsync(fs, "Mau_De_Cuong_TTTN_2026.docx", formBytes.Length, "form", CancellationToken.None);
            }
            var form = await adminSvc.AddFormAsync(
                new FormTemplateRequest("Mẫu đề cương TTTN E2E 2026", "TTTN", "Tệp docx thật", formFile.Id),
                CancellationToken.None);

            var svMe = new FakeCurrentUser(sv1.Id, Role.Student);
            var svFiles = new FileService(db, svMe, storage, TestDb.CreateInternshipService(db, svMe));
            var (dlStream, dlName, dlContentType) = await svFiles.OpenWithContentTypeAsync(formFile.Id, CancellationToken.None);
            await using (dlStream)
            {
                using var ms = new MemoryStream();
                await dlStream.CopyToAsync(ms);
                Assert.Equal(formBytes, ms.ToArray());
            }
            Assert.Equal("Mau_De_Cuong_TTTN_2026.docx", dlName);
            Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document", dlContentType);

            // 4. AuditLogs BR-16 ghi đủ thao tác và lọc chính xác theo action + entityType
            var newsAudit = await adminSvc.AuditAsync(null, "PortalNews", draftNews.Id.ToString(), 1, 20, CancellationToken.None);
            Assert.Equal(3, newsAudit.Total);
            Assert.Contains(newsAudit.Items, a => a.Action == "CreatePortalNews");
            Assert.Contains(newsAudit.Items, a => a.Action == "UpdatePortalNews");
            Assert.Contains(newsAudit.Items, a => a.Action == "DeletePortalNews");

            var formAudit = await adminSvc.AuditAsync("AddFormTemplate", "FormTemplate", form.Id.ToString(), 1, 20, CancellationToken.None);
            Assert.Equal(1, formAudit.Total);
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task PublicPortalCache_hits_in_memory_and_invalidates_on_admin_mutations()
    {
        using var db = TestDb.Create();
        var admin = new User { Email = "admin_cache@dthu.edu.vn", Username = "admin_cache", FullName = "Admin Cache", Role = Role.Admin };
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        var me = new FakeCurrentUser(admin.Id, Role.Admin);
        var cache = new PublicPortalCache();
        var portal = new PortalService(db, me, new Notifier(db, me), cache);

        var first = await portal.GetPublicAsync(CancellationToken.None);
        var second = await portal.GetPublicAsync(CancellationToken.None);
        Assert.Same(first, second);

        var created = await portal.CreateNewsAsync(
            new PortalNewsRequest("Tin Cache Test", "Tin tức", "Tóm tắt", "Nội dung", "/images/dthu/dthu-09.png", null, true, false, null),
            CancellationToken.None);
        var afterCreate = await portal.GetPublicAsync(CancellationToken.None);
        Assert.NotSame(first, afterCreate);
        Assert.Contains(afterCreate.News, n => n.Id == created.Id);

        await portal.DeleteNewsAsync(created.Id, CancellationToken.None);
        var afterDelete = await portal.GetPublicAsync(CancellationToken.None);
        Assert.DoesNotContain(afterDelete.News, n => n.Id == created.Id);
    }
}

