using Internship.Application.Services.Rag;
using Internship.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Internship.Infrastructure.Persistence;

/// <summary>
/// Kho tri thức chuẩn (16 tài liệu chuyên sâu) cho RAG Chatbot — bao phủ đầy đủ Quy chế, Sinh viên, Giảng viên,
/// Nhà tuyển dụng / Mentor (trọng tâm), Biểu mẫu, Rubric, Hợp tác NDA, Blockchain và Khắc phục sự cố.
/// Tự bổ sung các tài liệu mới chưa có theo Title (an toàn với DB cũ, không ghi đè tài liệu Giáo vụ đã sửa).
/// </summary>
public sealed class KnowledgeBaseSeeder(AppDbContext db, KnowledgeIndexer indexer)
{
    private const string All = "Guest,Student,Lecturer,CompanyMember,Admin";

    public async Task SeedAsync(CancellationToken ct = default)
    {
        var existingTitles = (await db.KbDocuments.AsNoTracking().Select(d => d.Title).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toAdd = Documents().Where(d => !existingTitles.Contains(d.Title)).ToList();
        if (toAdd.Count == 0) return;

        db.KbDocuments.AddRange(toAdd);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Đánh chỉ mục các tài liệu chưa có kb_chunks hoặc đổi mô hình embedding, đồng thời đồng bộ Qdrant.</summary>
    public Task<int> EnsureIndexedAsync(CancellationToken ct = default) => indexer.EnsureIndexedAsync(ct);

    private static IEnumerable<KbDocument> Documents()
    {
        var at = new DateTime(2026, 9, 1, 1, 0, 0, DateTimeKind.Utc);

        // 1. Quy chế chung
        yield return new KbDocument
        {
            Title = "Quy chế Thực tập Công sở & Thực tập Tốt nghiệp (Khoa CNTT)",
            Category = "Quy chế",
            VisibilityRoles = All,
            FileName = "Quy_che_Thuc_tap_DThU_2026.md",
            Summary = "Điều kiện tín chỉ, thời lượng thực tập, tỷ lệ nhật ký và công thức tính điểm chuẩn.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at,
            Content = """
                # Điều 1. Điều kiện đăng ký thực tập
                Thực tập công sở (TTCS) yêu cầu sinh viên tích lũy tối thiểu 70 tín chỉ. Thực tập tốt nghiệp (TTTN) yêu cầu tối thiểu 110 tín chỉ và đã đạt TTCS. Trường hợp đặc biệt do Giáo vụ Khoa xét duyệt ngoại lệ và ghi rõ lý do trên hệ thống.

                # Điều 2. Thời lượng thực tập
                TTCS kéo dài từ 6 đến 8 tuần. TTTN kéo dài từ 10 đến 15 tuần và bắt buộc nộp đề cương được giảng viên hướng dẫn (GVHD) duyệt trước khi bắt đầu.

                # Điều 3. Nhật ký và báo cáo
                Sinh viên nộp nhật ký tuần trước 23:59 Chủ nhật hằng tuần. Cần nộp tối thiểu 80% số tuần nhật ký mới được nộp báo cáo cuối kỳ. Báo cáo cuối nộp dạng PDF, dung lượng tối đa 20 MB.

                # Điều 4. Công thức tính điểm
                Điểm TTCS = 40% điểm doanh nghiệp + 20% điểm quá trình do GVHD chấm + 40% điểm báo cáo do GVHD chấm. Điểm TTTN = 30% điểm doanh nghiệp + 30% điểm báo cáo do GVHD chấm + 40% điểm phản biện do giảng viên phản biện (GVPB) chấm. Sinh viên đạt khi điểm tổng kết từ 5.0 trở lên và không có thành phần nào bằng 0. Điểm thành phần giữ 2 chữ số thập phân, điểm tổng kết làm tròn 1 chữ số theo quy tắc half-up.

                # Điều 5. Công bố và khóa điểm
                Giáo vụ công bố điểm theo đợt. Sau khi công bố, điểm bị khóa; muốn sửa phải mở khóa có lý do và hệ thống ghi nhật ký kiểm toán. Chứng nhận số chỉ được cấp khi sinh viên đạt, điểm đã công bố và đã khóa.
                """
        };

        // 2. Hướng dẫn Sinh viên
        yield return new KbDocument
        {
            Title = "Hướng dẫn đăng ký thực tập, nộp nhật ký & báo cáo cuối",
            Category = "Hướng dẫn",
            VisibilityRoles = "Guest,Student,Admin",
            FileName = "Huong_dan_Sinh_vien_Thuc_tap.md",
            Summary = "Quy trình 3 nguồn tiếp nhận, hạn nộp nhật ký Chủ nhật 23:59 và điều kiện nộp báo cáo.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(4),
            Content = """
                # 1. Ba cách có nơi thực tập
                Sinh viên có thể có nơi thực tập qua 3 cách: ứng tuyển tin tuyển dụng trên hệ thống và xác nhận đề nghị (Offer) trong vòng 72 giờ; tự liên hệ doanh nghiệp và tải giấy tiếp nhận (PDF/JPG/PNG, tối đa 5 MB); hoặc đề nghị Khoa phân công.

                # 2. Ứng tuyển
                Mỗi sinh viên được gửi tối đa 5 đơn ứng tuyển trong một đợt. CV định dạng PDF hoặc DOCX, tối đa 5 MB. Khi nhận Offer, sinh viên cần chấp nhận hoặc từ chối trước thời hạn 72 giờ hiển thị trên hệ thống, quá hạn Offer tự hết hiệu lực.

                # 3. Nhật ký tuần
                Nhật ký tuần nộp trước 23:59 Chủ nhật hằng tuần, nộp sau hạn sẽ bị đánh dấu trễ. Mentor doanh nghiệp xác nhận và GVHD duyệt nhật ký.

                # 4. Báo cáo cuối kỳ
                Cần đạt tối thiểu 80% số tuần nhật ký mới được nộp báo cáo cuối kỳ (PDF tối đa 20 MB). Báo cáo có thể nộp lại nhiều phiên bản trước hạn; GVHD chấm trên phiên bản mới nhất.

                # 5. Đổi hoặc hủy nơi thực tập
                Chỉ được xin đổi nơi thực tập trong 2 tuần đầu. Yêu cầu đổi/hủy cần GVHD đồng ý rồi Giáo vụ phê duyệt.
                """
        };

        // 3. Hướng dẫn Giảng viên
        yield return new KbDocument
        {
            Title = "Hướng dẫn Giảng viên hướng dẫn & Phản biện",
            Category = "Hướng dẫn",
            VisibilityRoles = "Lecturer,Admin",
            FileName = "Huong_dan_Giang_vien_Cham_diem.md",
            Summary = "Quy trình duyệt đề cương, cảnh báo chậm tiến độ ≥ 2 tuần và rubric chấm điểm.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(5),
            Content = """
                # 1. Phân công
                Mỗi GVHD hướng dẫn tối đa 15 sinh viên mỗi đợt; GVPB phản biện tối đa 15 sinh viên mỗi đợt và GVPB phải khác GVHD của sinh viên đó.

                # 2. Theo dõi tiến độ
                Hệ thống cảnh báo chậm tiến độ khi sinh viên thiếu từ 2 nhật ký tuần đã quá hạn (BR-24). Giảng viên có thể gửi thông báo nhắc nhở tới toàn bộ sinh viên mình hướng dẫn.

                # 3. Chấm điểm
                GVHD chấm điểm quá trình và điểm báo cáo theo rubric; GVPB chấm điểm phản biện với TTTN. Điểm thành phần giữ 2 chữ số thập phân. Phiếu chấm sau khi nộp sẽ khóa, muốn sửa phải đề nghị Giáo vụ mở khóa.

                # 4. Duyệt đề cương
                Với TTTN, GVHD duyệt đề cương trước khi sinh viên bắt đầu thực tập; có thể yêu cầu chỉnh sửa kèm nhận xét.
                """
        };

        // 4. Hướng dẫn Doanh nghiệp đăng ký & phân quyền
        yield return new KbDocument
        {
            Title = "Hướng dẫn Doanh nghiệp đăng tin, phỏng vấn & đánh giá",
            Category = "Hướng dẫn",
            VisibilityRoles = "Guest,CompanyMember,Admin",
            FileName = "Huong_dan_Doanh_nghiep_NTD.md",
            Summary = "Xác thực MST, phân quyền HR/Mentor, gửi đề nghị 72h và phiếu đánh giá cuối kỳ.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(6),
            Content = """
                # 1. Đăng ký tài khoản doanh nghiệp
                Doanh nghiệp đăng ký tài khoản bằng mã số thuế 10 hoặc 13 số và chờ Giáo vụ xác thực trong vòng 1–2 ngày làm việc trước khi đăng tin.

                # 2. Phân quyền thành viên HR và Mentor
                Tài khoản quản trị doanh nghiệp (Company Admin) có thể mời HR (quản lý tin tuyển dụng, sàng lọc ứng viên, đặt lịch phỏng vấn, gửi Offer) và Mentor (xác nhận nhật ký tuần, hướng dẫn chuyên môn, chấm phiếu đánh giá cuối kỳ) bằng địa chỉ email.

                # 3. Tin tuyển dụng và thời hạn phản hồi Offer
                Tin tuyển dụng được Giáo vụ duyệt trước khi hiển thị công khai. Thời hạn phản hồi đề nghị nhận thực tập (Offer) là 72 giờ kể từ khi gửi; quá hạn Offer tự hết hiệu lực. Khi đủ chỉ tiêu, tin tự chuyển sang trạng thái đủ chỉ tiêu.

                # 4. Đánh giá cuối kỳ
                Phiếu đánh giá cuối kỳ mở trước ngày kết thúc thực tập 7 ngày. Mentor chấm theo tiêu chí trên hệ thống; điểm doanh nghiệp chiếm 40% (TTCS) hoặc 30% (TTTN).
                """
        };

        // 5. Quy trình tuyển dụng chuyên sâu cho Nhà tuyển dụng
        yield return new KbDocument
        {
            Title = "Quy trình đăng tin tuyển dụng, phỏng vấn & gửi Offer cho Nhà tuyển dụng",
            Category = "Hướng dẫn",
            VisibilityRoles = "CompanyMember,Admin",
            FileName = "Quy_trinh_Tuyen_dung_NTD.md",
            Summary = "Chi tiết tạo tin tuyển dụng, sao chép tin kỳ cũ, sàng lọc CV, phỏng vấn và quản lý chỉ tiêu (quota).",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(7),
            Content = """
                # 1. Tạo và gửi duyệt tin tuyển dụng
                HR hoặc Quản trị doanh nghiệp tạo tin tuyển dụng mới (hoặc sao chép từ tin đợt trước bằng nút Nhân bản) gắn với đợt thực tập đang mở. Tin cần ghi rõ vị trí, chuyên ngành, số lượng chỉ tiêu (quota), hình thức làm việc (Onsite/Hybrid/Remote), mức phụ cấp (nếu có), mô tả công việc, yêu cầu kỹ năng và hạn nhận hồ sơ. Sau khi bấm Gửi duyệt, Giáo vụ xét duyệt trước khi tin hiển thị trên cổng công khai.

                # 2. Tiếp nhận và sàng lọc ứng viên
                Khi sinh viên nộp đơn (CV định dạng PDF/DOCX), trạng thái đơn là Mới nộp (Sent). HR chuyển sang Đang xem xét (UnderReview), mời Phỏng vấn (Interview) kèm ngày giờ, địa điểm hoặc link họp trực tuyến và ghi chú chuẩn bị cho sinh viên.

                # 3. Gửi đề nghị nhận thực tập (Offer 72 giờ) và giữ suất
                Nếu ứng viên đạt phỏng vấn, HR gửi Offer trên hệ thống. Offer có hiệu lực đúng 72 giờ (3 ngày). Hệ thống áp dụng khóa lạc quan (BR-08) để đảm bảo không vượt quá chỉ tiêu khi nhiều sinh viên cùng xác nhận suất cuối cùng. Khi số sinh viên chấp nhận chạm chỉ tiêu, tin tự chuyển trạng thái Đủ chỉ tiêu (QuotaReached) và ngừng nhận đơn mới.

                # 4. Từ chối hoặc đóng tin sớm
                Khi từ chối ứng viên, HR nên nhập lý do ngắn gọn để sinh viên rút kinh nghiệm. Doanh nghiệp có thể đóng tin bất cứ lúc nào nếu đã đủ người từ nguồn ngoài.
                """
        };

        // 6. Cẩm nang Mentor doanh nghiệp
        yield return new KbDocument
        {
            Title = "Cẩm nang Mentor doanh nghiệp: Tiếp nhận, xác nhận nhật ký & đánh giá thực tập sinh",
            Category = "Hướng dẫn",
            VisibilityRoles = "CompanyMember,Admin",
            FileName = "Cam_nang_Mentor_Doanh_nghiep.md",
            Summary = "Hướng dẫn gán Mentor, theo dõi công việc hằng tuần, xác nhận nhật ký và chấm điểm cuối kỳ.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(7),
            Content = """
                # 1. Mời và gán Mentor cho thực tập sinh
                Quản trị doanh nghiệp vào mục Thành viên doanh nghiệp để mời tài khoản Mentor bằng email. Sau khi hồ sơ thực tập của sinh viên được Khoa phê duyệt, doanh nghiệp vào danh sách Thực tập sinh và gán Mentor phụ trách cho từng sinh viên. Một Mentor có thể phụ trách nhiều thực tập sinh tùy quy mô dự án.

                # 2. Xác nhận nhật ký thực tập hằng tuần
                Hằng tuần (trước 23:59 Chủ nhật), sinh viên nộp nhật ký gồm công việc đã làm, kết quả đạt được, khó khăn và kế hoạch tuần tới. Mentor đăng nhập mục Thực tập sinh, kiểm tra tính xác thực của nhật ký và bấm Xác nhận kèm nhận xét ngắn. Nhật ký được Mentor xác nhận là căn cứ quan trọng để giảng viên hướng dẫn đánh giá điểm quá trình.

                # 3. Phối hợp xử lý khi thực tập sinh vi phạm hoặc vắng mặt
                Nếu sinh viên nghỉ không phép nhiều buổi, chậm tiến độ hoặc vi phạm nội quy bảo mật của doanh nghiệp, Mentor ghi nhận vào nhận xét nhật ký và liên hệ ngay GVHD hoặc Giáo vụ Khoa để xử lý kịp thời.

                # 4. Chấm phiếu đánh giá cuối kỳ
                Cửa sổ đánh giá cuối kỳ tự động mở trước ngày kết thúc thực tập 7 ngày. Mentor chấm điểm theo thang 10 trên 4 nhóm tiêu chí (thái độ & kỷ luật, năng lực chuyên môn, hiệu quả công việc, kỹ năng phối hợp), có thể lưu nháp trước khi bấm Nộp chính thức. Sau khi nộp, phiếu tự khóa; nếu cần sửa phải liên hệ Giáo vụ mở khóa.
                """
        };

        // 7. Chính sách hợp tác doanh nghiệp & Bảo mật NDA
        yield return new KbDocument
        {
            Title = "Chính sách hợp tác doanh nghiệp, quyền lợi đối tác & bảo mật NDA",
            Category = "Quy chế",
            VisibilityRoles = "Guest,CompanyMember,Admin",
            FileName = "Chinh_sach_Hop_tac_Doanh_nghiep_NDA.md",
            Summary = "Quyền lợi đối tác tuyển dụng của Trường ĐH Đồng Tháp, cam kết bảo mật NDA và bảo vệ dữ liệu cá nhân.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(8),
            Content = """
                # 1. Quyền lợi của Doanh nghiệp đối tác
                Doanh nghiệp hợp tác tiếp nhận thực tập sinh với Trường Đại học Đồng Tháp được đăng tin tuyển dụng thực tập miễn phí trên Cổng Thực tập số, tiếp cận nguồn ứng viên năm 3 và năm 4 có xác thực tín chỉ từ nhà trường, tham gia hội thảo hướng nghiệp và đặt logo trên danh sách đối tác tiêu biểu.

                # 2. Cam kết bảo mật thông tin và NDA
                Doanh nghiệp có quyền yêu cầu sinh viên ký thỏa thuận bảo mật thông tin (NDA) trước khi cấp tài khoản truy cập mã nguồn, cơ sở dữ liệu hoặc tài liệu dự án nội bộ. Trong báo cáo thực tập nộp về Khoa, sinh viên phải che mờ (ẩn danh) dữ liệu khách hàng, thông tin tài chính và bí mật thương mại của doanh nghiệp; Mentor có quyền rà soát báo cáo trước khi sinh viên nộp.

                # 3. Bảo vệ dữ liệu cá nhân và quyền riêng tư CV
                Hệ thống chỉ chia sẻ CV của sinh viên cho doanh nghiệp khi sinh viên chủ động ứng tuyển và đồng ý chia sẻ dữ liệu (CvShareConsent). Doanh nghiệp cam kết chỉ sử dụng thông tin ứng viên cho mục đích tuyển dụng thực tập, không chuyển giao cho bên thứ ba.

                # 4. Xác minh nhanh chứng nhận ứng viên bằng Blockchain
                Khi tuyển dụng nhân sự chính thức sau này, doanh nghiệp có thể dùng trang Xác minh công khai (/xac-minh) để quét mã QR hoặc tải file chứng nhận thực tập nhằm kiểm tra tính xác thực trong 3 giây trên mạng Polygon Amoy mà không cần gọi điện xác nhận thủ công.
                """
        };

        // 8. FAQ chuyên sâu cho Nhà tuyển dụng
        yield return new KbDocument
        {
            Title = "FAQ Nhà tuyển dụng: Xử lý hủy Offer, đổi Mentor & mở khóa phiếu chấm",
            Category = "FAQ",
            VisibilityRoles = "CompanyMember,Admin",
            FileName = "FAQ_Nha_tuyen_dung.md",
            Summary = "Giải đáp các tình huống thực tế doanh nghiệp hay gặp: SV hủy Offer, quá hạn 72h, đổi Mentor, mở khóa phiếu đánh giá.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(8),
            Content = """
                # 1. Sinh viên từ chối hoặc quá hạn 72 giờ Offer thì chỉ tiêu có bị mất không?
                Không. Khi sinh viên từ chối Offer hoặc quá 72 giờ không phản hồi, Offer tự hết hiệu lực và suất chỉ tiêu (quota) vẫn giữ nguyên để HR gửi Offer cho ứng viên tiếp theo. Nếu doanh nghiệp phát hiện sai sót trước khi sinh viên xác nhận, HR có thể rút lại Offer kèm lý do.

                # 2. Doanh nghiệp có thể đổi Mentor giữa chừng không?
                Có. Quản trị doanh nghiệp hoặc HR chỉ cần vào danh sách Thực tập sinh và chọn gán lại Mentor mới cho sinh viên đó. Các nhật ký đã xác nhận trước đó vẫn được lưu nguyên lịch sử.

                # 3. Nộp nhầm điểm trên phiếu đánh giá cuối kỳ thì sửa thế nào?
                Phiếu đánh giá sau khi nộp sẽ bị khóa để đảm bảo tính minh bạch. Doanh nghiệp gửi yêu cầu kèm lý do tới Giáo vụ Khoa để mở khóa phiếu chấm (BR-15). Lưu ý: nếu sinh viên đã được cấp chứng nhận số trên Blockchain, Giáo vụ bắt buộc phải thu hồi chứng nhận cũ trước khi mở khóa sửa điểm (BR-19).

                # 4. Doanh nghiệp chưa nhận được email duyệt tài khoản MST?
                Thời gian xác thực mã số thuế thông thường là 1–2 ngày làm việc. Nếu quá thời hạn hoặc hồ sơ bị từ chối do sai MST/thiếu giấy phép kinh doanh, doanh nghiệp kiểm tra thông báo lý do hoặc liên hệ trực tiếp Văn phòng Khoa CNTT.

                # 5. Doanh nghiệp có cần trả phụ cấp cho thực tập sinh không?
                Nhà trường không bắt buộc doanh nghiệp trả phụ cấp, nhưng khuyến khích ghi rõ mức hỗ trợ (đi lại, ăn trưa hoặc phụ cấp dự án) ngay trên tin tuyển dụng để tăng sức hút ứng viên phù hợp.
                """
        };

        // 9. Bộ biểu mẫu chuẩn
        yield return new KbDocument
        {
            Title = "Bộ biểu mẫu chuẩn dành cho Sinh viên & Doanh nghiệp",
            Category = "Biểu mẫu",
            VisibilityRoles = All,
            FileName = "Bo_Bieu_mau_Thuc_tap_Chuan.md",
            Summary = "Danh mục 5 biểu mẫu bắt buộc: Giấy tiếp nhận, Đề cương TTTN, Nhật ký tuần, Báo cáo cuối và Phiếu đánh giá DN.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(8),
            Content = """
                # 1. BM01 — Giấy tiếp nhận thực tập (dành cho SV tự liên hệ)
                Áp dụng khi sinh viên tự tìm doanh nghiệp ngoài danh sách tin tuyển dụng của hệ thống. Giấy tiếp nhận cần có mộc tròn hoặc chữ ký xác nhận của đơn vị tiếp nhận, ghi rõ họ tên SV, MSSV, thời gian thực tập, vị trí và thông tin Mentor. Tải lên dạng PDF, JPG hoặc PNG dung lượng tối đa 5 MB.

                # 2. BM02 — Đề cương thực tập tốt nghiệp (bắt buộc cho TTTN)
                Trình bày mục tiêu, phạm vi đề tài/dự án tại doanh nghiệp, công nghệ sử dụng và kế hoạch tiến độ theo tuần. Nộp dạng PDF hoặc DOCX (≤ 20 MB) để GVHD phê duyệt trước khi bắt đầu.

                # 3. BM03 — Nhật ký thực tập tuần
                Điền trực tiếp trên hệ thống Thực tập số trước 23:59 Chủ nhật hằng tuần gồm 4 mục: công việc thực hiện, kết quả đạt được, khó khăn/vướng mắc và kế hoạch tuần sau; có thể đính kèm minh chứng ảnh/PDF (≤ 5 MB).

                # 4. BM04 — Báo cáo tổng kết thực tập cuối kỳ
                Định dạng chuẩn PDF (≤ 20 MB), gồm nhận xét của đơn vị thực tập, tổng quan doanh nghiệp, nội dung công việc/sản phẩm thực hiện và bài học kinh nghiệm. Chỉ mở nộp khi đã đạt tối thiểu 80% số tuần nhật ký.

                # 5. BM05 — Phiếu đánh giá của doanh nghiệp
                Mentor chấm trực tiếp trên hệ thống theo rubric điện tử; nếu doanh nghiệp có bản đánh giá giấy đóng dấu riêng có thể tải kèm bản scan (PDF/JPG/PNG ≤ 5 MB).
                """
        };

        // 10. Rubric & Tiêu chí chấm điểm chi tiết
        yield return new KbDocument
        {
            Title = "Tiêu chí & Rubric chấm điểm chi tiết (Doanh nghiệp, GVHD, GVPB)",
            Category = "Quy chế",
            VisibilityRoles = "Student,Lecturer,CompanyMember,Admin",
            FileName = "Rubric_Cham_diem_Chi_tiet.md",
            Summary = "Phân bổ trọng số từng tiêu chí chấm điểm của Mentor doanh nghiệp, Giảng viên hướng dẫn và Giảng viên phản biện.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(9),
            Content = """
                # 1. Rubric đánh giá của Doanh nghiệp (40% TTCS / 30% TTTN)
                Phiếu đánh giá doanh nghiệp gồm 4 tiêu chí thang điểm 10: (1) Ý thức kỷ luật, chuyên cần và tác phong công nghiệp (25%); (2) Năng lực chuyên môn và khả năng tiếp thu công nghệ mới (30%); (3) Chất lượng sản phẩm, tiến độ hoàn thành nhiệm vụ được giao (30%); (4) Kỹ năng giao tiếp, làm việc nhóm và tuân thủ bảo mật (15%).

                # 2. Rubric điểm quá trình của GVHD (20% TTCS)
                Dựa trên tỷ lệ và chất lượng nhật ký hằng tuần (đúng hạn, chi tiết, có xác nhận của Mentor), sự chủ động trao đổi với giảng viên trong các buổi gặp định kỳ và thái độ tiếp thu góp ý.

                # 3. Rubric điểm báo cáo của GVHD (40% TTCS / 30% TTTN)
                Đánh giá bố cục hình thức báo cáo đúng quy chuẩn (20%), mức độ phân tích bài toán và giải pháp kỹ thuật (40%), kết quả sản phẩm/minh chứng thực tế đạt được (40%).

                # 4. Rubric điểm phản biện của GVPB (40% TTTN)
                GVPB độc lập (khác GVHD) đánh giá tính thực tiễn và độ hoàn thiện của sản phẩm (40%), chất lượng báo cáo và khả năng trình bày thuyết phục (30%), khả năng trả lời câu hỏi phản biện chuyên sâu (30%).

                # 5. Quy tắc xếp loại và điểm liệt
                Sinh viên đạt học phần khi điểm tổng kết từ 5.0 trở lên (thang 10, làm tròn 1 chữ số thập phân half-up) và không có thành phần điểm nào bằng 0. Xếp loại: Xuất sắc (≥ 9.0), Giỏi (8.0–8.9), Khá (7.0–7.9), Trung bình (5.0–6.9), Không đạt (< 5.0).
                """
        };

        // 11. Hướng dẫn chuẩn bị CV & Phỏng vấn cho Sinh viên
        yield return new KbDocument
        {
            Title = "Hướng dẫn chuẩn bị CV, phỏng vấn & kỹ năng làm việc tại doanh nghiệp",
            Category = "Hướng dẫn",
            VisibilityRoles = "Guest,Student,Admin",
            FileName = "Cam_nang_CV_Phong_van_SV.md",
            Summary = "Kinh nghiệm viết CV chuẩn 1–2 trang, mẹo trả lời phỏng vấn kỹ thuật và tác phong khi đi thực tập.",
            UpdatedByName = "Ban Hỗ trợ Sinh viên",
            CreatedAt = at.AddDays(9),
            Content = """
                # 1. Chuẩn bị CV thực tập ấn tượng
                CV thực tập nên gói gọn trong 1–2 trang định dạng PDF (≤ 5 MB), nêu rõ thông tin liên hệ, GPA/tín chỉ nổi bật, 2–3 đồ án môn học hoặc dự án cá nhân kèm link GitHub/demo, kỹ năng lập trình và chứng chỉ ngoại ngữ. Tránh dùng font chữ khó đọc hoặc lỗi chính tả.

                # 2. Kinh nghiệm phỏng vấn với doanh nghiệp
                Trước buổi phỏng vấn, tìm hiểu sản phẩm và công nghệ của doanh nghiệp trong tin tuyển dụng. Chuẩn bị phần tự giới thiệu 2 phút, nắm chắc kiến thức nền tảng (cấu trúc dữ liệu, OOP, SQL, Git, HTTP/REST) và sẵn sàng giải thích vai trò của mình trong các đồ án đã làm.

                # 3. Tác phong trong tuần đầu đi thực tập
                Đi làm đúng giờ, chủ động làm quen Mentor và đội nhóm, ghi chép kỹ yêu cầu dự án, tuân thủ tuyệt đối quy định bảo mật dữ liệu (NDA) và cập nhật tiến độ hằng ngày để dễ dàng tổng hợp nhật ký cuối tuần.
                """
        };

        // 12. Quy định đổi nơi thực tập, tạm hoãn & xử lý kỷ luật
        yield return new KbDocument
        {
            Title = "Quy định về đổi nơi thực tập, tạm hoãn, hủy đăng ký & xử lý kỷ luật",
            Category = "Quy chế",
            VisibilityRoles = "Student,Lecturer,CompanyMember,Admin",
            FileName = "Quy_dinh_Doi_noi_Ky_luat.md",
            Summary = "Điều kiện xin đổi doanh nghiệp trong 2 tuần đầu, quy trình phê duyệt 2 cấp và các trường hợp hủy kết quả.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(9),
            Content = """
                # 1. Điều kiện xin đổi nơi thực tập
                Sinh viên chỉ được gửi yêu cầu đổi nơi thực tập trong vòng 2 tuần đầu kể từ ngày bắt đầu đợt (ví dụ: doanh nghiệp ngừng hoạt động, công việc không đúng chuyên ngành đào tạo, hoặc lý do bất khả kháng có minh chứng).

                # 2. Quy trình phê duyệt 2 cấp
                Sinh viên gửi yêu cầu đổi/hủy kèm lý do trên hệ thống → GVHD xem xét và đồng ý (cấp 1) → Giáo vụ Khoa phê duyệt cuối cùng (cấp 2). Sinh viên chỉ được chuyển sang đơn vị mới sau khi có phê duyệt của Giáo vụ và đã bàn giao công việc rõ ràng cho doanh nghiệp cũ.

                # 3. Các trường hợp bị đình chỉ hoặc đánh giá Không đạt
                Sinh viên bị hủy kết quả thực tập nếu gian lận giấy tiếp nhận, sao chép báo cáo, vi phạm thỏa thuận bảo mật NDA của doanh nghiệp, tự ý bỏ thực tập không phép quá 3 buổi hoặc nộp dưới 80% số tuần nhật ký mà không có lý do chính đáng.
                """
        };

        // 13. Hướng dẫn xác minh chứng nhận Blockchain
        yield return new KbDocument
        {
            Title = "Hướng dẫn xác minh chứng nhận số trên Blockchain",
            Category = "FAQ",
            VisibilityRoles = All,
            FileName = "FAQ_Xac_minh_Chung_nhan_Blockchain.md",
            Summary = "Cách quét mã QR hoặc tải file chứng nhận để kiểm tra mã băm SHA-256 trên Polygon Amoy.",
            UpdatedByName = "Nhóm Blockchain",
            CreatedAt = at.AddDays(9),
            Content = """
                # Chứng nhận số là gì?
                Mỗi chứng nhận thực tập đạt chuẩn được gắn mã định danh ngẫu nhiên (recordId dài 64 ký tự hex) và mã băm SHA-256 của file chứng nhận, ghi lên smart contract InternshipRegistry trên mạng Polygon Amoy Testnet (ChainId 80002). Không có thông tin cá nhân nào được ghi lên chuỗi (BR-18).

                # Cách xác minh chứng nhận QR và tải file gốc
                Bên thứ ba (nhà tuyển dụng, trường học) quét mã QR trên chứng nhận hoặc vào trang Xác minh chứng nhận (/xac-minh hoặc /verify?recordId=...), nhập mã chứng nhận hoặc tải file chứng nhận gốc (.json/.pdf). Hệ thống băm SHA-256 và đối chiếu trực tiếp với hợp đồng thông minh, trả về 1 trong 4 kết quả: Hợp lệ, Đã thu hồi, Không khớp (file bị chỉnh sửa dù chỉ 1 ký tự) hoặc Không tìm thấy.

                # Chứng nhận bị thu hồi khi nào?
                Khi dữ liệu đã ghi chuỗi cần sửa (ví dụ phúc khảo, mở khóa và sửa điểm), Giáo vụ bắt buộc thu hồi bản cũ và cấp bản mới liên kết qua trường thay thế (replacedBy). Trang xác minh sẽ báo bản cũ "Đã thu hồi" kèm lý do, còn bản mới báo "Hợp lệ".
                """
        };

        // 14. Quy trình Blockchain dành riêng cho Giáo vụ
        yield return new KbDocument
        {
            Title = "Quy trình cấp, thu hồi chứng nhận & quản lý ví ISSUER_ROLE",
            Category = "Quy chế",
            VisibilityRoles = "Admin",
            FileName = "Quy_trinh_Blockchain_Giao_vu.md",
            Summary = "Điều kiện cấp (BR-17), hàng đợi bất đồng bộ (BR-20), thu hồi & cấp lại (BR-19), quản lý khóa (BR-21).",
            UpdatedByName = "Nhóm Blockchain",
            CreatedAt = at.AddDays(10),
            Content = """
                # 1. Điều kiện cấp chứng nhận (BR-17)
                Chỉ cấp chứng nhận khi hồ sơ thực tập ở trạng thái Đạt, điểm đã công bố và đã khóa. Mỗi sinh viên chỉ có một chứng nhận hiệu lực cho mỗi kỳ thực tập.

                # 2. Quy trình cấp chứng nhận và xử lý hàng đợi (BR-20)
                Giáo vụ cấp đơn lẻ, chọn nhiều hoặc bấm "Cấp cả đợt" tại /app/chung-nhan. Hệ thống sinh file chứng nhận, tính SHA-256 và tạo bản ghi ở trạng thái Đang chờ (Queued). Tiến trình nền BlockchainWorker gửi giao dịch issue lên smart contract mỗi 15 giây; Giáo vụ có thể bấm "Xử lý hàng đợi" để chạy ngay. Trạng thái chuyển Queued → Sent → Confirmed; lỗi mạng hoặc gas chuyển sang Failed và có thể gửi lại. Trước khi gửi lại, hệ thống kiểm tra recordId đã tồn tại trên chuỗi để tránh ghi trùng.

                # 3. Thu hồi và cấp lại (BR-19)
                Không thể mở khóa sửa điểm khi hồ sơ còn chứng nhận hiệu lực (hệ thống chặn lỗi 409). Giáo vụ cần nhập lý do thu hồi (có thể tích chọn tự động xếp hàng cấp lại). Bản cũ được gọi revoke(recordId, replacedBy) trên chuỗi, bản mới liên kết qua replaced_by. Sinh viên nhận thông báo khi chứng nhận được cấp hoặc bị thu hồi.

                # 4. Quản lý ví ISSUER_ROLE (BR-21, AD-12)
                Backend giữ khóa ký trong biến môi trường hoặc dotnet user-secrets (khi triển khai thật dùng KMS/HSM), Giáo vụ không giữ private key. Ví quản trị (DEFAULT_ADMIN_ROLE) cấp hoặc thu hồi ISSUER_ROLE cho ví ký tại màn hình Quyền phát hành chứng nhận. Chỉ ví đang có ISSUER_ROLE mới gửi được giao dịch cấp/thu hồi chứng nhận.
                """
        };

        // 15. Lịch trình mẫu & các mốc thời gian
        yield return new KbDocument
        {
            Title = "Lịch trình mẫu & các mốc thời gian quan trọng trong học kỳ thực tập",
            Category = "Hướng dẫn",
            VisibilityRoles = All,
            FileName = "Lich_trinh_Moc_thoi_gian_Thuc_tap.md",
            Summary = "Tổng hợp trình tự 6 giai đoạn từ mở đợt, ứng tuyển, duyệt hồ sơ, thực tập, chấm điểm đến cấp chứng nhận số.",
            UpdatedByName = "Phòng Đào tạo",
            CreatedAt = at.AddDays(10),
            Content = """
                # Giai đoạn 1 — Mở đợt & Đăng tin tuyển dụng (Tuần 1–2)
                Giáo vụ mở đợt TTCS/TTTN, cấu hình số tín chỉ tối thiểu và các hạn nộp. Doanh nghiệp đã xác thực MST đăng tin tuyển dụng để sinh viên ứng tuyển.

                # Giai đoạn 2 — Đăng ký nguyện vọng, Phỏng vấn & Offer (Tuần 2–4)
                Sinh viên gửi tối đa 5 đơn ứng tuyển, phỏng vấn với doanh nghiệp và xác nhận Offer trong 72 giờ; hoặc nộp giấy tiếp nhận tự liên hệ / đăng ký để Khoa phân công.

                # Giai đoạn 3 — Duyệt hồ sơ & Phân công GVHD (Tuần 4–5)
                Giáo vụ duyệt hồ sơ thực tập và phân công GVHD (tối đa 15 SV/GVHD), đồng thời phân công GVPB cho đợt TTTN. Với TTTN, sinh viên nộp đề cương để GVHD phê duyệt.

                # Giai đoạn 4 — Thực tập & Nhật ký tuần (6–8 tuần TTCS / 10–15 tuần TTTN)
                Sinh viên đi thực tập, nộp nhật ký trước 23:59 Chủ nhật hằng tuần; Mentor xác nhận và GVHD theo dõi, cảnh báo nếu thiếu từ 2 tuần trở lên.

                # Giai đoạn 5 — Báo cáo cuối & Chấm điểm (2 tuần cuối)
                Trước ngày kết thúc 7 ngày, phiếu đánh giá doanh nghiệp tự mở cho Mentor chấm. Sinh viên đạt ≥ 80% nhật ký nộp báo cáo cuối PDF (≤ 20 MB); GVHD và GVPB hoàn tất chấm điểm trước hạn chấm của đợt.

                # Giai đoạn 6 — Công bố điểm & Cấp chứng nhận Blockchain (Sau hạn chấm)
                Giáo vụ tổng hợp, công bố và khóa điểm, sau đó cấp chứng nhận số ghi lên Polygon Amoy để sinh viên tải file và chia sẻ mã QR cho nhà tuyển dụng.
                """
        };

        // 16. Khắc phục sự cố thường gặp
        yield return new KbDocument
        {
            Title = "Hướng dẫn sử dụng Cổng Thực tập số & khắc phục sự cố thường gặp",
            Category = "FAQ",
            VisibilityRoles = All,
            FileName = "FAQ_Su_co_Thuong_gap.md",
            Summary = "Giải đáp lỗi tải file vượt dung lượng, quên mật khẩu, tài khoản bị khóa tạm thời 15 phút và liên hệ hỗ trợ.",
            UpdatedByName = "Tổ Chuyển đổi số",
            CreatedAt = at.AddDays(11),
            Content = """
                # 1. Không tải lên được file CV, giấy tiếp nhận hoặc báo cáo
                Kiểm tra đúng định dạng và dung lượng cho phép: CV chỉ nhận PDF/DOCX ≤ 5 MB; giấy tiếp nhận và phiếu đánh giá nhận PDF/JPG/PNG ≤ 5 MB; đề cương và báo cáo cuối nhận PDF/DOCX ≤ 20 MB. Nếu file PDF quá nặng, hãy nén giảm dung lượng hình ảnh trước khi tải lại.

                # 2. Tài khoản bị khóa tạm thời khi đăng nhập sai nhiều lần
                Để bảo mật, tài khoản sẽ tự động khóa tạm thời 15 phút nếu nhập sai mật khẩu quá 5 lần liên tiếp. Sau 15 phút có thể đăng nhập lại hoặc liên hệ Giáo vụ Khoa để hỗ trợ đặt lại mật khẩu.

                # 3. Trình duyệt không quét được mã QR trực tiếp bằng camera
                Một số trình duyệt máy tính chưa hỗ trợ API BarcodeDetector. Bạn có thể quét mã QR bằng camera điện thoại để mở thẳng link xác minh, hoặc nhập mã chứng nhận 64 ký tự hex và tải file chứng nhận lên trang /xac-minh.

                # 4. Kênh liên hệ hỗ trợ kỹ thuật và học vụ
                Mọi thắc mắc về học vụ, tín chỉ, mở khóa điểm hay xác thực doanh nghiệp vui lòng liên hệ Văn phòng Khoa Công nghệ thông tin – Trường Đại học Đồng Tháp trong giờ hành chính.
                """
        };
    }
}
