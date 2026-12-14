using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Microsoft.EntityFrameworkCore;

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

        if (!await db.PortalNews.AnyAsync(ct))
        {
            db.PortalNews.AddRange(
                new PortalNews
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
                new PortalNews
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
                new PortalNews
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
                new PortalNews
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
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.GalleryPhotos.AnyAsync(ct))
        {
            db.GalleryPhotos.AddRange(
                new GalleryPhoto { Title = "Sinh viên DThU bảo vệ báo cáo thực tập tốt nghiệp", Category = "Sinh viên thực tập", Caption = "Buổi báo cáo kết quả thực tập trước hội đồng giảng viên và đại diện doanh nghiệp.", ImageUrl = "/images/dthu/dthu-09.png", TakenAt = "11/2026", SortOrder = 1 },
                new GalleryPhoto { Title = "Không khí hội thảo kết nối doanh nghiệp công nghệ", Category = "Hội thảo & Doanh nghiệp", Caption = "Đại diện doanh nghiệp đối tác chia sẻ cơ hội tuyển dụng thực tập sinh tại DThU.", ImageUrl = "/images/dthu/dthu-10.png", TakenAt = "11/2026", SortOrder = 2 },
                new GalleryPhoto { Title = "Hoạt động đào tạo và định hướng nghề nghiệp", Category = "Hoạt động khoa", Caption = "Sinh viên Khoa Công nghệ và Kỹ thuật tham gia chuyên đề kỹ năng thực chiến.", ImageUrl = "/images/dthu/dthu-11.png", TakenAt = "10/2026", SortOrder = 3 },
                new GalleryPhoto { Title = "Khuôn viên xanh Trường Đại học Đồng Tháp", Category = "Khuôn viên DThU", Caption = "Không gian học tập và nghiên cứu tại cơ sở chính TP. Cao Lãnh.", ImageUrl = "/images/dthu/dthu-12.png", TakenAt = "10/2026", SortOrder = 4 },
                new GalleryPhoto { Title = "Lễ ký kết hợp tác đào tạo & tiếp nhận thực tập", Category = "Hội thảo & Doanh nghiệp", Caption = "Mở rộng mạng lưới doanh nghiệp tiếp nhận sinh viên thực tập có lương.", ImageUrl = "/images/dthu/dthu-13.png", TakenAt = "10/2026", SortOrder = 5 },
                new GalleryPhoto { Title = "Sinh viên thực tập tại phòng lab công nghệ", Category = "Sinh viên thực tập", Caption = "Thực hành phát triển sản phẩm phần mềm theo quy trình Agile/Scrum.", ImageUrl = "/images/dthu/dthu-16.jpg", TakenAt = "09/2026", SortOrder = 6 },
                new GalleryPhoto { Title = "Trao chứng nhận hoàn thành kỳ thực tập", Category = "Sinh viên thực tập", Caption = "Ghi nhận nỗ lực của sinh viên trong suốt 8–12 tuần thực tập tại đơn vị.", ImageUrl = "/images/dthu/dthu-17.jpg", TakenAt = "09/2026", SortOrder = 7 },
                new GalleryPhoto { Title = "Giao lưu sinh viên và mentor doanh nghiệp", Category = "Hoạt động khoa", Caption = "Kết nối trực tiếp giữa giảng viên hướng dẫn, mentor và sinh viên thực tập.", ImageUrl = "/images/dthu/dthu-18.jpg", TakenAt = "09/2026", SortOrder = 8 }
            );
            await db.SaveChangesAsync(ct);
        }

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
    }

    private User User(string email, string username, string name, Role role, string password) => new()
    {
        Email = email,
        Username = username,
        FullName = name,
        Role = role,
        PasswordHash = hasher.Hash(password)
    };
}
