using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using InternshipEntity = Internship.Domain.Entities.Internship;
using JobApplication = Internship.Domain.Entities.Application;

namespace Internship.Infrastructure.Persistence;

/// <summary>Dữ liệu thật phục vụ demo: ĐH Đồng Tháp đa ngành + đối tác VN & quốc tế. Tài khoản: admin / gv001 / sv001..sv005 / hr@fpt-demo.vn.</summary>
public sealed class DbSeeder(AppDbContext db, IPasswordHasher hasher)
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (!await db.BlockchainIssuers.AnyAsync(ct))
        {
            db.BlockchainIssuers.Add(new BlockchainIssuer
            {
                WalletAddress = "0x1111111111111111111111111111111111111111",
                Label = "Ví Trường Đại học Đồng Tháp (Polygon Amoy)",
                GrantedByUserId = Guid.Empty
            });
            await db.SaveChangesAsync(ct);
        }

        var crawledPortal = LoadCrawledPortalSeed();

        var coreNews = new List<PortalNews>
        {
            new()
            {
                Title = "Sinh viên CNTT Đại học Đồng Tháp tham gia dự án chuyển đổi số tại doanh nghiệp",
                Category = "Tin tức",
                Summary = "Nhiều nhóm sinh viên năm cuối Khoa Công nghệ và Kỹ thuật hoàn thành xuất sắc kỳ thực tập tốt nghiệp, trực tiếp tham gia xây dựng hệ thống điều hành và giải pháp hành chính công.",
                Content = "Trong học kỳ vừa qua, sinh viên ngành Công nghệ thông tin và Khoa học máy tính Trường Đại học Đồng Tháp đã tham gia thực tập tại các doanh nghiệp công nghệ trên địa bàn tỉnh Đồng Tháp và khu vực ĐBSCL. Các bạn trực tiếp tham gia phát triển phần mềm, kiểm thử, triển khai hạ tầng và nghiên cứu giải pháp AI.",
                ImageUrl = "/images/dthu/dthu-09.png",
                PublishedAt = DateTime.UtcNow.AddDays(-2),
                IsPublished = true,
                IsFeatured = true,
                AuthorName = "Khoa Công nghệ và Kỹ thuật"
            },
            new()
            {
                Title = "Hội thảo định hướng thực tập và kỹ năng nghề nghiệp 2026–2027",
                Category = "Hội thảo",
                Summary = "Nhà trường phối hợp cùng 19 doanh nghiệp, ngân hàng, trường học và chuyên gia nhân sự chia sẻ lộ trình chuẩn bị CV, phỏng vấn và thích ứng môi trường làm việc thực tế.",
                Content = "Chương trình giúp sinh viên năm 3, năm 4 các khối ngành Sư phạm, Công nghệ - Kỹ thuật, Kinh tế - Luật, Ngoại ngữ, Nông nghiệp - Thủy sản nắm rõ quy trình đăng ký Thực tập công sở (TTCS) và Thực tập tốt nghiệp (TTTN).",
                ImageUrl = "/images/dthu/dthu-10.png",
                PublishedAt = DateTime.UtcNow.AddDays(-5),
                IsPublished = true,
                IsFeatured = true,
                AuthorName = "Ban Chủ nhiệm Khoa"
            },
            new()
            {
                Title = "Thông báo mở cổng đăng ký Thực tập công sở và Thực tập tốt nghiệp HK1",
                Category = "Thông báo",
                Summary = "Sinh viên đủ điều kiện tín chỉ thực hiện đăng ký nguyện vọng, chọn cơ sở thực tập hoặc đề xuất đơn vị tự liên hệ trước hạn quy định.",
                Content = "Thực tập công sở (TTCS) yêu cầu tối thiểu 70 tín chỉ; Thực tập tốt nghiệp (TTTN) yêu cầu tối thiểu 110 tín chỉ và đã hoàn thành TTCS. Sinh viên đăng nhập hệ thống Thực tập số để theo dõi trạng thái duyệt hồ sơ và phân công giảng viên hướng dẫn.",
                ImageUrl = "/images/dthu/dthu-11.png",
                PublishedAt = DateTime.UtcNow.AddDays(-8),
                IsPublished = true,
                IsFeatured = true,
                AuthorName = "Phòng Đào tạo"
            },
            new()
            {
                Title = "Triển khai cấp chứng nhận thực tập xác thực trên Blockchain Polygon",
                Category = "Sự kiện",
                Summary = "Mỗi chứng nhận hoàn thành thực tập được gắn mã QR và ghi nhận mã băm công khai, giúp nhà tuyển dụng xác minh nhanh trong 3 giây.",
                Content = "Hệ thống Thực tập số Trường Đại học Đồng Tháp tích hợp xác thực chứng nhận số bằng smart contract. Nhà tuyển dụng có thể quét QR hoặc tải file PDF tại trang Xác minh chứng nhận để kiểm tra tính hợp lệ và toàn vẹn dữ liệu.",
                ImageUrl = "/images/dthu/dthu-12.png",
                PublishedAt = DateTime.UtcNow.AddDays(-12),
                IsPublished = true,
                IsFeatured = true,
                AuthorName = "Tổ Chuyển đổi số"
            }
        };
        foreach (var n in crawledPortal.News)
        {
            coreNews.Add(new PortalNews
            {
                Title = n.Title,
                Category = n.Category,
                Summary = n.Summary,
                Content = n.Content,
                ImageUrl = n.ImageUrl,
                PublishedAt = DateTime.SpecifyKind(n.PublishedAt, DateTimeKind.Utc),
                IsPublished = true,
                IsFeatured = n.IsFeatured,
                AuthorName = n.AuthorName
            });
        }

        var existingNewsByTitle = (await db.PortalNews.ToListAsync(ct))
            .GroupBy(n => n.Title, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var changedNews = false;
        foreach (var item in coreNews)
        {
            if (string.IsNullOrWhiteSpace(item.Title))
                continue;

            if (!existingNewsByTitle.TryGetValue(item.Title, out var existing))
            {
                db.PortalNews.Add(item);
                existingNewsByTitle[item.Title] = item;
                changedNews = true;
            }
            else if (existing.UpdatedByUserId is null
                     && (existing.Content != item.Content
                         || existing.Summary != item.Summary
                         || existing.ImageUrl != item.ImageUrl
                         || existing.Category != item.Category))
            {
                existing.Category = item.Category;
                existing.Summary = item.Summary;
                existing.Content = item.Content;
                existing.ImageUrl = item.ImageUrl;
                changedNews = true;
            }
        }
        if (changedNews)
            await db.SaveChangesAsync(ct);

        var coreGallery = new List<GalleryPhoto>
        {
            new() { Title = "Sinh viên DThU bảo vệ báo cáo thực tập tốt nghiệp", Category = "Sinh viên thực tập", Caption = "Buổi báo cáo kết quả thực tập trước hội đồng giảng viên và đại diện doanh nghiệp.", ImageUrl = "/images/dthu/dthu-09.png", TakenAt = "11/2026", SortOrder = 1 },
            new() { Title = "Không khí hội thảo kết nối doanh nghiệp công nghệ", Category = "Hội thảo & Doanh nghiệp", Caption = "Đại diện doanh nghiệp đối tác chia sẻ cơ hội tuyển dụng thực tập sinh tại DThU.", ImageUrl = "/images/dthu/dthu-10.png", TakenAt = "11/2026", SortOrder = 2 },
            new() { Title = "Hoạt động đào tạo và định hướng nghề nghiệp", Category = "Hoạt động khoa", Caption = "Sinh viên Khoa Công nghệ và Kỹ thuật tham gia chuyên đề kỹ năng thực chiến.", ImageUrl = "/images/dthu/dthu-11.png", TakenAt = "10/2026", SortOrder = 3 },
            new() { Title = "Khuôn viên xanh Trường Đại học Đồng Tháp", Category = "Khuôn viên DThU", Caption = "Không gian học tập và nghiên cứu tại cơ sở chính TP. Cao Lãnh.", ImageUrl = "/images/dthu/dthu-12.png", TakenAt = "10/2026", SortOrder = 4 },
            new() { Title = "Lễ ký kết hợp tác đào tạo & tiếp nhận thực tập", Category = "Hội thảo & Doanh nghiệp", Caption = "Mở rộng mạng lưới doanh nghiệp tiếp nhận sinh viên thực tập có lương.", ImageUrl = "/images/dthu/dthu-13.png", TakenAt = "10/2026", SortOrder = 5 },
            new() { Title = "Sinh viên thực tập tại phòng lab công nghệ", Category = "Sinh viên thực tập", Caption = "Thực hành phát triển sản phẩm phần mềm theo quy trình Agile/Scrum.", ImageUrl = "/images/dthu/dthu-16.jpg", TakenAt = "09/2026", SortOrder = 6 },
            new() { Title = "Trao chứng nhận hoàn thành kỳ thực tập", Category = "Sinh viên thực tập", Caption = "Ghi nhận nỗ lực của sinh viên trong suốt 8–12 tuần thực tập tại đơn vị.", ImageUrl = "/images/dthu/dthu-17.jpg", TakenAt = "09/2026", SortOrder = 7 },
            new() { Title = "Giao lưu sinh viên và mentor doanh nghiệp", Category = "Hoạt động khoa", Caption = "Kết nối trực tiếp giữa giảng viên hướng dẫn, mentor và sinh viên thực tập.", ImageUrl = "/images/dthu/dthu-18.jpg", TakenAt = "09/2026", SortOrder = 8 }
        };
        foreach (var g in crawledPortal.Gallery)
        {
            coreGallery.Add(new GalleryPhoto
            {
                Title = g.Title,
                Category = g.Category,
                Caption = g.Caption,
                ImageUrl = g.ImageUrl,
                TakenAt = g.TakenAt
            });
        }

        var existingGalleryRows = await db.GalleryPhotos
            .Select(g => new { g.Title, g.ImageUrl, g.SortOrder })
            .ToListAsync(ct);
        var existingGalleryTitles = existingGalleryRows.Select(g => g.Title).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingGalleryUrls = existingGalleryRows.Select(g => g.ImageUrl).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var nextSortOrder = existingGalleryRows.Count == 0 ? 1 : existingGalleryRows.Max(g => g.SortOrder) + 1;
        var addedGallery = false;
        foreach (var photo in coreGallery)
        {
            if (string.IsNullOrWhiteSpace(photo.Title) || string.IsNullOrWhiteSpace(photo.ImageUrl))
                continue;
            if (existingGalleryTitles.Contains(photo.Title) || existingGalleryUrls.Contains(photo.ImageUrl))
                continue;
            photo.SortOrder = nextSortOrder++;
            db.GalleryPhotos.Add(photo);
            existingGalleryTitles.Add(photo.Title);
            existingGalleryUrls.Add(photo.ImageUrl);
            addedGallery = true;
        }
        if (addedGallery)
            await db.SaveChangesAsync(ct);

        if (!await db.Users.AnyAsync(ct))
        {
            var admin = User("admin@dthu.edu.vn", "admin", "Giáo vụ Phòng Đào tạo", Role.Admin, "Admin@123");
            db.Users.Add(admin);

            var studentData = new[]
            {
                ("sv001", "Nguyễn Văn An", 118, true),
                ("sv002", "Trần Thị Bình", 112, true),
                ("sv003", "Lê Minh Cường", 95, false),
                ("sv004", "Phạm Thu Dung", 75, false),
                ("sv005", "Hoàng Gia Huy", 60, false)
            };
            foreach (var (code, name, credits, ttcs) in studentData)
            {
                var u = User($"{code}@student.dthu.edu.vn", code, name, Role.Student, "Sv@12345");
                db.Users.Add(u);
                db.Students.Add(new StudentProfile
                {
                    User = u,
                    StudentCode = code.ToUpper(),
                    ClassName = "DH21CNTT01",
                    Major = "Công nghệ thông tin",
                    Credits = credits,
                    HasPassedTtcs = ttcs,
                    Skills = "C#, .NET, React, TypeScript, SQL Server",
                    CvShareConsent = true
                });
            }
            await db.SaveChangesAsync(ct);
        }

        var lecturerSeed = new[]
        {
            ("gv001", "TS. Lương Thái Ngọc", "luong.thai.ngoc@dthu.edu.vn", "Bộ môn Khoa học máy tính · Khoa CN&KT", "Phó Trưởng khoa, Trưởng Bộ môn KHMT · Tiến sĩ Khoa học máy tính", "/images/lecturers/thNgoc-chibo-v2.jpg", 12),
            ("gv002", "PGS. TS. Hồ Sỹ Thắng", "ho.sy.thang@dthu.edu.vn", "Khoa Công nghệ và Kỹ thuật · ĐH Đồng Tháp", "Phó Hiệu trưởng, Phụ trách Khoa Công nghệ và Kỹ thuật", "/images/lecturers/ho-sy-thang.webp", 10),
            ("gv003", "ThS. Lê Minh Thư", "le.minh.thu@dthu.edu.vn", "Bộ môn Công nghệ thông tin · Khoa CN&KT", "Phó Trưởng bộ môn phụ trách BM CNTT · Hệ thống thông tin", "/images/lecturers/coThu.jpg", 12),
            ("gv004", "TS. Lê Bảo Quốc", "le.bao.quoc@dthu.edu.vn", "Bộ môn Kỹ thuật · Khoa CN&KT", "Trưởng Bộ môn Kỹ thuật · Xây dựng & Hạ tầng thông minh", "/images/lecturers/le-bao-quoc.webp", 10),
            ("gv005", "TS. Nguyễn Anh Thoại", "nguyen.anh.thoai@dthu.edu.vn", "Bộ môn Công nghệ sinh học & Thực phẩm", "Trưởng Bộ môn CNSH-TP · Tiến sĩ Khoa học thực phẩm", "/images/lecturers/thThoai.jpg", 10),
            ("gv006", "ThS. Huỳnh Lê Uyên Minh", "huynh.le.uyen.minh@dthu.edu.vn", "Bộ môn Khoa học máy tính · Khoa CN&KT", "Khai phá dữ liệu, Máy học & Lập trình ứng dụng", "/images/lecturers/coMinh.jpg", 12),
            ("gv007", "ThS. Lê Minh Hiếu", "le.minh.hieu@dthu.edu.vn", "Bộ môn Khoa học máy tính · Khoa CN&KT", "Công nghệ phần mềm & Xử lý ngôn ngữ tự nhiên (NLP)", "/images/lecturers/thHieu.png", 12),
            ("gv008", "ThS. Nguyễn Quốc Anh", "nguyen.quoc.anh@dthu.edu.vn", "Bộ môn Công nghệ thông tin · Khoa CN&KT", "Thị giác máy tính & Trí tuệ nhân tạo", "/images/lecturers/thAnh.jpg", 10),
            ("gv009", "ThS. Phạm Huệ Minh", "pham.hue.minh@dthu.edu.vn", "Bộ môn Công nghệ thông tin · Khoa CN&KT", "Thiết kế đồ họa, Lập trình C++ & Ứng dụng Web", "/images/lecturers/pham-hue-minh.webp", 12),
            ("gv010", "ThS. Bùi Dương", "bui.duong@dthu.edu.vn", "Bộ môn Công nghệ thông tin · Khoa CN&KT", "Phát triển hệ thống Web & Công nghệ phần mềm", "/images/lecturers/bui-duong.webp", 12),
            ("gv011", "TS. Võ Thành Vĩnh", "vo.thanh.vinh@dthu.edu.vn", "Bộ môn Kỹ thuật · Khoa CN&KT", "Tiến sĩ Kỹ thuật điện tử · Vi mạch & Hệ thống nhúng", "/images/lecturers/thVinh_new.jpeg", 10),
            ("gv012", "TS. Trần Đức Tường", "tran.duc.tuong@dthu.edu.vn", "Bộ môn Công nghệ sinh học & Thực phẩm", "Công nghệ sinh học ứng dụng trong y dược và thực phẩm", "/images/lecturers/thTuong.jpg", 10)
        };
        foreach (var (code, name, email, dept, spec, avatar, maxSv) in lecturerSeed)
        {
            var existing = await db.Lecturers.Include(l => l.User).FirstOrDefaultAsync(l => l.LecturerCode == code.ToUpper(), ct);
            if (existing is null)
            {
                var u = User(email, code, name, Role.Lecturer, "Gv@12345");
                db.Users.Add(u);
                db.Lecturers.Add(new LecturerProfile
                {
                    User = u,
                    LecturerCode = code.ToUpper(),
                    Department = dept,
                    Specialization = spec,
                    AvatarUrl = avatar,
                    MaxStudents = maxSv
                });
            }
            else
            {
                existing.User.FullName = name;
                existing.User.Email = email;
                existing.Department = dept;
                existing.Specialization = spec;
                existing.AvatarUrl = avatar;
                existing.MaxStudents = maxSv;
            }
        }
        await db.SaveChangesAsync(ct);

        var partnerCompanies = new[]
        {
            new { Tax = "0102100740", Name = "FPT Software Việt Nam", Logo = "/images/companies/fpt.png", Address = "Khu Công nghệ cao, TP. Thủ Đức, TP.HCM & Cần Thơ", Industry = "Xuất khẩu phần mềm · AI · Cloud", Website = "https://fptsoftware.com", Desc = "Công ty phần mềm hàng đầu Việt Nam thuộc Tập đoàn FPT, đối tác chiến lược toàn cầu.", Rep = "Phạm Minh Tuấn", Email = "hr@fpt-demo.vn", Phone = "02873009999", JobTitle = "Thực tập sinh Lập trình .NET / React (FPT Software)", Major = "Công nghệ thông tin", JobType = InternshipType.Tttn, Mode = WorkMode.Hybrid, Loc = "TP.HCM / Cần Thơ", Allowance = "5.000.000 VND/tháng" },
            new { Tax = "0100109106", Name = "Tổng Công ty Giải pháp Doanh nghiệp Viettel", Logo = "/images/companies/viettel.png", Address = "Quận Cầu Giấy, Hà Nội & Chi nhánh ĐBSCL", Industry = "Viễn thông · Chuyển đổi số · An ninh mạng", Website = "https://solutions.viettel.vn", Desc = "Đơn vị tiên phong triển khai Chính phủ số, Đô thị thông minh và Hạ tầng Cloud tại Việt Nam.", Rep = "Nguyễn Hoàng Nam", Email = "tuyendung@viettel-partner.vn", Phone = "02462660198", JobTitle = "Thực tập sinh Khoa học máy tính & An ninh mạng (Viettel)", Major = "Khoa học máy tính", JobType = InternshipType.Tttn, Mode = WorkMode.Onsite, Loc = "TP.HCM / Cần Thơ", Allowance = "4.500.000 VND/tháng" },
            new { Tax = "0106869738", Name = "Công ty Công nghệ Thông tin VNPT (VNPT-IT)", Logo = "/images/companies/vnpt.png", Address = "TP. Cao Lãnh, Đồng Tháp & TP.HCM", Industry = "Chuyển đổi số · Phần mềm hành chính công", Website = "https://vnptit.vn", Desc = "Đối tác công nghệ trọng điểm đồng hành cùng chính quyền số tỉnh Đồng Tháp.", Rep = "Lê Văn Đức", Email = "hr@vnptit-partner.vn", Phone = "02773851111", JobTitle = "Thực tập sinh Phát triển Web & CSDL (VNPT Đồng Tháp)", Major = "Công nghệ thông tin", JobType = InternshipType.Ttcs, Mode = WorkMode.Onsite, Loc = "TP. Cao Lãnh, Đồng Tháp", Allowance = "3.500.000 VND/tháng" },
            new { Tax = "0303490096", Name = "VNG Corporation (Zalo & VNG Cloud)", Logo = "/images/companies/vng.png", Address = "VNG Campus, Quận 7, TP. Hồ Chí Minh", Industry = "Internet · Fintech · Cloud · Game", Website = "https://vng.com.vn", Desc = "Kỳ lân công nghệ đầu tiên của Việt Nam, vận hành hệ sinh thái Zalo, ZaloPay và VNG Cloud.", Rep = "Trần Minh Khoa", Email = "careers@vng-partner.vn", Phone = "02839623888", JobTitle = "Thực tập sinh Frontend TypeScript / React (VNG)", Major = "Khoa học máy tính", JobType = InternshipType.Tttn, Mode = WorkMode.Hybrid, Loc = "Quận 7, TP.HCM", Allowance = "7.000.000 VND/tháng" },
            new { Tax = "0301451822", Name = "TMA Solutions Việt Nam", Logo = "/images/companies/tma.png", Address = "Công viên Phần mềm Quang Trung, Q.12, TP.HCM", Industry = "Gia công phần mềm quốc tế · 5G · AI", Website = "https://tmasolutions.vn", Desc = "Doanh nghiệp phần mềm quy mô hơn 4.000 kỹ sư, phục vụ khách hàng tại Mỹ, Châu Âu, Nhật Bản.", Rep = "Nguyễn Hữu Lợi", Email = "intern@tma-partner.vn", Phone = "02838912516", JobTitle = "Thực tập sinh Kiểm thử phần mềm Automation QA (TMA)", Major = "Công nghệ thông tin", JobType = InternshipType.Ttcs, Mode = WorkMode.Onsite, Loc = "Q.12, TP.HCM", Allowance = "4.000.000 VND/tháng" },
            new { Tax = "0309981726", Name = "KMS Technology Việt Nam", Logo = "/images/companies/kms.png", Address = "Quận Tân Bình, TP. Hồ Chí Minh", Industry = "Phát triển sản phẩm phần mềm (Hoa Kỳ)", Website = "https://kms-technology.com", Desc = "Công ty công nghệ có trụ sở tại Atlanta (Mỹ) và trung tâm kỹ thuật lớn tại Việt Nam.", Rep = "Đặng Thùy Trang", Email = "talent@kms-partner.vn", Phone = "02838119977", JobTitle = "KMS Fresher / Thực tập sinh Fullstack JS & .NET", Major = "Khoa học máy tính", JobType = InternshipType.Tttn, Mode = WorkMode.Hybrid, Loc = "Tân Bình, TP.HCM", Allowance = "6.000.000 VND/tháng" },
            new { Tax = "0302183711", Name = "NashTech Việt Nam (Harvey Nash Group)", Logo = "/images/companies/nashtech.png", Address = "Tòa nhà E-Town, Tân Bình, TP.HCM", Industry = "Tư vấn & Kỹ thuật phần mềm toàn cầu (Anh Quốc)", Website = "https://nashtechglobal.com", Desc = "Thành viên Tập đoàn Harvey Nash (UK), chuyên sâu về kiến trúc Microservices, .NET và Cloud.", Rep = "Vũ Quốc Thịnh", Email = "rookies@nashtech-partner.vn", Phone = "02838106200", JobTitle = "NashTech Rookies — Thực tập sinh .NET & Cloud", Major = "Công nghệ thông tin", JobType = InternshipType.Tttn, Mode = WorkMode.Hybrid, Loc = "TP. Hồ Chí Minh", Allowance = "6.500.000 VND/tháng" },
            new { Tax = "0310481925", Name = "Bosch Global Software Technologies Vietnam", Logo = "/images/companies/bosch.png", Address = "Quận 1 & Tân Bình, TP. Hồ Chí Minh", Industry = "Phần mềm ô tô · Embedded · Vi mạch · AIoT (Đức)", Website = "https://bosch.com.vn", Desc = "Trung tâm R&D phần mềm & kỹ thuật lớn của Tập đoàn Bosch (CHLB Đức) tại Đông Nam Á.", Rep = "Nguyễn Bảo Ngọc", Email = "hr@bosch-partner.vn", Phone = "02838128000", JobTitle = "Thực tập sinh Kỹ thuật Điện - Điện tử & Embedded AIoT (Bosch)", Major = "Kỹ thuật điện, điện tử", JobType = InternshipType.Tttn, Mode = WorkMode.Onsite, Loc = "TP. Hồ Chí Minh", Allowance = "8.000.000 VND/tháng" },
            new { Tax = "0305289153", Name = "Công ty CP Dịch vụ Di động Trực tuyến (MoMo)", Logo = "/images/companies/momo.png", Address = "Phú Mỹ Hưng, Quận 7, TP.HCM", Industry = "Fintech · Siêu ứng dụng thanh toán", Website = "https://momo.vn", Desc = "Nền tảng ví điện tử và tài chính số hàng đầu Việt Nam với hơn 30 triệu người dùng.", Rep = "Lê Minh Phương", Email = "jobs@momo-partner.vn", Phone = "02873065555", JobTitle = "Thực tập sinh Phân tích Nghiệp vụ & Fintech (MoMo)", Major = "Tài chính - Ngân hàng", JobType = InternshipType.Tttn, Mode = WorkMode.Hybrid, Loc = "Quận 7, TP.HCM", Allowance = "7.500.000 VND/tháng" },
            new { Tax = "0312650437", Name = "Grab Vietnam R&D Center", Logo = "/images/companies/grab.png", Address = "Quận 10, TP. Hồ Chí Minh", Industry = "Siêu ứng dụng · Logistics · Big Data (Singapore)", Website = "https://grab.careers", Desc = "Trung tâm R&D & Vận hành tại Việt Nam của Tập đoàn Grab (Singapore).", Rep = "Trần Anh Dũng", Email = "campus@grab-partner.vn", Phone = "02871087108", JobTitle = "Grab Campus — Thực tập sinh Vận hành & Chuỗi cung ứng", Major = "Logistics và quản lý chuỗi cung ứng", JobType = InternshipType.Tttn, Mode = WorkMode.Hybrid, Loc = "Quận 10, TP.HCM", Allowance = "8.000.000 VND/tháng" },
            new { Tax = "0305749195", Name = "Axon Active Vietnam (Thụy Sĩ)", Logo = "/images/companies/axon.png", Address = "Quận Phú Nhuận, TP.HCM & Cần Thơ", Industry = "Agile Software Development (Thụy Sĩ)", Website = "https://axonactive.com", Desc = "Công ty phần mềm Thụy Sĩ tiên phong áp dụng quy trình Agile/Scrum tại Việt Nam.", Rep = "Nguyễn Thanh Tùng", Email = "hr@axon-partner.vn", Phone = "02839977000", JobTitle = "Thực tập sinh Agile Fullstack & Tiếng Anh chuyên ngành", Major = "Ngôn ngữ Anh", JobType = InternshipType.Ttcs, Mode = WorkMode.Remote, Loc = "Làm việc từ xa / Cần Thơ", Allowance = "4.500.000 VND/tháng" },
            new { Tax = "0100112437", Name = "Ngân hàng TMCP Ngoại thương Việt Nam (Vietcombank Đồng Tháp)", Logo = "/images/companies/vietcombank.png", Address = "Đường 30/4, TP. Cao Lãnh, Đồng Tháp", Industry = "Tài chính · Ngân hàng thương mại", Website = "https://vietcombank.com.vn", Desc = "Ngân hàng thương mại hàng đầu Việt Nam, tiếp nhận thực tập sinh khối ngành Kinh tế - Tài chính tại Đồng Tháp.", Rep = "Huỳnh Minh Trí", Email = "hr@vcb-dongthap.vn", Phone = "02773852999", JobTitle = "Thực tập sinh Quan hệ Khách hàng & Tín dụng (Vietcombank)", Major = "Tài chính - Ngân hàng", JobType = InternshipType.Tttn, Mode = WorkMode.Onsite, Loc = "TP. Cao Lãnh, Đồng Tháp", Allowance = "3.500.000 VND/tháng" },
            new { Tax = "0100150619", Name = "Ngân hàng TMCP Đầu tư và Phát triển Việt Nam (BIDV Đồng Tháp)", Logo = "/images/companies/bidv.png", Address = "Quốc lộ 30, TP. Cao Lãnh, Đồng Tháp", Industry = "Ngân hàng · Kế toán · Đầu tư", Website = "https://bidv.com.vn", Desc = "Định chế tài chính lớn tại ĐBSCL, phối hợp đào tạo thực tế cho sinh viên ĐH Đồng Tháp.", Rep = "Nguyễn Ngọc Hân", Email = "hr@bidv-dongthap.vn", Phone = "02773851888", JobTitle = "Thực tập sinh Kế toán Giao dịch & Ngân hàng (BIDV)", Major = "Kế toán", JobType = InternshipType.Ttcs, Mode = WorkMode.Onsite, Loc = "TP. Cao Lãnh, Đồng Tháp", Allowance = "3.000.000 VND/tháng" },
            new { Tax = "0100112500", Name = "Deloitte Việt Nam (Kiểm toán & Tư vấn)", Logo = "/images/companies/deloitte.png", Address = "Quận 1, TP. Hồ Chí Minh", Industry = "Kiểm toán · Thuế · Tư vấn quản trị (Big4)", Website = "https://deloitte.com/vn", Desc = "Hãng kiểm toán và tư vấn hàng đầu thế giới thuộc nhóm Big4.", Rep = "Trần Thảo Vy", Email = "careers@deloitte-partner.vn", Phone = "02871014555", JobTitle = "Thực tập sinh Kiểm toán & Kế toán Doanh nghiệp (Deloitte)", Major = "Kế toán", JobType = InternshipType.Tttn, Mode = WorkMode.Hybrid, Loc = "Quận 1, TP.HCM", Allowance = "6.000.000 VND/tháng" },
            new { Tax = "0300625210", Name = "Tổng Công ty Du lịch Sài Gòn (Saigontourist Group)", Logo = "/images/companies/saigontourist.png", Address = "Quận 1, TP.HCM & Khu Du lịch Đồng Tháp", Industry = "Du lịch · Lữ hành · Nhà hàng Khách sạn", Website = "https://saigontourist.net", Desc = "Tập đoàn du lịch hàng đầu Việt Nam, tiếp nhận thực tập sinh ngành Việt Nam học, Quản trị kinh doanh và Ngoại ngữ.", Rep = "Lê Thị Thu Hà", Email = "hr@saigontourist-partner.vn", Phone = "02838292291", JobTitle = "Thực tập sinh Điều hành Tour & Hướng dẫn Du lịch", Major = "Việt Nam học", JobType = InternshipType.Tttn, Mode = WorkMode.Onsite, Loc = "TP.HCM / Đồng Tháp", Allowance = "4.000.000 VND/tháng" },
            new { Tax = "1600192619", Name = "Tập đoàn Lộc Trời (Nông nghiệp Công nghệ cao)", Logo = "/images/companies/loc-troi.png", Address = "Long Xuyên, An Giang & Đồng Tháp", Industry = "Nông nghiệp · Giống cây trồng · Chuỗi cung ứng", Website = "https://loctroi.vn", Desc = "Tập đoàn dịch vụ nông nghiệp hàng đầu ĐBSCL, tiếp nhận thực tập sinh Nông học, Công nghệ nông nghiệp & Logistics.", Rep = "Phạm Văn Sơn", Email = "tuyendung@loctroi-partner.vn", Phone = "02963841502", JobTitle = "Thực tập sinh Kỹ thuật Nông học & Nông nghiệp thông minh", Major = "Nông học", JobType = InternshipType.Tttn, Mode = WorkMode.Onsite, Loc = "Đồng Tháp / An Giang", Allowance = "4.500.000 VND/tháng" },
            new { Tax = "1400112623", Name = "Công ty Cổ phần Vĩnh Hoàn (Thủy sản Đồng Tháp)", Logo = "/images/companies/vinh-hoan.png", Address = "KCN Trần Quốc Toản, TP. Cao Lãnh, Đồng Tháp", Industry = "Chế biến thủy sản xuất khẩu · Công nghệ thực phẩm", Website = "https://vinhhoan.com", Desc = "Doanh nghiệp xuất khẩu thủy sản hàng đầu thế giới đặt trụ sở tại TP. Cao Lãnh, Đồng Tháp.", Rep = "Nguyễn Kim Chi", Email = "hr@vinhhoan-partner.vn", Phone = "02773891166", JobTitle = "Thực tập sinh Công nghệ Thực phẩm & QC Thủy sản", Major = "Công nghệ thực phẩm", JobType = InternshipType.Tttn, Mode = WorkMode.Onsite, Loc = "TP. Cao Lãnh, Đồng Tháp", Allowance = "4.500.000 VND/tháng" },
            new { Tax = "1402198888", Name = "Công ty TNHH Công nghệ Tín Tiến Đồng Tháp", Logo = "/images/companies/dthu.png", Address = "TP. Cao Lãnh, Tỉnh Đồng Tháp", Industry = "Giải pháp phần mềm địa phương · Hạ tầng CNTT", Website = "https://tintien.vn", Desc = "Doanh nghiệp công nghệ tại Đồng Tháp thường xuyên tiếp nhận và hướng dẫn sinh viên CNTT ĐH Đồng Tháp.", Rep = "Nguyễn Hữu Tín", Email = "contact@tintien-dthu.vn", Phone = "02773899888", JobTitle = "Thực tập sinh Công sở Web & Hỗ trợ Hệ thống (Đồng Tháp)", Major = "Công nghệ thông tin", JobType = InternshipType.Ttcs, Mode = WorkMode.Onsite, Loc = "TP. Cao Lãnh, Đồng Tháp", Allowance = "3.000.000 VND/tháng" },
            new { Tax = "1400999001", Name = "Cụm Trường Thực hành Sư phạm ĐH Đồng Tháp & THPT Chuyên", Logo = "/images/companies/dthu.png", Address = "TP. Cao Lãnh & TP. Sa Đéc, Đồng Tháp", Industry = "Giáo dục & Đào tạo · Sư phạm", Website = "https://dthu.edu.vn", Desc = "Mạng lưới cơ sở kiến tập và thực tập sư phạm chính quy dành cho sinh viên khối ngành Giáo dục ĐH Đồng Tháp.", Rep = "TS. Phạm Minh Tuấn", Email = "supham@dthu.edu.vn", Phone = "02773882225", JobTitle = "Thực tập Sư phạm Tin học / Toán / Tiếng Anh / Tiểu học", Major = "Sư phạm Tin học", JobType = InternshipType.Tttn, Mode = WorkMode.Onsite, Loc = "TP. Cao Lãnh, Đồng Tháp", Allowance = "Theo quy chế ĐH Đồng Tháp" }
        };

        var now = DateTime.UtcNow.Date;
        if (!await db.Periods.AnyAsync(ct))
        {
            foreach (var (type, name, startOffset) in new[]
            {
                (InternshipType.Ttcs, "Thực tập công sở – Học kỳ 1 (2026–2027)", 14),
                (InternshipType.Tttn, "Thực tập tốt nghiệp – Học kỳ 1 (2026–2027)", 21)
            })
            {
                var period = new InternshipPeriod
                {
                    Name = name,
                    Type = type,
                    Status = PeriodStatus.Open,
                    RegisterStart = now.AddDays(-7),
                    RegisterEnd = now.AddDays(startOffset - 3),
                    StartDate = now.AddDays(startOffset),
                    EndDate = now.AddDays(startOffset + (type == InternshipType.Ttcs ? 8 : 12) * 7),
                    ReportDeadline = now.AddDays(startOffset + (type == InternshipType.Ttcs ? 8 : 12) * 7 + 7),
                    GradingDeadline = now.AddDays(startOffset + (type == InternshipType.Ttcs ? 8 : 12) * 7 + 21)
                };
                period.SetConfig(PeriodConfig.DefaultFor(type));
                db.Periods.Add(period);
            }
            await db.SaveChangesAsync(ct);
        }

        var ttcsPeriod = await db.Periods.FirstOrDefaultAsync(p => p.Type == InternshipType.Ttcs, ct);
        var tttnPeriod = await db.Periods.FirstOrDefaultAsync(p => p.Type == InternshipType.Tttn, ct);

        foreach (var item in partnerCompanies)
        {
            var company = await db.Companies.FirstOrDefaultAsync(c => c.TaxCode == item.Tax, ct);
            if (company is null)
            {
                company = new Company
                {
                    TaxCode = item.Tax,
                    Name = item.Name,
                    LogoUrl = item.Logo,
                    Address = item.Address,
                    Industry = item.Industry,
                    Website = item.Website,
                    Description = item.Desc,
                    RepresentativeName = item.Rep,
                    ContactEmail = item.Email,
                    ContactPhone = item.Phone,
                    VerifyStatus = CompanyVerifyStatus.Verified,
                    VerifiedAt = DateTime.UtcNow
                };
                db.Companies.Add(company);

                if (!await db.Users.AnyAsync(u => u.Email == item.Email, ct))
                {
                    var hr = User(item.Email, item.Email, item.Rep, Role.CompanyMember, "Hr@12345");
                    db.Users.Add(hr);
                    db.CompanyMembers.Add(new CompanyMember
                    {
                        User = hr,
                        Company = company,
                        MemberRole = CompanyMemberRole.Admin,
                        Position = "Trưởng bộ phận Tuyển dụng"
                    });
                }
                await db.SaveChangesAsync(ct);
            }
            else if (string.IsNullOrWhiteSpace(company.LogoUrl))
            {
                company.LogoUrl = item.Logo;
                await db.SaveChangesAsync(ct);
            }

            var targetPeriod = item.JobType == InternshipType.Ttcs ? (ttcsPeriod ?? tttnPeriod) : (tttnPeriod ?? ttcsPeriod);
            if (targetPeriod is not null && !await db.JobPosts.AnyAsync(j => j.CompanyId == company.Id && j.Title == item.JobTitle, ct))
            {
                db.JobPosts.Add(new JobPost
                {
                    CompanyId = company.Id,
                    PeriodId = targetPeriod.Id,
                    Title = item.JobTitle,
                    InternshipType = item.JobType,
                    Major = item.Major,
                    Description = $"{item.Desc} Sinh viên tham gia thực tập trực tiếp cùng mentor chuyên môn.",
                    Requirements = "Nắm vững kiến thức chuyên ngành, thái độ cầu tiến, tinh thần làm việc nhóm tốt.",
                    Location = item.Loc,
                    WorkMode = item.Mode,
                    Allowance = item.Allowance,
                    Quota = 6,
                    Deadline = targetPeriod.RegisterEnd,
                    Status = JobPostStatus.Open,
                    ApprovedAt = DateTime.UtcNow
                });
            }
        }
        await db.SaveChangesAsync(ct);

        // Seed 30 tập đoàn công nghệ hàng đầu thế giới
        var globalPartners = new[]
        {
            new { Tax = "US911144442", Name = "Microsoft Corporation", Logo = "/images/companies/microsoft.png", Address = "Redmond, WA (Hoa Kỳ) & Microsoft Việt Nam", Industry = "Cloud Azure · AI · Phần mềm doanh nghiệp", Website = "https://microsoft.com", JobTitle = "Microsoft Explore — Thực tập sinh Cloud Azure & .NET", Major = "Công nghệ thông tin", Mode = WorkMode.Hybrid, Loc = "Remote / TP.HCM", Allowance = "12.000.000 VND/tháng" },
            new { Tax = "US942404110", Name = "Apple Inc.", Logo = "/images/companies/apple.png", Address = "Cupertino, CA (Hoa Kỳ) & Apple Việt Nam", Industry = "Thiết bị thông minh · iOS · Silicon", Website = "https://apple.com", JobTitle = "Apple Engineering Intern — Swift & iOS Ecosystem", Major = "Khoa học máy tính", Mode = WorkMode.Hybrid, Loc = "TP.HCM / Remote", Allowance = "15.000.000 VND/tháng" },
            new { Tax = "US943177549", Name = "NVIDIA Corporation", Logo = "/images/companies/nvidia.png", Address = "Santa Clara, CA (Hoa Kỳ) & Trung tâm R&D AI Việt Nam", Industry = "GPU · AI Computing · Deep Learning", Website = "https://nvidia.com", JobTitle = "NVIDIA AI Research & CUDA Computing Intern", Major = "Khoa học máy tính", Mode = WorkMode.Hybrid, Loc = "Hà Nội / TP.HCM", Allowance = "18.000.000 VND/tháng" },
            new { Tax = "US770493581", Name = "Google LLC (Alphabet)", Logo = "/images/companies/google.png", Address = "Mountain View, CA (Hoa Kỳ) & Google APAC", Industry = "Search · Cloud · Android · Gemini AI", Website = "https://about.google", JobTitle = "Google STEP — Thực tập sinh Kỹ thuật Phần mềm", Major = "Công nghệ thông tin", Mode = WorkMode.Hybrid, Loc = "Singapore / Remote", Allowance = "16.000.000 VND/tháng" },
            new { Tax = "US201665019", Name = "Meta Platforms Inc.", Logo = "/images/companies/meta.png", Address = "Menlo Park, CA (Hoa Kỳ)", Industry = "Mạng xã hội · React · VR/AR · LLaMA AI", Website = "https://meta.com", JobTitle = "Meta Frontend & React Open Source Intern", Major = "Công nghệ thông tin", Mode = WorkMode.Remote, Loc = "Làm việc từ xa", Allowance = "14.000.000 VND/tháng" },
            new { Tax = "US911646860", Name = "Amazon Web Services (AWS)", Logo = "/images/companies/amazon.png", Address = "Seattle, WA (Hoa Kỳ) & AWS Việt Nam", Industry = "Cloud Computing · Thương mại điện tử", Website = "https://aws.amazon.com", JobTitle = "AWS Cloud Solutions Architect Intern", Major = "Công nghệ thông tin", Mode = WorkMode.Hybrid, Loc = "TP.HCM / Hà Nội", Allowance = "12.000.000 VND/tháng" },
            new { Tax = "US810861541", Name = "OpenAI", Logo = "/images/companies/openai.png", Address = "San Francisco, CA (Hoa Kỳ)", Industry = "Trí tuệ nhân tạo · Large Language Models", Website = "https://openai.com", JobTitle = "Thực tập sinh Ứng dụng LLM & Prompt Engineering", Major = "Khoa học máy tính", Mode = WorkMode.Remote, Loc = "Làm việc từ xa", Allowance = "18.000.000 VND/tháng" },
            new { Tax = "US861820001", Name = "Anthropic", Logo = "/images/companies/anthropic.png", Address = "San Francisco, CA (Hoa Kỳ)", Industry = "AI Safety · Claude Models", Website = "https://anthropic.com", JobTitle = "Thực tập sinh AI Evaluation & Safety Engineering", Major = "Khoa học máy tính", Mode = WorkMode.Remote, Loc = "Làm việc từ xa", Allowance = "16.000.000 VND/tháng" },
            new { Tax = "US912197729", Name = "Tesla Inc.", Logo = "/images/companies/tesla.png", Address = "Austin, TX (Hoa Kỳ)", Industry = "Xe điện · Năng lượng sạch · Tự hành", Website = "https://tesla.com", JobTitle = "Tesla Embedded Firmware & Electrical Intern", Major = "Kỹ thuật điện, điện tử", Mode = WorkMode.Onsite, Loc = "Khu vực APAC", Allowance = "14.000.000 VND/tháng" },
            new { Tax = "KR124810099", Name = "Samsung Electronics (SEV / SRV)", Logo = "/images/companies/samsung.png", Address = "Trung tâm R&D Samsung Hà Nội & TP.HCM", Industry = "Di động · Bán dẫn · AIoT (Hàn Quốc)", Website = "https://samsung.com", JobTitle = "Samsung R&D — Thực tập sinh Android & Vi mạch", Major = "Kỹ thuật điện, điện tử", Mode = WorkMode.Onsite, Loc = "Hà Nội / TP.HCM", Allowance = "9.000.000 VND/tháng" },
            new { Tax = "JP101040104", Name = "Sony Group Corporation", Logo = "/images/companies/sony.png", Address = "Tokyo (Nhật Bản) & Sony Việt Nam", Industry = "Điện tử tiêu dùng · Giải trí · Cảm biến ảnh", Website = "https://sony.com", JobTitle = "Thực tập sinh Thiết kế Đa phương tiện & IoT", Major = "Kỹ thuật điện, điện tử", Mode = WorkMode.Hybrid, Loc = "TP.HCM / Remote", Allowance = "9.500.000 VND/tháng" },
            new { Tax = "US130871985", Name = "IBM Corporation", Logo = "/images/companies/ibm.png", Address = "Armonk, NY (Hoa Kỳ) & IBM Việt Nam", Industry = "Hybrid Cloud · Enterprise AI · Quantum", Website = "https://ibm.com", JobTitle = "IBM Associate Data & Enterprise Systems Intern", Major = "Khoa học máy tính", Mode = WorkMode.Hybrid, Loc = "TP.HCM / Hà Nội", Allowance = "10.000.000 VND/tháng" },
            new { Tax = "US942806619", Name = "Oracle Corporation", Logo = "/images/companies/oracle.png", Address = "Austin, TX (Hoa Kỳ) & Oracle Việt Nam", Industry = "Cơ sở dữ liệu · ERP · Cloud Infrastructure", Website = "https://oracle.com", JobTitle = "Oracle Database & Java Cloud Intern", Major = "Công nghệ thông tin", Mode = WorkMode.Hybrid, Loc = "TP.HCM", Allowance = "10.500.000 VND/tháng" },
            new { Tax = "US941672743", Name = "Intel Corporation (Intel Products Vietnam)", Logo = "/images/companies/intel.png", Address = "Khu Công nghệ cao, TP. Thủ Đức, TP.HCM", Industry = "Bán dẫn · Chipset · Kiểm thử vi mạch", Website = "https://intel.com", JobTitle = "Intel Semiconductor Test & Automation Intern", Major = "Kỹ thuật điện, điện tử", Mode = WorkMode.Onsite, Loc = "TP. Thủ Đức, TP.HCM", Allowance = "9.000.000 VND/tháng" },
            new { Tax = "US941692300", Name = "Advanced Micro Devices (AMD)", Logo = "/images/companies/amd.png", Address = "Santa Clara, CA (Hoa Kỳ)", Industry = "CPU · GPU · High Performance Computing", Website = "https://amd.com", JobTitle = "AMD Graphics & System Software Intern", Major = "Kỹ thuật điện, điện tử", Mode = WorkMode.Remote, Loc = "Làm việc từ xa", Allowance = "11.000.000 VND/tháng" },
            new { Tax = "US953685934", Name = "Qualcomm Incorporated", Logo = "/images/companies/qualcomm.png", Address = "San Diego, CA (Hoa Kỳ) & Qualcomm Hà Nội", Industry = "5G · Snapdragon · AI Edge", Website = "https://qualcomm.com", JobTitle = "Qualcomm Wireless 5G & Embedded Intern", Major = "Kỹ thuật điện, điện tử", Mode = WorkMode.Onsite, Loc = "Hà Nội", Allowance = "11.000.000 VND/tháng" },
            new { Tax = "TW22099131", Name = "TSMC (Taiwan Semiconductor)", Logo = "/images/companies/tsmc.png", Address = "Hsinchu (Đài Loan)", Industry = "Sản xuất bán dẫn hàng đầu thế giới", Website = "https://tsmc.com", JobTitle = "TSMC Smart Manufacturing & Data Intern", Major = "Logistics và quản lý chuỗi cung ứng", Mode = WorkMode.Hybrid, Loc = "Đài Loan / Remote", Allowance = "13.000.000 VND/tháng" },
            new { Tax = "DE143593636", Name = "SAP Labs Vietnam", Logo = "/images/companies/sap.png", Address = "Walldorf (Đức) & SAP Labs TP.HCM", Industry = "Phần mềm quản trị doanh nghiệp ERP (Đức)", Website = "https://sap.com", JobTitle = "SAP Business Technology & ERP Consulting Intern", Major = "Quản trị kinh doanh", Mode = WorkMode.Hybrid, Loc = "TP.HCM", Allowance = "11.000.000 VND/tháng" },
            new { Tax = "US943320693", Name = "Salesforce Inc.", Logo = "/images/companies/salesforce.png", Address = "San Francisco, CA (Hoa Kỳ)", Industry = "CRM Cloud · Enterprise SaaS", Website = "https://salesforce.com", JobTitle = "Salesforce CRM & Business Analyst Intern", Major = "Kinh doanh quốc tế", Mode = WorkMode.Remote, Loc = "Làm việc từ xa", Allowance = "10.000.000 VND/tháng" },
            new { Tax = "US770019522", Name = "Adobe Inc.", Logo = "/images/companies/adobe.png", Address = "San Jose, CA (Hoa Kỳ)", Industry = "Creative Cloud · UI/UX · Digital Media", Website = "https://adobe.com", JobTitle = "Adobe Digital Experience & UI/UX Intern", Major = "Công nghệ thông tin", Mode = WorkMode.Remote, Loc = "Làm việc từ xa", Allowance = "11.000.000 VND/tháng" },
            new { Tax = "US954672235", Name = "Netflix Inc.", Logo = "/images/companies/netflix.png", Address = "Los Gatos, CA (Hoa Kỳ)", Industry = "Streaming · Distributed Systems · Media", Website = "https://netflix.com", JobTitle = "Netflix Media Engineering & Streaming Intern", Major = "Khoa học máy tính", Mode = WorkMode.Remote, Loc = "Làm việc từ xa", Allowance = "14.000.000 VND/tháng" },
            new { Tax = "US452647441", Name = "Uber Technologies Inc.", Logo = "/images/companies/uber.png", Address = "San Francisco, CA (Hoa Kỳ)", Industry = "Mobility · Logistics · Real-time Maps", Website = "https://uber.com", JobTitle = "Uber Logistics Data & Marketplace Intern", Major = "Logistics và quản lý chuỗi cung ứng", Mode = WorkMode.Remote, Loc = "Làm việc từ xa", Allowance = "12.000.000 VND/tháng" },
            new { Tax = "US263051428", Name = "Airbnb Inc.", Logo = "/images/companies/airbnb.png", Address = "San Francisco, CA (Hoa Kỳ)", Industry = "Nền tảng Du lịch & Lưu trú toàn cầu", Website = "https://airbnb.com", JobTitle = "Airbnb Hospitality & Tourism Operations Intern", Major = "Việt Nam học", Mode = WorkMode.Remote, Loc = "Làm việc từ xa", Allowance = "10.000.000 VND/tháng" },
            new { Tax = "US270465600", Name = "Stripe Inc.", Logo = "/images/companies/stripe.png", Address = "South San Francisco & Dublin", Industry = "Hạ tầng thanh toán Fintech toàn cầu", Website = "https://stripe.com", JobTitle = "Stripe Fintech Payment API & Risk Intern", Major = "Tài chính - Ngân hàng", Mode = WorkMode.Remote, Loc = "Làm việc từ xa", Allowance = "14.000.000 VND/tháng" },
            new { Tax = "US270805829", Name = "Cloudflare Inc.", Logo = "/images/companies/cloudflare.png", Address = "San Francisco, CA (Hoa Kỳ) & Singapore", Industry = "Edge Network · CDN · Cybersecurity", Website = "https://cloudflare.com", JobTitle = "Cloudflare Network Security & Edge Intern", Major = "Khoa học máy tính", Mode = WorkMode.Remote, Loc = "Làm việc từ xa", Allowance = "12.000.000 VND/tháng" },
            new { Tax = "AU531024777", Name = "Atlassian Corporation", Logo = "/images/companies/atlassian.png", Address = "Sydney (Úc) & Trung tâm Kỹ thuật toàn cầu", Industry = "Jira · Confluence · DevTools (Úc)", Website = "https://atlassian.com", JobTitle = "Atlassian Agile Product & DevOps Intern", Major = "Công nghệ thông tin", Mode = WorkMode.Remote, Loc = "Làm việc từ xa", Allowance = "11.500.000 VND/tháng" },
            new { Tax = "US471861035", Name = "GitLab Inc.", Logo = "/images/companies/gitlab.png", Address = "Remote-First Global Company", Industry = "DevSecOps Platform · CI/CD", Website = "https://gitlab.com", JobTitle = "GitLab Remote DevSecOps Engineering Intern", Major = "Công nghệ thông tin", Mode = WorkMode.Remote, Loc = "Làm việc từ xa 100%", Allowance = "11.000.000 VND/tháng" },
            new { Tax = "CA850091234", Name = "Shopify Inc.", Logo = "/images/companies/shopify.png", Address = "Ottawa, Canada", Industry = "Nền tảng Thương mại điện tử toàn cầu", Website = "https://shopify.com", JobTitle = "Shopify E-Commerce & Digital Marketing Intern", Major = "Quản trị kinh doanh", Mode = WorkMode.Remote, Loc = "Làm việc từ xa", Allowance = "10.000.000 VND/tháng" },
            new { Tax = "SG201500001", Name = "Shopee Vietnam (Sea Group)", Logo = "/images/companies/shopee.png", Address = "Saigon Centre, Quận 1, TP.HCM", Industry = "Thương mại điện tử · Logistics (Singapore)", Website = "https://careers.shopee.vn", JobTitle = "Shopee Apprentice — Thương mại điện tử & Vận hành", Major = "Kinh doanh quốc tế", Mode = WorkMode.Hybrid, Loc = "Quận 1, TP.HCM", Allowance = "8.500.000 VND/tháng" },
            new { Tax = "SG201800002", Name = "TikTok Vietnam (ByteDance)", Logo = "/images/companies/tiktok.png", Address = "Quận 1, TP. Hồ Chí Minh", Industry = "Nền tảng sáng tạo nội dung & E-Commerce", Website = "https://careers.tiktok.com", JobTitle = "TikTok Operations & Content Strategy Intern", Major = "Ngôn ngữ Anh", Mode = WorkMode.Hybrid, Loc = "Quận 1, TP.HCM", Allowance = "9.000.000 VND/tháng" }
        };

        Company? firstGlobal = null;
        foreach (var g in globalPartners)
        {
            var company = await db.Companies.FirstOrDefaultAsync(c => c.TaxCode == g.Tax, ct);
            if (company is null)
            {
                company = new Company
                {
                    TaxCode = g.Tax,
                    Name = g.Name,
                    LogoUrl = g.Logo,
                    Address = g.Address,
                    Industry = g.Industry,
                    Website = g.Website,
                    Description = $"{g.Name} — Tập đoàn công nghệ hàng đầu thế giới ({g.Industry}).",
                    RepresentativeName = "Global University Recruiting",
                    ContactEmail = $"campus@{g.Logo.Split('/').Last().Replace(".png", "")}-partner.com",
                    ContactPhone = "+84 28 3822 9999",
                    VerifyStatus = CompanyVerifyStatus.Verified,
                    VerifiedAt = DateTime.UtcNow
                };
                db.Companies.Add(company);
                await db.SaveChangesAsync(ct);
            }
            firstGlobal ??= company;

            var p = tttnPeriod ?? ttcsPeriod;
            if (p is not null && !await db.JobPosts.AnyAsync(j => j.CompanyId == company.Id && j.Title == g.JobTitle, ct))
            {
                db.JobPosts.Add(new JobPost
                {
                    CompanyId = company.Id,
                    PeriodId = p.Id,
                    Title = g.JobTitle,
                    InternshipType = InternshipType.Tttn,
                    Major = g.Major,
                    Description = $"Chương trình thực tập sinh tài năng tại {g.Name} ({g.Industry}).",
                    Requirements = "Tư duy giải quyết vấn đề tốt, tiếng Anh giao tiếp/đọc hiểu tài liệu chuyên ngành.",
                    Location = g.Loc,
                    WorkMode = g.Mode,
                    Allowance = g.Allowance,
                    Quota = 4,
                    Deadline = p.RegisterEnd,
                    Status = JobPostStatus.Open,
                    ApprovedAt = DateTime.UtcNow
                });
            }
        }
        await db.SaveChangesAsync(ct);

        // Bảo đảm tất cả 40 ngành đào tạo của ĐH Đồng Tháp đều có vị trí thực tập
        var fallbackCo = await db.Companies.FirstOrDefaultAsync(c => c.TaxCode == "1400999001", ct) ?? firstGlobal;
        var extraMajors = new[]
        {
            ("Công nghệ sinh học", "Thực tập sinh Nghiên cứu Công nghệ Sinh học & Kiểm nghiệm", "TP. Cao Lãnh, Đồng Tháp"),
            ("Khoa học môi trường", "Thực tập sinh Quan trắc & Quản lý Môi trường ĐBSCL", "TP. Cao Lãnh, Đồng Tháp"),
            ("Kỹ thuật xây dựng", "Thực tập sinh Kỹ thuật Xây dựng & Giám sát Công trình", "Đồng Tháp / TP.HCM"),
            ("Quản lý công", "Thực tập sinh Hành chính công & Quản lý Nhà nước", "TP. Cao Lãnh, Đồng Tháp"),
            ("Luật", "Thực tập sinh Pháp chế Doanh nghiệp & Tư vấn Luật", "TP. Cao Lãnh / TP.HCM"),
            ("Ngôn ngữ Trung Quốc", "Thực tập sinh Biên phiên dịch Tiếng Trung Thương mại", "TP.HCM / Remote"),
            ("Quản lý văn hóa", "Thực tập sinh Tổ chức Sự kiện & Quản lý Văn hóa", "TP. Cao Lãnh, Đồng Tháp"),
            ("Công tác xã hội", "Thực tập sinh Công tác Xã hội & Hỗ trợ Cộng đồng", "Đồng Tháp"),
            ("Tâm lý học giáo dục", "Thực tập sinh Tham vấn Tâm lý Học đường", "TP. Cao Lãnh, Đồng Tháp"),
            ("Công nghệ nông nghiệp", "Thực tập sinh Nông nghiệp Số & Cảm biến IoT", "Đồng Tháp / An Giang"),
            ("Nuôi trồng thủy sản", "Thực tập sinh Kỹ thuật Nuôi trồng Thủy sản Bền vững", "TP. Cao Lãnh, Đồng Tháp"),
            ("Quản lý đất đai", "Thực tập sinh Địa chính & Hệ thống Thông tin Đất đai (GIS)", "TP. Cao Lãnh, Đồng Tháp"),
            ("Quản lý tài nguyên và môi trường", "Thực tập sinh Quản lý Tài nguyên Nước & Biến đổi Khí hậu", "Đồng Tháp"),
            ("Sư phạm Toán học", "Thực tập Sư phạm Toán học tại Trường THPT", "TP. Cao Lãnh, Đồng Tháp"),
            ("Sư phạm Tiếng Anh", "Thực tập Sư phạm Tiếng Anh tại Trường Phổ thông", "TP. Cao Lãnh, Đồng Tháp"),
            ("Sư phạm Ngữ văn", "Thực tập Sư phạm Ngữ văn tại Trường THPT", "TP. Cao Lãnh, Đồng Tháp"),
            ("Sư phạm Vật lý", "Thực tập Sư phạm Vật lý & Thí nghiệm STEM", "TP. Cao Lãnh, Đồng Tháp"),
            ("Sư phạm Hóa học", "Thực tập Sư phạm Hóa học tại Trường THPT", "TP. Cao Lãnh, Đồng Tháp"),
            ("Sư phạm Sinh học", "Thực tập Sư phạm Sinh học tại Trường THPT", "TP. Cao Lãnh, Đồng Tháp"),
            ("Sư phạm Lịch sử", "Thực tập Sư phạm Lịch sử tại Trường Phổ thông", "TP. Cao Lãnh, Đồng Tháp"),
            ("Sư phạm Địa lý", "Thực tập Sư phạm Địa lý tại Trường THPT", "TP. Cao Lãnh, Đồng Tháp"),
            ("Sư phạm Công nghệ", "Thực tập Sư phạm Công nghệ & Giáo dục STEM", "TP. Cao Lãnh, Đồng Tháp"),
            ("Sư phạm Khoa học tự nhiên", "Thực tập Sư phạm Khoa học Tự nhiên THCS", "TP. Cao Lãnh, Đồng Tháp"),
            ("Giáo dục Tiểu học", "Thực tập Giảng dạy Giáo dục Tiểu học", "TP. Cao Lãnh, Đồng Tháp"),
            ("Giáo dục Mầm non", "Thực tập Chăm sóc & Giáo dục Trẻ Mầm non", "TP. Cao Lãnh, Đồng Tháp"),
            ("Giáo dục Công dân", "Thực tập Sư phạm Giáo dục Công dân", "TP. Cao Lãnh, Đồng Tháp"),
            ("Giáo dục Thể chất", "Thực tập Huấn luyện & Giáo dục Thể chất", "TP. Cao Lãnh, Đồng Tháp")
        };
        if (fallbackCo is not null && (ttcsPeriod ?? tttnPeriod) is { } basePeriod)
        {
            foreach (var (major, title, loc) in extraMajors)
            {
                if (!await db.JobPosts.AnyAsync(j => j.Major == major, ct))
                {
                    db.JobPosts.Add(new JobPost
                    {
                        CompanyId = fallbackCo.Id,
                        PeriodId = basePeriod.Id,
                        Title = title,
                        InternshipType = major.StartsWith("Sư phạm") || major.StartsWith("Giáo dục") ? InternshipType.Tttn : InternshipType.Ttcs,
                        Major = major,
                        Description = $"Vị trí thực tập chính quy dành cho sinh viên ngành {major} Trường Đại học Đồng Tháp.",
                        Requirements = "Đáp ứng đủ điều kiện tín chỉ theo quy chế thực tập của Trường.",
                        Location = loc,
                        WorkMode = WorkMode.Onsite,
                        Allowance = "3.000.000 VND/tháng",
                        Quota = 5,
                        Deadline = basePeriod.RegisterEnd,
                        Status = JobPostStatus.Open,
                        ApprovedAt = DateTime.UtcNow
                    });
                }
            }
            await db.SaveChangesAsync(ct);
        }

        // Nạp doanh nghiệp & tin tuyển dụng thực tế đã cào đa ngành phù hợp ĐH Đồng Tháp
        var crawledJobsSeed = LoadCrawledJobsSeed();
        if ((ttcsPeriod ?? tttnPeriod) is { } defaultJobPeriod && crawledJobsSeed.Companies.Count > 0 && crawledJobsSeed.Jobs.Count > 0)
        {
            var allCompanies = await db.Companies.ToListAsync(ct);
            var companyByTax = allCompanies
                .GroupBy(c => c.TaxCode.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            var companyByName = allCompanies
                .GroupBy(c => c.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var changedCompanies = false;
            foreach (var c in crawledJobsSeed.Companies)
            {
                var tax = c.TaxCode.Trim();
                if (tax.Length > 20) tax = tax[..20];
                var name = c.Name.Trim();
                if (string.IsNullOrWhiteSpace(tax) || string.IsNullOrWhiteSpace(name))
                    continue;

                if (companyByTax.TryGetValue(tax, out var existingCo))
                {
                    if (existingCo.Name.Contains("vietnamworks", StringComparison.OrdinalIgnoreCase)
                        || existingCo.Name.Contains("topdev", StringComparison.OrdinalIgnoreCase))
                    {
                        existingCo.Name = name;
                        changedCompanies = true;
                    }
                    if (!string.IsNullOrWhiteSpace(c.Description)
                        && (string.IsNullOrWhiteSpace(existingCo.Description)
                            || existingCo.Description.Contains("nhân sự trẻ.", StringComparison.Ordinal)
                            || existingCo.Description.Contains("vietnamworks", StringComparison.OrdinalIgnoreCase)))
                    {
                        existingCo.Description = c.Description;
                        changedCompanies = true;
                    }
                    if (!string.IsNullOrWhiteSpace(existingCo.Website)
                        && (existingCo.Website.Contains("vietnamworks.com", StringComparison.OrdinalIgnoreCase)
                            || existingCo.Website.Contains("topdev.vn", StringComparison.OrdinalIgnoreCase)))
                    {
                        existingCo.Website = string.IsNullOrWhiteSpace(c.Website) ? null : c.Website.Trim();
                        changedCompanies = true;
                    }
                    continue;
                }
                if (companyByName.TryGetValue(name, out var sameName))
                {
                    companyByTax[tax] = sameName;
                    continue;
                }

                var entity = new Company
                {
                    TaxCode = tax,
                    Name = name,
                    LogoUrl = string.IsNullOrWhiteSpace(c.LogoUrl) ? null : c.LogoUrl.Trim(),
                    Address = string.IsNullOrWhiteSpace(c.Address) ? "Việt Nam" : c.Address.Trim(),
                    Industry = string.IsNullOrWhiteSpace(c.Industry) ? "Đa ngành nghề" : c.Industry.Trim(),
                    Website = string.IsNullOrWhiteSpace(c.Website) ? null : c.Website.Trim(),
                    Description = c.Description,
                    RepresentativeName = string.IsNullOrWhiteSpace(c.RepresentativeName) ? "Bộ phận Tuyển dụng" : c.RepresentativeName.Trim(),
                    ContactEmail = string.IsNullOrWhiteSpace(c.ContactEmail) ? $"hr.{tax.ToLowerInvariant()}@dthu-partner.vn" : c.ContactEmail.Trim(),
                    ContactPhone = string.IsNullOrWhiteSpace(c.ContactPhone) ? "02838000000" : c.ContactPhone.Trim(),
                    VerifyStatus = CompanyVerifyStatus.Verified,
                    VerifiedAt = DateTime.UtcNow
                };
                db.Companies.Add(entity);
                companyByTax[tax] = entity;
                companyByName[name] = entity;
                changedCompanies = true;
            }
            if (changedCompanies)
                await db.SaveChangesAsync(ct);

            var existingJobsByKey = (await db.JobPosts.ToListAsync(ct))
                .GroupBy(j => $"{j.CompanyId:N}|{j.Title.Trim().ToLowerInvariant()}", StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

            var changedJobs = false;
            foreach (var j in crawledJobsSeed.Jobs)
            {
                var tax = j.CompanyTaxCode.Trim();
                if (tax.Length > 20) tax = tax[..20];
                if (!companyByTax.TryGetValue(tax, out var company) || string.IsNullOrWhiteSpace(j.Title))
                    continue;

                var jobKey = $"{company.Id:N}|{j.Title.Trim().ToLowerInvariant()}";
                if (existingJobsByKey.TryGetValue(jobKey, out var existingJob))
                {
                    var nextDesc = j.Description.Trim();
                    var nextReq = j.Requirements.Trim();
                    if (existingJob.Description != nextDesc || existingJob.Requirements != nextReq)
                    {
                        existingJob.Description = nextDesc;
                        existingJob.Requirements = nextReq;
                        changedJobs = true;
                    }
                    continue;
                }

                var jobType = string.Equals(j.InternshipType, "Ttcs", StringComparison.OrdinalIgnoreCase)
                    ? InternshipType.Ttcs
                    : InternshipType.Tttn;
                var period = jobType == InternshipType.Ttcs ? (ttcsPeriod ?? defaultJobPeriod) : (tttnPeriod ?? defaultJobPeriod);
                var workMode = j.WorkMode.Trim().ToLowerInvariant() switch
                {
                    "remote" => WorkMode.Remote,
                    "hybrid" => WorkMode.Hybrid,
                    _ => WorkMode.Onsite
                };

                var entity = new JobPost
                {
                    CompanyId = company.Id,
                    PeriodId = period.Id,
                    Title = j.Title.Trim(),
                    InternshipType = jobType,
                    Major = j.Major.Trim(),
                    Description = j.Description.Trim(),
                    Requirements = j.Requirements.Trim(),
                    Location = j.Location.Trim(),
                    WorkMode = workMode,
                    Allowance = string.IsNullOrWhiteSpace(j.Allowance) ? "Thỏa thuận" : j.Allowance.Trim(),
                    Quota = Math.Clamp(j.Quota, 1, 20),
                    Deadline = period.RegisterEnd,
                    Status = JobPostStatus.Open,
                    ApprovedAt = DateTime.UtcNow
                };
                db.JobPosts.Add(entity);
                existingJobsByKey[jobKey] = entity;
                changedJobs = true;
            }
            if (changedJobs)
                await db.SaveChangesAsync(ct);
        }

        await EnsureCompanyRecruiterAccountsAsync(ct);
        await SeedAcademicWorkflowAsync(ttcsPeriod, tttnPeriod, ct);
    }

    /// <summary>Bảo đảm 100% doanh nghiệp trong DB đều có ít nhất 1 tài khoản HR để đăng nhập quản lý tin & ứng viên (mật khẩu mặc định: Hr@12345).</summary>
    private async Task EnsureCompanyRecruiterAccountsAsync(CancellationToken ct)
    {
        var staleUsers = await db.Users
            .Include(u => u.CompanyMember)
            .ThenInclude(m => m!.Company)
            .Where(u => u.Role == Role.CompanyMember && (u.FullName.Contains("vietnamworks") || u.FullName.Contains("topdev")))
            .ToListAsync(ct);
        if (staleUsers.Count > 0)
        {
            foreach (var u in staleUsers)
            {
                if (u.CompanyMember?.Company is { } co)
                    u.FullName = $"HR · {co.Name.Trim()}";
            }
            await db.SaveChangesAsync(ct);
        }

        var companiesWithoutAccount = await db.Companies
            .Where(c => !db.CompanyMembers.Any(m => m.CompanyId == c.Id))
            .OrderBy(c => c.TaxCode)
            .ToListAsync(ct);
        if (companiesWithoutAccount.Count == 0)
            return;

        var existingEmails = (await db.Users.Select(u => u.Email).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingUsernames = (await db.Users.Select(u => u.Username).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Hash đúng 1 lần cho cả lô ~215 tài khoản mới (PBKDF2 100k vòng)
        var defaultHrHash = hasher.Hash("Hr@12345");

        foreach (var company in companiesWithoutAccount)
        {
            var email = company.ContactEmail?.Trim().ToLowerInvariant() ?? string.Empty;
            var isValidEmail = email.Length is >= 5 and <= 100 && email.Contains('@');
            if (!isValidEmail || existingEmails.Contains(email) || existingUsernames.Contains(email))
            {
                var taxSlug = new string(company.TaxCode.Trim().ToLowerInvariant()
                    .Where(char.IsLetterOrDigit).ToArray());
                if (string.IsNullOrEmpty(taxSlug))
                    taxSlug = company.Id.ToString("N")[..10];
                var baseLocal = $"hr.{taxSlug}";
                if (baseLocal.Length > 75) baseLocal = baseLocal[..75];
                email = $"{baseLocal}@dthu-partner.vn";
                var suffix = 2;
                while (existingEmails.Contains(email) || existingUsernames.Contains(email))
                {
                    email = $"{baseLocal}-{suffix++}@dthu-partner.vn";
                }
                company.ContactEmail = email;
            }

            existingEmails.Add(email);
            existingUsernames.Add(email);

            var rep = company.RepresentativeName?.Trim() ?? string.Empty;
            var isGenericRep = string.IsNullOrWhiteSpace(rep)
                || rep.Equals("Bộ phận Tuyển dụng Nhân sự", StringComparison.OrdinalIgnoreCase)
                || rep.Equals("Global University Recruiting", StringComparison.OrdinalIgnoreCase)
                || rep.Equals("Bộ phận Tuyển dụng", StringComparison.OrdinalIgnoreCase);
            var fullName = isGenericRep ? $"HR · {company.Name.Trim()}" : rep;
            if (fullName.Length > 200) fullName = fullName[..200];

            var hrUser = new User
            {
                Email = email,
                Username = email,
                FullName = fullName,
                Role = Role.CompanyMember,
                PasswordHash = defaultHrHash,
                Status = UserStatus.Active
            };
            db.Users.Add(hrUser);
            db.CompanyMembers.Add(new CompanyMember
            {
                User = hrUser,
                CompanyId = company.Id,
                MemberRole = CompanyMemberRole.Admin,
                Position = "Trưởng bộ phận Tuyển dụng"
            });
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task SeedAcademicWorkflowAsync(InternshipPeriod? ttcsPeriod, InternshipPeriod? tttnPeriod, CancellationToken ct)
    {
        var admin = await db.Users.FirstOrDefaultAsync(u => u.Username == "admin", ct);
        if (admin is not null && !await db.FormTemplates.AnyAsync(ct))
        {
            db.FormTemplates.AddRange(
                new FormTemplate { Title = "Phiếu đăng ký Thực tập công sở (TTCS)", Category = "Đăng ký thực tập", Description = "Mẫu đơn đăng ký tham gia học phần TTCS dành cho sinh viên tích lũy từ 70 tín chỉ.", FileUrl = "/tin-tuc", UploadedByUserId = admin.Id },
                new FormTemplate { Title = "Phiếu đăng ký Thực tập tốt nghiệp (TTTN)", Category = "Đăng ký thực tập", Description = "Mẫu đơn đăng ký thực tập tốt nghiệp đối với sinh viên đạt TTCS và tích lũy tối thiểu 110 tín chỉ.", FileUrl = "/tin-tuc", UploadedByUserId = admin.Id },
                new FormTemplate { Title = "Sổ nhật ký thực tập theo tuần", Category = "Theo dõi tiến độ", Description = "Biểu mẫu ghi nhận công việc tuần, kết quả đạt được, khó khăn và kế hoạch tuần kế tiếp.", FileUrl = "/tin-tuc", UploadedByUserId = admin.Id },
                new FormTemplate { Title = "Mẫu đề cương & báo cáo tổng kết thực tập", Category = "Báo cáo học thuật", Description = "Quy chuẩn trình bày đề cương chi tiết và báo cáo tổng kết cuối kỳ Trường ĐH Đồng Tháp.", FileUrl = "/tin-tuc", UploadedByUserId = admin.Id },
                new FormTemplate { Title = "Phiếu đánh giá thực tập sinh (Doanh nghiệp & GVHD)", Category = "Đánh giá Rubric", Description = "Rubric chấm điểm thái độ, kỹ năng chuyên môn và kết quả thực tập từ doanh nghiệp và giảng viên.", FileUrl = "/tin-tuc", UploadedByUserId = admin.Id }
            );
            await db.SaveChangesAsync(ct);
        }

        if (await db.Internships.AnyAsync(ct))
            return;

        var primaryPeriod = tttnPeriod ?? ttcsPeriod ?? await db.Periods.FirstOrDefaultAsync(ct);
        var officePeriod = ttcsPeriod ?? primaryPeriod;
        if (primaryPeriod is null || officePeriod is null)
            return;

        var students = await db.Students.Include(s => s.User).ToDictionaryAsync(s => s.User.Username.ToLowerInvariant(), ct);
        var lecturers = await db.Lecturers.Include(l => l.User).ToDictionaryAsync(l => l.User.Username.ToLowerInvariant(), ct);
        var fpt = await db.Companies.FirstOrDefaultAsync(c => c.TaxCode == "0102100740", ct);
        var vnpt = await db.Companies.FirstOrDefaultAsync(c => c.TaxCode == "0106869738", ct);
        var vng = await db.Companies.FirstOrDefaultAsync(c => c.TaxCode == "0303490096", ct);
        var tma = await db.Companies.FirstOrDefaultAsync(c => c.TaxCode == "0301451822", ct);

        if (!students.TryGetValue("sv001", out var sv1)
            || !students.TryGetValue("sv002", out var sv2)
            || !students.TryGetValue("sv003", out var sv3)
            || !lecturers.TryGetValue("gv001", out var gv1)
            || !lecturers.TryGetValue("gv003", out var gv3)
            || fpt is null || vnpt is null || vng is null)
        {
            return;
        }

        lecturers.TryGetValue("gv006", out var gv6);
        gv6 ??= gv3;
        var now = DateTime.UtcNow;

        var fptPost = await db.JobPosts.FirstOrDefaultAsync(j => j.CompanyId == fpt.Id, ct);
        var vnptPost = await db.JobPosts.FirstOrDefaultAsync(j => j.CompanyId == vnpt.Id, ct);
        var vngPost = await db.JobPosts.FirstOrDefaultAsync(j => j.CompanyId == vng.Id, ct);
        var tmaPost = tma is not null ? await db.JobPosts.FirstOrDefaultAsync(j => j.CompanyId == tma.Id, ct) : null;

        var fptMember = await db.CompanyMembers.FirstOrDefaultAsync(m => m.CompanyId == fpt.Id, ct);
        var app1 = fptPost is null ? null : new JobApplication
        {
            JobPostId = fptPost.Id, StudentId = sv1.UserId, CvUrl = "/api/files/cv-sv001.pdf",
            CoverLetter = "Em đã tích lũy 118 tín chỉ và hoàn thành TTCS, mong muốn tham gia đội ngũ .NET/React tại FPT Software.",
            Status = ApplicationStatus.Accepted, OfferedAt = now.AddDays(-50), OfferExpiresAt = now.AddDays(-47), RespondedAt = now.AddDays(-49)
        };
        var app2 = vnptPost is null ? null : new JobApplication
        {
            JobPostId = vnptPost.Id, StudentId = sv2.UserId, CvUrl = "/api/files/cv-sv002.pdf",
            CoverLetter = "Em mong muốn thực tập phát triển ứng dụng Web và cơ sở dữ liệu phục vụ chuyển đổi số tại Đồng Tháp.",
            Status = ApplicationStatus.Accepted, OfferedAt = now.AddDays(-24), OfferExpiresAt = now.AddDays(-21), RespondedAt = now.AddDays(-23)
        };
        var app3 = vngPost is null ? null : new JobApplication
        {
            JobPostId = vngPost.Id, StudentId = sv3.UserId, CvUrl = "/api/files/cv-sv003.pdf",
            CoverLetter = "Em có kinh nghiệm TypeScript/React qua đồ án học phần và mong muốn thực tập công sở tại VNG.",
            Status = ApplicationStatus.Accepted, OfferedAt = now.AddDays(-18), OfferExpiresAt = now.AddDays(-15), RespondedAt = now.AddDays(-17)
        };
        if (app1 is not null) { db.Applications.Add(app1); fptPost!.AcceptedCount += 1; }
        if (app2 is not null) { db.Applications.Add(app2); vnptPost!.AcceptedCount += 1; }
        if (app3 is not null) { db.Applications.Add(app3); vngPost!.AcceptedCount += 1; }

        if (students.TryGetValue("sv004", out var sv4) && tmaPost is not null)
        {
            db.Applications.Add(new JobApplication
            {
                JobPostId = tmaPost.Id, StudentId = sv4.UserId, CvUrl = "/api/files/cv-sv004.pdf",
                CoverLetter = "Em mong muốn ứng tuyển vị trí Automation QA tại TMA Solutions cho kỳ thực tập công sở.",
                Status = ApplicationStatus.Sent
            });
        }
        await db.SaveChangesAsync(ct);

        // 1. SV001: Hồ sơ TTTN đã hoàn thành & công bố điểm (Passed)
        var intern1 = new InternshipEntity
        {
            PeriodId = primaryPeriod.Id, StudentId = sv1.UserId, CompanyId = fpt.Id, ApplicationId = app1?.Id,
            LecturerId = gv1.UserId, ReviewerId = gv3.UserId, MentorUserId = fptMember?.UserId,
            Source = InternshipSource.SystemOffer, Status = InternshipStatus.Passed,
            CompanyName = fpt.Name, CompanyTaxCode = fpt.TaxCode, WorkAddress = fpt.Address,
            PositionTitle = fptPost?.Title ?? "Thực tập sinh Lập trình .NET / React",
            MentorName = fpt.RepresentativeName, MentorEmail = fpt.ContactEmail, MentorPhone = fpt.ContactPhone,
            StartDate = now.AddDays(-45), EndDate = now.AddDays(-3),
            CompanyScore = 9.0m, ProcessScore = null, ReportScore = 8.9m, ReviewerScore = 8.7m, FinalScore = 8.9m,
            IsScorePublished = true, ScorePublishedAt = now.AddDays(-1), IsScoreLocked = true
        };

        // 2. SV002: Hồ sơ TTTN đang thực tập tại Đồng Tháp (Active)
        var intern2 = new InternshipEntity
        {
            PeriodId = primaryPeriod.Id, StudentId = sv2.UserId, CompanyId = vnpt.Id, ApplicationId = app2?.Id,
            LecturerId = gv3.UserId, ReviewerId = gv6.UserId,
            Source = InternshipSource.SystemOffer, Status = InternshipStatus.Active,
            CompanyName = vnpt.Name, CompanyTaxCode = vnpt.TaxCode, WorkAddress = vnpt.Address,
            PositionTitle = vnptPost?.Title ?? "Thực tập sinh Phát triển Web & CSDL",
            MentorName = vnpt.RepresentativeName, MentorEmail = vnpt.ContactEmail, MentorPhone = vnpt.ContactPhone,
            StartDate = now.AddDays(-22), EndDate = now.AddDays(62)
        };

        // 3. SV003: Hồ sơ TTCS đang thực tập tại VNG (Active)
        var intern3 = new InternshipEntity
        {
            PeriodId = officePeriod.Id, StudentId = sv3.UserId, CompanyId = vng.Id, ApplicationId = app3?.Id,
            LecturerId = gv6.UserId,
            Source = InternshipSource.SystemOffer, Status = InternshipStatus.Active,
            CompanyName = vng.Name, CompanyTaxCode = vng.TaxCode, WorkAddress = vng.Address,
            PositionTitle = vngPost?.Title ?? "Thực tập sinh Frontend TypeScript / React",
            MentorName = vng.RepresentativeName, MentorEmail = vng.ContactEmail, MentorPhone = vng.ContactPhone,
            StartDate = now.AddDays(-16), EndDate = now.AddDays(40)
        };

        db.Internships.AddRange(intern1, intern2, intern3);
        await db.SaveChangesAsync(ct);

        for (int w = 1; w <= 6; w++)
        {
            db.WeeklyLogs.Add(new WeeklyLog
            {
                InternshipId = intern1.Id, WeekNo = w,
                TasksDone = $"Tuần {w}: Triển khai module API & giao diện React theo sprint doanh nghiệp.",
                Results = $"Hoàn thành 100% task tuần {w}, vượt qua code review từ mentor.",
                NextWeekPlan = w < 6 ? $"Tiếp tục tối ưu hiệu năng và kiểm thử tuần {w + 1}." : "Tổng hợp số liệu hoàn thiện báo cáo.",
                SubmittedAt = now.AddDays(-42 + w * 6), IsLate = false, Status = WeeklyLogStatus.Approved,
                MentorConfirmed = true, MentorConfirmedAt = now.AddDays(-41 + w * 6), MentorNote = "Sinh viên chủ động, hoàn thành tốt.",
                LecturerComment = "Tiến độ đạt yêu cầu.", LecturerReviewedAt = now.AddDays(-40 + w * 6)
            });
        }
        for (int w = 1; w <= 4; w++)
        {
            db.WeeklyLogs.Add(new WeeklyLog
            {
                InternshipId = intern2.Id, WeekNo = w,
                TasksDone = $"Tuần {w}: Xây dựng biểu mẫu và truy vấn dữ liệu trên hệ thống hành chính công VNPT-IT.",
                Results = $"Hoàn tất chức năng tuần {w} và đồng bộ Git.",
                NextWeekPlan = $"Phối hợp mentor kiểm thử tích hợp tuần {w + 1}.",
                SubmittedAt = now.AddDays(-20 + w * 5), IsLate = false, Status = WeeklyLogStatus.Approved,
                MentorConfirmed = true, MentorConfirmedAt = now.AddDays(-19 + w * 5),
                LecturerComment = "Báo cáo tuần rõ ràng.", LecturerReviewedAt = now.AddDays(-18 + w * 5)
            });
        }
        for (int w = 1; w <= 3; w++)
        {
            var isLate = w == 3;
            db.WeeklyLogs.Add(new WeeklyLog
            {
                InternshipId = intern3.Id, WeekNo = w,
                TasksDone = $"Tuần {w}: Phát triển component giao diện TypeScript và tối ưu state frontend.",
                Results = $"Hoàn thành giao diện sprint tuần {w}.",
                NextWeekPlan = "Bổ sung unit test cho màn hình mới.",
                SubmittedAt = now.AddDays(-15 + w * 5), IsLate = isLate,
                Status = isLate ? WeeklyLogStatus.Late : WeeklyLogStatus.Approved,
                MentorConfirmed = !isLate,
                LecturerComment = isLate ? null : "Đúng tiến độ.", LecturerReviewedAt = isLate ? null : now.AddDays(-13 + w * 5)
            });
        }

        const string sampleSha = "a1b2c3d4e5f60718293a4b5c6d7e8f90123456789abcdef0123456789abcdef0";
        db.Reports.AddRange(
            new ReportSubmission { InternshipId = intern1.Id, Type = ReportType.Proposal, FileUrl = "/api/files/sv001-proposal.pdf", FileName = "DeCuong_TTTN_SV001.pdf", FileSizeBytes = 412800, FileSha256 = sampleSha, Version = 1, Status = ReportStatus.Locked, Feedback = "Đề cương đạt chuẩn Khoa CNTT.", ReviewedByUserId = gv1.UserId, ReviewedAt = now.AddDays(-38), IsLocked = true },
            new ReportSubmission { InternshipId = intern1.Id, Type = ReportType.FinalReport, FileUrl = "/api/files/sv001-final.pdf", FileName = "BaoCao_TTTN_SV001.pdf", FileSizeBytes = 2480120, FileSha256 = sampleSha, Version = 1, Status = ReportStatus.Locked, Feedback = "Báo cáo đầy đủ số liệu và minh chứng sản phẩm.", ReviewedByUserId = gv1.UserId, ReviewedAt = now.AddDays(-4), IsLocked = true },
            new ReportSubmission { InternshipId = intern2.Id, Type = ReportType.Proposal, FileUrl = "/api/files/sv002-proposal.pdf", FileName = "DeCuong_TTTN_SV002.pdf", FileSizeBytes = 389400, FileSha256 = sampleSha, Version = 1, Status = ReportStatus.Approved, Feedback = "Đồng ý hướng đề tài chuyển đổi số.", ReviewedByUserId = gv3.UserId, ReviewedAt = now.AddDays(-14), IsLocked = false }
        );

        const string companyCriteria = "[{\"name\":\"Chuyên cần, kỷ luật\",\"weight\":20,\"score\":9},{\"name\":\"Thái độ, tinh thần học hỏi\",\"weight\":20,\"score\":9},{\"name\":\"Kiến thức, kỹ năng chuyên môn\",\"weight\":30,\"score\":9},{\"name\":\"Kết quả công việc\",\"weight\":20,\"score\":9},{\"name\":\"Giao tiếp, làm việc nhóm\",\"weight\":10,\"score\":9}]";
        const string reportCriteria = "[{\"name\":\"Hiểu biết về đơn vị và công việc\",\"weight\":20,\"score\":9},{\"name\":\"Nội dung chuyên môn, giải quyết vấn đề\",\"weight\":40,\"score\":9},{\"name\":\"Hình thức trình bày, đúng mẫu\",\"weight\":20,\"score\":8.5},{\"name\":\"Bài học rút ra, đề xuất\",\"weight\":20,\"score\":9}]";
        const string reviewerCriteria = "[{\"name\":\"Hiểu biết về đơn vị và công việc\",\"weight\":20,\"score\":8.5},{\"name\":\"Nội dung chuyên môn, giải quyết vấn đề\",\"weight\":40,\"score\":9},{\"name\":\"Hình thức trình bày, đúng mẫu\",\"weight\":20,\"score\":8.5},{\"name\":\"Bài học rút ra, đề xuất\",\"weight\":20,\"score\":8.5}]";
        db.Evaluations.AddRange(
            new Evaluation { InternshipId = intern1.Id, EvaluatorId = fptMember?.UserId ?? admin?.Id ?? gv1.UserId, EvaluatorRole = EvaluatorRole.Company, CriteriaJson = companyCriteria, Score = 9.0m, Comment = "Sinh viên tiếp thu nhanh, đáp ứng tốt tiến độ dự án.", IsDraft = false, IsLocked = true, SubmittedAt = now.AddDays(-3) },
            new Evaluation { InternshipId = intern1.Id, EvaluatorId = gv1.UserId, EvaluatorRole = EvaluatorRole.LecturerReport, CriteriaJson = reportCriteria, Score = 8.9m, Comment = "Nộp nhật ký đầy đủ và bảo vệ báo cáo mạch lạc.", IsDraft = false, IsLocked = true, SubmittedAt = now.AddDays(-2) },
            new Evaluation { InternshipId = intern1.Id, EvaluatorId = gv3.UserId, EvaluatorRole = EvaluatorRole.Reviewer, CriteriaJson = reviewerCriteria, Score = 8.7m, Comment = "Sản phẩm demo chạy ổn định, kiến trúc rõ ràng.", IsDraft = false, IsLocked = true, SubmittedAt = now.AddDays(-2) }
        );

        db.Meetings.AddRange(
            new Meeting { InternshipId = intern1.Id, LecturerId = gv1.UserId, ScheduledAt = now.AddDays(-10), LocationOrLink = "Google Meet · Khoa CN&KT", Agenda = "Rà soát chương 3 báo cáo thực tập tốt nghiệp và sản phẩm demo", Minutes = "Sinh viên đã hoàn thiện luồng nghiệp vụ chính, thống nhất bổ sung phần kiểm thử hiệu năng trước ngày nộp bản cuối." },
            new Meeting { InternshipId = intern2.Id, LecturerId = gv3.UserId, ScheduledAt = now.AddDays(-7), LocationOrLink = "Phòng B2.04 · ĐH Đồng Tháp", Agenda = "Duyệt đề cương và thống nhất lịch nộp nhật ký tuần", Minutes = "Đã thông qua đề cương thực tập tại VNPT Đồng Tháp." },
            new Meeting { InternshipId = intern3.Id, LecturerId = gv6.UserId, ScheduledAt = now.AddDays(3), LocationOrLink = "https://meet.google.com/dthu-intern", Agenda = "Kiểm tra tiến độ tuần 3 và nhắc nộp nhật ký đúng hạn", Minutes = null }
        );

        db.CompanyFeedbacks.Add(new CompanyFeedback
        {
            InternshipId = intern1.Id, StudentId = sv1.UserId, CompanyId = fpt.Id, Rating = 5,
            Comment = "Môi trường chuyên nghiệp, mentor hướng dẫn tận tình quy trình phát triển phần mềm thực tế."
        });

        db.Notifications.AddRange(
            new Notification { UserId = sv2.UserId, Title = "Đề cương đã được phê duyệt", Message = "GVHD ThS. Lê Minh Thư đã duyệt đề cương thực tập của bạn.", Type = "ReportReviewed", ReferenceId = intern2.Id.ToString(), Channel = NotificationChannel.Web },
            new Notification { UserId = gv1.UserId, Title = "Hồ sơ TTTN đã chốt điểm", Message = "Điểm tổng kết của sinh viên Nguyễn Văn An (8.9) đã được công bố.", Type = "EvaluationPublished", ReferenceId = intern1.Id.ToString(), Channel = NotificationChannel.Web }
        );
        if (admin is not null)
        {
            db.Notifications.Add(new Notification
            {
                UserId = admin.Id, Title = "Đồng bộ dữ liệu cổng thông tin & tuyển dụng",
                Message = "Hệ thống đã đồng bộ đầy đủ tin tuyển dụng 40 ngành đào tạo và quy trình thực tập HK1 (2026–2027).",
                Type = "System", Channel = NotificationChannel.Web
            });
        }

        await db.SaveChangesAsync(ct);
    }

    private User User(string email, string username, string name, Role role, string password) => new()
    {
        Email = email,
        Username = username,
        FullName = name,
        Role = role,
        PasswordHash = hasher.Hash(password)
    };

    private static CrawledPortalSeedPayload LoadCrawledPortalSeed() =>
        LoadJsonSeed(".PortalSeed.dthu_portal_seed.json", new CrawledPortalSeedPayload([], []));

    private static CrawledJobsSeedPayload LoadCrawledJobsSeed() =>
        LoadJsonSeed(".PortalSeed.dthu_jobs_seed.json", new CrawledJobsSeedPayload([], []));

    private static T LoadJsonSeed<T>(string resourceSuffix, T fallback)
    {
        var assembly = typeof(DbSeeder).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith(resourceSuffix, StringComparison.OrdinalIgnoreCase));
        if (resourceName is null)
            return fallback;

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
            return fallback;

        var parsed = System.Text.Json.JsonSerializer.Deserialize<T>(
            stream,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return parsed ?? fallback;
    }

    private sealed record CrawledPortalSeedPayload(
        IReadOnlyList<CrawledNewsSeed> News,
        IReadOnlyList<CrawledGallerySeed> Gallery);

    private sealed record CrawledNewsSeed(
        string Title,
        string Category,
        string Summary,
        string Content,
        string? ImageUrl,
        DateTime PublishedAt,
        bool IsFeatured,
        string AuthorName);

    private sealed record CrawledGallerySeed(
        string Title,
        string Category,
        string Caption,
        string ImageUrl,
        string? TakenAt);

    private sealed record CrawledJobsSeedPayload(
        IReadOnlyList<CrawledCompanySeed> Companies,
        IReadOnlyList<CrawledJobSeed> Jobs);

    private sealed record CrawledCompanySeed(
        string TaxCode,
        string Name,
        string Address,
        string Industry,
        string? Website,
        string Description,
        string? LogoUrl,
        string RepresentativeName,
        string ContactEmail,
        string ContactPhone);

    private sealed record CrawledJobSeed(
        string CompanyTaxCode,
        string Title,
        string InternshipType,
        string Major,
        string Description,
        string Requirements,
        string Location,
        string WorkMode,
        string Allowance,
        int Quota);
}
