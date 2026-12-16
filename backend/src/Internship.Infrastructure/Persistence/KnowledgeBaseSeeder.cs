using Internship.Application.Services.Rag;
using Internship.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Internship.Infrastructure.Persistence;

/// <summary>
/// Kho tri thức chuẩn (36 tài liệu chuyên sâu: 26 tài liệu cốt lõi + 10 tài liệu Markdown nhúng) cho RAG Chatbot —
/// bao phủ đầy đủ Quy chế, Sinh viên, Giảng viên, Nhà tuyển dụng / Mentor, Báo cáo nâng cao & bảo vệ phản biện,
/// Định hướng & mạng lưới doanh nghiệp đối tác, Kỹ năng chuyên ngành, Phỏng vấn, Phúc khảo/Bảo lưu,
/// Từ điển viết tắt, Biểu mẫu đề cương/Email/Offer 72h và Quy trình vận hành RAG cho Giáo vụ.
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

        // 17. Hướng dẫn viết Báo cáo Thực tập nâng cao & Slide bảo vệ phản biện
        yield return new KbDocument
        {
            Title = "Hướng dẫn viết Báo cáo Thực tập nâng cao & Chuẩn bị Slide bảo vệ phản biện",
            Category = "Hướng dẫn",
            VisibilityRoles = "Guest,Student,Lecturer,Admin",
            FileName = "Huong_dan_Bao_cao_Nang_cao_Phan_bien.md",
            Summary = "Cấu trúc 4 chương chuẩn ĐH Đồng Tháp, cách viết đánh giá định lượng, ẩn danh NDA, thiết kế slide 12–15 trang và chiến thuật bảo vệ phản biện.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(12),
            Content = """
                # 1. Cấu trúc chuẩn Báo cáo Thực tập nâng cao (4 chương)
                Báo cáo tổng kết nộp dạng PDF (≤ 20 MB) gồm phần mở đầu (Nhận xét doanh nghiệp, Lời cảm ơn, Mục lục, Danh mục hình/bảng) và 4 chương trọng tâm: Chương 1 Tổng quan đơn vị tiếp nhận và bài toán thực tế; Chương 2 Cơ sở lý thuyết, công cụ và quy trình nghiệp vụ áp dụng; Chương 3 Phân tích, thiết kế và triển khai công việc/sản phẩm (kèm sơ đồ kiến trúc, lược đồ dữ liệu, màn hình minh họa hoặc quy trình thực tế); Chương 4 Kiểm thử, kết quả đạt được (đo lường định lượng), hạn chế và hướng phát triển.

                # 2. Cách viết sâu, thuyết phục và tuân thủ NDA
                Không sao chép giới thiệu chung chung từ website; hãy mô tả rõ vai trò cá nhân, số lượng module/tính năng/nghiệp vụ đã thực hiện, lỗi thực tế đã xử lý và số liệu trước–sau khi tối ưu (ví dụ: giảm thời gian truy vấn, tăng độ phủ kiểm thử, số lượng hồ sơ xử lý). Tuyệt đối ẩn danh hoặc che mờ mật khẩu, API key, thông tin khách hàng và dữ liệu tài chính nội bộ theo cam kết NDA với doanh nghiệp.

                # 3. Chuẩn bị Slide bảo vệ phản biện TTTN (12–15 slide)
                Thời lượng trình bày khoảng 7–10 phút: Slide 1–2 Bối cảnh doanh nghiệp & mục tiêu đề tài; Slide 3–4 Kiến trúc/quy trình & công nghệ sử dụng; Slide 5–10 Kết quả chính và minh họa demo sản phẩm (ưu tiên sơ đồ, bảng so sánh, ảnh chụp thực tế thay vì chữ dài); Slide 11–12 Đánh giá định lượng, bài học kinh nghiệm và hướng mở rộng.

                # 4. Chiến thuật trả lời câu hỏi Hội đồng Phản biện
                Với TTTN, GVPB chấm 40% điểm tổng kết dựa trên tính thực tiễn (40%), báo cáo/trình bày (30%) và trả lời phản biện (30%). Khi được hỏi, hãy lắng nghe hết ý, nhắc lại trọng tâm câu hỏi, giải thích lý do lựa chọn giải pháp kỹ thuật (trade-off), chỉ rõ phần mình trực tiếp làm và trung thực ghi nhận nếu chưa có dữ liệu đo kiểm.
                """
        };

        // 18. Cẩm nang chọn Doanh nghiệp Thực tập & Định hướng Nghề nghiệp
        yield return new KbDocument
        {
            Title = "Cẩm nang chọn Doanh nghiệp Thực tập & Định hướng Nghề nghiệp theo Chuyên ngành",
            Category = "Hướng dẫn",
            VisibilityRoles = "Guest,Student,Admin",
            FileName = "Cam_nang_Chon_Doanh_nghiep_Thuc_tap.md",
            Summary = "Tiêu chí chọn doanh nghiệp phù hợp năng lực, so sánh công ty Product vs Outsourcing, thực tập tại Đồng Tháp hay TP.HCM/Remote và định hướng 7 nhóm ngành.",
            UpdatedByName = "Ban Hỗ trợ Sinh viên",
            CreatedAt = at.AddDays(12),
            Content = """
                # 1. Năm tiêu chí chọn nơi thực tập phù hợp
                Sinh viên nên cân nhắc: (1) Đúng chuyên ngành và công nghệ muốn theo đuổi; (2) Có Mentor hướng dẫn trực tiếp và lộ trình công việc rõ ràng; (3) Hình thức làm việc (Onsite tại Đồng Tháp/TP.HCM, Hybrid hoặc Remote); (4) Mức phụ cấp và cơ hội tuyển dụng chính thức sau thực tập; (5) Điều kiện xác thực pháp nhân (MST hợp lệ để hệ thống ghi nhận).

                # 2. Chọn công ty Product, Outsourcing hay Doanh nghiệp Địa phương
                Công ty Product (VNG, MoMo, Grab, Shopee, Stripe, GitLab...) giúp đào sâu một sản phẩm quy mô lớn, chú trọng hiệu năng và trải nghiệm người dùng. Công ty Outsourcing/Giải pháp toàn cầu (FPT Software, TMA, KMS, NashTech, Axon Active, Bosch...) mạnh về quy trình Agile/Scrum, chuẩn code doanh nghiệp, tiếng Anh và đa dạng dự án. Doanh nghiệp tại Đồng Tháp/ĐBSCL (VNPT Đồng Tháp, Tín Tiến, Vietcombank, BIDV, Vĩnh Hoàn, Lộc Trời, Cụm trường Sư phạm) thuận tiện di chuyển, chi phí sinh hoạt thấp và cơ hội gắn bó lâu dài tại địa phương.

                # 3. Định hướng doanh nghiệp theo nhóm ngành đào tạo
                Khối CNTT & KHMT: ưu tiên FPT Software, Viettel, VNPT-IT, VNG, TMA, KMS, NashTech, Axon Active, Tín Tiến hoặc các chương trình toàn cầu (Microsoft, Google, AWS, NVIDIA, Cloudflare, GitLab). Khối Điện - Điện tử & AIoT: Bosch, Intel, Samsung R&D, Qualcomm, Sony, Tesla, AMD. Khối Tài chính - Kế toán - Kinh tế: Vietcombank, BIDV, Deloitte, MoMo, SAP Labs, Salesforce, Stripe, Shopify. Khối Logistics - Nông nghiệp - Thực phẩm - Du lịch - Sư phạm: Grab, Uber, TSMC, Lộc Trời, Vĩnh Hoàn, Saigontourist, Airbnb và Cụm trường Thực hành Sư phạm ĐH Đồng Tháp.
                """
        };

        // 19. Mạng lưới Doanh nghiệp Đối tác Tiêu biểu & Chương trình Thực tập Nổi bật
        yield return new KbDocument
        {
            Title = "Mạng lưới Doanh nghiệp Đối tác Tiêu biểu & Chương trình Thực tập Nổi bật",
            Category = "Hướng dẫn",
            VisibilityRoles = "Guest,Student,Admin",
            FileName = "Mang_luoi_Doanh_nghiep_Doi_tac.md",
            Summary = "Tổng quan các doanh nghiệp đối tác đã xác thực MST tại Đồng Tháp, TP.HCM, Cần Thơ và tập đoàn công nghệ toàn cầu cùng mức phụ cấp tham khảo.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(13),
            Content = """
                # 1. Đối tác trọng điểm tại Đồng Tháp & ĐBSCL
                Hệ thống kết nối các đơn vị uy tín ngay tại Đồng Tháp và Cần Thơ gồm: VNPT-IT Đồng Tháp (phát triển Web & CSDL, phụ cấp ~3,5 triệu/tháng), Công ty TNHH Công nghệ Tín Tiến Đồng Tháp (Web & hỗ trợ hệ thống), FPT Software Cần Thơ (.NET/React Hybrid, ~5 triệu/tháng), Vietcombank & BIDV Chi nhánh Đồng Tháp (Tài chính - Kế toán - Ngân hàng), Tập đoàn Lộc Trời (Nông nghiệp công nghệ cao), Công ty CP Vĩnh Hoàn (Công nghệ thực phẩm & QC), và Cụm Trường Thực hành Sư phạm ĐH Đồng Tháp.

                # 2. Doanh nghiệp Công nghệ & Tài chính lớn tại Việt Nam
                Nhóm doanh nghiệp tuyển dụng thường xuyên tại TP.HCM và Hybrid/Remote: VNG Corporation (Frontend React/TypeScript, ~7 triệu), KMS Technology (Fullstack JS/.NET, ~6 triệu), NashTech Rookies (.NET & Cloud, ~6,5 triệu), TMA Solutions (Automation QA, ~4 triệu), Viettel Solutions (An ninh mạng & Cloud, ~4,5 triệu), Bosch Global Software (Embedded/AIoT, ~8 triệu), MoMo (Fintech BA, ~7,5 triệu), Grab Vietnam (Logistics & Vận hành, ~8 triệu), Axon Active (Agile Fullstack & Tiếng Anh, Remote), Deloitte Việt Nam (Kiểm toán, ~6 triệu), Saigontourist, Shopee và TikTok Vietnam.

                # 3. Chương trình Thực tập Tập đoàn Công nghệ Toàn cầu (Remote/Hybrid)
                Sinh viên có năng lực chuyên môn và tiếng Anh tốt có thể ứng tuyển các tin đối tác quốc tế trên hệ thống: Microsoft Explore (.NET & Azure), Google STEP, NVIDIA AI Research & CUDA, AWS Cloud Solutions Architect, Meta Frontend React (Remote), OpenAI Prompt/LLM, Anthropic AI Safety, Intel Semiconductor Test, Samsung R&D Android/Vi mạch, SAP Labs ERP, Stripe Fintech API, Cloudflare Edge Security, Atlassian DevOps và GitLab DevSecOps.
                """
        };

        // 20. Lộ trình Kỹ năng Thực tập CNTT theo Chuyên nhánh
        yield return new KbDocument
        {
            Title = "Lộ trình Kỹ năng Thực tập CNTT theo Chuyên nhánh (Backend, Frontend, Mobile, AI, QA, DevOps)",
            Category = "Hướng dẫn",
            VisibilityRoles = "Guest,Student,Admin",
            FileName = "Lo_trinh_Ky_nang_CNTT.md",
            Summary = "Chuẩn bị tech stack, đồ án GitHub và kiến thức cốt lõi cho 6 hướng thực tập phổ biến trong ngành Công nghệ thông tin.",
            UpdatedByName = "Ban Hỗ trợ Sinh viên",
            CreatedAt = at.AddDays(13),
            Content = """
                # 1. Hướng Backend (.NET / Java / Node.js)
                Nắm chắc OOP, SOLID, RESTful API, xác thực JWT/RBAC, thiết kế CSDL quan hệ (SQL Server/PostgreSQL, index, transaction) và ORM (Entity Framework Core hoặc Spring Data). Đồ án mẫu nên có API hoàn chỉnh, phân trang, kiểm thử đơn vị và Docker Compose.

                # 2. Hướng Frontend & Mobile (React / TypeScript / React Native / iOS)
                Thành thạo HTML/CSS hiện đại, TypeScript, React Hooks, quản lý state, gọi API bất đồng bộ, xử lý lỗi form và tối ưu hiển thị responsive. Có 1–2 sản phẩm deploy trực tuyến (Vercel/Netlify) kèm mã nguồn sạch trên GitHub.

                # 3. Hướng AI / Data & An ninh mạng
                Trang bị Python, xử lý dữ liệu (Pandas/SQL), khái niệm Machine Learning/RAG/LLM, đánh giá độ chính xác mô hình; với An ninh mạng cần hiểu HTTP, OWASP Top 10, mã hóa SHA-256, chữ ký số và kiểm soát truy cập.

                # 4. Hướng QA Automation & DevOps
                Hiểu quy trình kiểm thử, viết test case biên/âm tính, tự động hóa bằng Playwright/Selenium/Postman; với DevOps cần nắm Linux cơ bản, Git workflow, Docker, CI/CD pipeline và theo dõi log hệ thống.
                """
        };

        // 21. Quy trình Phúc khảo điểm, Bảo lưu & Miễn giảm Thực tập
        yield return new KbDocument
        {
            Title = "Quy trình Phúc khảo điểm, Bảo lưu kết quả & Miễn giảm Thực tập",
            Category = "Quy chế",
            VisibilityRoles = "Student,Lecturer,Admin",
            FileName = "Quy_trinh_Phuc_khao_Bao_luu.md",
            Summary = "Điều kiện nộp đơn phúc khảo trong 7 ngày sau công bố điểm, xử lý chứng nhận Blockchain khi sửa điểm (BR-19) và thủ tục tạm hoãn/bảo lưu.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(14),
            Content = """
                # 1. Quy trình phúc khảo điểm thực tập
                Sinh viên có quyền gửi đề nghị phúc khảo trong vòng 7 ngày kể từ khi Giáo vụ công bố điểm đợt thực tập. Đơn phúc khảo cần nêu rõ thành phần điểm đề nghị rà soát (điểm doanh nghiệp, điểm quá trình, điểm báo cáo hoặc phản biện) và minh chứng kèm theo.

                # 2. Mở khóa điểm và xử lý chứng nhận Blockchain khi phúc khảo (BR-19)
                Giáo vụ phối hợp GVHD/GVPB kiểm tra lại phiếu chấm và bài báo cáo. Nếu có thay đổi điểm nhưng sinh viên đã được cấp chứng nhận số trên Polygon Amoy, Giáo vụ bắt buộc thu hồi chứng nhận cũ (`revoke`) trước khi mở khóa phiếu chấm để sửa điểm, sau đó công bố, khóa lại và cấp chứng nhận mới liên kết qua `replacedBy`.

                # 3. Tạm hoãn, bảo lưu và xét ngoại lệ tín chỉ
                Trường hợp sinh viên gặp vấn đề sức khỏe nghiêm trọng hoặc lý do bất khả kháng có xác nhận hợp lệ trong thời gian thực tập có thể làm đơn xin tạm hoãn để chuyển sang đợt kế tiếp. Trường hợp thiếu tối đa 1–3 tín chỉ do lịch học phần, sinh viên nộp đơn xét ngoại lệ để Giáo vụ Khoa phê duyệt và ghi nhật ký hệ thống.
                """
        };

        // 22. Hướng dẫn Tự liên hệ Doanh nghiệp & Soạn Hồ sơ Xin Thực tập ngoài hệ thống
        yield return new KbDocument
        {
            Title = "Hướng dẫn Tự liên hệ Doanh nghiệp & Soạn Hồ sơ Xin Thực tập ngoài hệ thống",
            Category = "Hướng dẫn",
            VisibilityRoles = "Guest,Student,Admin",
            FileName = "Huong_dan_Tu_lien_he_Doanh_nghiep.md",
            Summary = "Cách kiểm tra doanh nghiệp hợp lệ, mẫu email liên hệ HR/Mentor và yêu cầu chuẩn đối với Giấy tiếp nhận BM01.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(14),
            Content = """
                # 1. Kiểm tra điều kiện doanh nghiệp tự liên hệ
                Khi tự tìm nơi thực tập ngoài danh sách tin tuyển dụng công khai, sinh viên cần chọn doanh nghiệp/cơ quan có tư cách pháp nhân, mã số thuế (10 hoặc 13 số) hợp lệ và có công việc phù hợp với ngành đào tạo. Không nhận thực tập tại hộ kinh doanh không đúng chuyên môn hoặc nơi không có người hướng dẫn.

                # 2. Mẫu email gửi HR khi tự liên hệ
                Tiêu đề email rõ ràng: `[Ứng tuyển Thực tập sinh <Chuyên ngành>] <Họ tên> – Sinh viên ĐH Đồng Tháp`. Nội dung gồm 3 đoạn ngắn: (1) Giới thiệu bản thân, ngành học, thời gian thực tập dự kiến (6–8 tuần TTCS hoặc 10–15 tuần TTTN); (2) Tóm tắt 2–3 kỹ năng/đồ án nổi bật phù hợp với công ty; (3) Đính kèm CV PDF và mong muốn nhận giấy xác nhận tiếp nhận nếu đạt phỏng vấn.

                # 3. Hoàn thiện Giấy tiếp nhận thực tập (BM01)
                Sau khi được tiếp nhận, sinh viên xin chữ ký và con dấu xác nhận của doanh nghiệp trên Giấy tiếp nhận BM01 (ghi rõ tên công ty, MST, họ tên & email Mentor, thời gian thực tập), chụp/scan rõ nét dạng PDF/JPG/PNG (≤ 5 MB) và tải lên khi đăng ký hồ sơ trên Cổng Thực tập số.
                """
        };

        // 23. Kỹ năng Viết Nhật ký Thực tập Tuần Chuẩn & Làm việc với Mentor
        yield return new KbDocument
        {
            Title = "Kỹ năng Viết Nhật ký Thực tập Tuần Chuẩn & Cách Làm việc Hiệu quả với Mentor",
            Category = "Hướng dẫn",
            VisibilityRoles = "Student,Lecturer,CompanyMember,Admin",
            FileName = "Ky_nang_Nhat_ky_Va_Mentor.md",
            Summary = "Cách viết nhật ký tuần cụ thể có minh chứng để đạt ≥ 80% đúng hạn, và nguyên tắc trao đổi chuyên nghiệp với Mentor doanh nghiệp.",
            UpdatedByName = "Ban Hỗ trợ Sinh viên",
            CreatedAt = at.AddDays(15),
            Content = """
                # 1. Cấu trúc nhật ký tuần chất lượng (trước 23:59 Chủ nhật)
                Tránh viết chung chung như "Tìm hiểu tài liệu" hoặc "Fix bug". Hãy trình bày theo 4 mục rõ ràng: (1) Công việc cụ thể đã làm trong tuần kèm số giờ/đầu việc; (2) Kết quả định lượng đạt được (ví dụ: hoàn thành API đăng nhập, viết 5 unit test, kiểm tra 20 bộ hồ sơ); (3) Vướng mắc gặp phải và cách tự tìm hiểu; (4) Kế hoạch tuần tới. Đính kèm ảnh chụp hoặc PDF minh chứng khi cần.

                # 2. Quy tắc làm việc hiệu quả với Mentor
                Áp dụng "quy tắc 15–30 phút": trước khi hỏi Mentor, tự tra cứu log/tài liệu và ghi lại 2 hướng bạn đã thử. Khi hỏi, nêu ngắn gọn: mục tiêu đang làm, lỗi gặp phải và những gì đã thử. Chủ động xin phản hồi ngắn vào chiều thứ Sáu để Mentor dễ dàng xác nhận nhật ký tuần của bạn.

                # 3. Bảo vệ điều kiện ≥ 80% nhật ký nộp báo cáo
                Đặt lịch nhắc cố định vào 20:00 Chủ nhật hằng tuần để không bị trễ hạn. Thiếu từ 2 tuần trở lên sẽ kích hoạt cảnh báo chậm tiến độ gửi tới GVHD (BR-24); nếu không đạt 80% số tuần nhật ký, hệ thống sẽ khóa quyền nộp báo cáo cuối kỳ.
                """
        };

        // 24. Bộ Câu hỏi Phỏng vấn Thực tập Thường gặp & Gợi ý Trả lời
        yield return new KbDocument
        {
            Title = "Bộ Câu hỏi Phỏng vấn Thực tập Thường gặp & Gợi ý Trả lời Chuẩn",
            Category = "FAQ",
            VisibilityRoles = "Guest,Student,Admin",
            FileName = "Bo_Cau_hoi_Phong_van_Thuc_tap.md",
            Summary = "Tổng hợp câu hỏi phỏng vấn kỹ thuật nền tảng, câu hỏi hành vi theo mô hình STAR và câu hỏi ngược dành cho HR/Mentor.",
            UpdatedByName = "Ban Hỗ trợ Sinh viên",
            CreatedAt = at.AddDays(15),
            Content = """
                # 1. Nhóm câu hỏi kỹ thuật nền tảng hay gặp
                - OOP: phân biệt interface và abstract class, tính đa hình, đóng gói áp dụng trong đồ án của bạn như thế nào?
                - Cơ sở dữ liệu: phân biệt INNER JOIN vs LEFT JOIN, index giúp tăng tốc truy vấn ra sao, khi nào dùng transaction?
                - Web & API: vòng đời request HTTP, khác biệt GET/POST/PUT/PATCH, mã trạng thái 400/401/403/404/409/500, cơ chế JWT.
                - Git & Kiểm thử: giải thích pull request, xử lý conflict, cách viết unit test hoặc kiểm tra dữ liệu biên.

                # 2. Nhóm câu hỏi hành vi (trả lời theo mô hình STAR)
                Khi được hỏi về một lần gặp khó khăn trong đồ án nhóm hoặc trễ deadline, hãy trả lời theo 4 bước: Situation (Bối cảnh ngắn) → Task (Nhiệm vụ của bạn) → Action (Hành động cụ thể bạn đã làm để giải quyết) → Result (Kết quả đo lường được và bài học rút ra).

                # 3. Câu hỏi thông minh nên hỏi lại nhà tuyển dụng
                Cuối buổi phỏng vấn, hãy hỏi: "Trong 2 tháng đầu thực tập, em sẽ tham gia dự án hoặc mảng nghiệp vụ nào?", "Đội nhóm hiện có quy trình code review hay Mentor đồng hành ra sao?", "Tiêu chí đánh giá thực tập sinh đạt yêu cầu để có cơ hội tiếp tục gắn bó là gì?".
                """
        };

        // 25. Cẩm nang Giảng viên: Quản lý Rủi ro, Duyệt Đề cương & Phản biện Khách quan
        yield return new KbDocument
        {
            Title = "Cẩm nang Giảng viên: Quản lý Sinh viên Chậm tiến độ, Duyệt Đề cương & Phản biện",
            Category = "Hướng dẫn",
            VisibilityRoles = "Lecturer,Admin",
            FileName = "Cam_nang_Giang_vien_Nang_cao.md",
            Summary = "Checklist rà soát đề cương TTTN, xử lý cảnh báo BR-24, phát hiện báo cáo sơ sài/đạo văn và khung câu hỏi phản biện theo rubric 40%.",
            UpdatedByName = "Giáo vụ Khoa CNTT",
            CreatedAt = at.AddDays(16),
            Content = """
                # 1. Xử lý sớm cảnh báo chậm tiến độ (BR-24)
                Khi hệ thống cảnh báo sinh viên thiếu từ 2 nhật ký tuần quá hạn, GVHD nên gửi nhắc nhở trực tiếp qua chức năng Thông báo của hệ thống, kiểm tra xem sinh viên có vướng mắc tại doanh nghiệp hay không và phối hợp Mentor xác nhận tiến độ thực tế.

                # 2. Checklist duyệt Đề cương Thực tập Tốt nghiệp (TTTN)
                Trước khi phê duyệt đề cương, GVHD kiểm tra 4 điểm: (1) Đề tài phù hợp chuyên ngành và phạm vi 10–15 tuần; (2) Mục tiêu và sản phẩm đầu ra đo lường được; (3) Có kế hoạch công việc từng tuần; (4) Không vi phạm quy định bảo mật dữ liệu nội bộ của đơn vị tiếp nhận.

                # 3. Khung câu hỏi Phản biện độc lập (40% điểm TTTN)
                GVPB (phải khác GVHD) tập trung 3 nhóm câu hỏi: (1) Hiểu bản chất kiến trúc/quy trình đã nêu trong báo cáo; (2) Giải thích chi tiết phần công việc sinh viên trực tiếp thực hiện để loại trừ sao chép; (3) Tình huống mở rộng/xử lý ngoại lệ thực tế. Điểm thành phần giữ 2 chữ số thập phân, khóa ngay khi nộp.
                """
        };

        // 26. FAQ Toàn diện cho Sinh viên Thực tập
        yield return new KbDocument
        {
            Title = "FAQ Toàn diện cho Sinh viên Thực tập (Remote, Phụ cấp, Hủy đơn & Lên Chính thức)",
            Category = "FAQ",
            VisibilityRoles = "Guest,Student,Admin",
            FileName = "FAQ_Sinh_vien_Toan_dien.md",
            Summary = "Giải đáp về thực tập Remote/Hybrid, giới hạn 5 đơn ứng tuyển, chế độ phụ cấp, rút đơn trước Offer và chia sẻ chứng nhận Blockchain.",
            UpdatedByName = "Ban Hỗ trợ Sinh viên",
            CreatedAt = at.AddDays(16),
            Content = """
                # 1. Thực tập Remote hoặc Hybrid có được Khoa công nhận không?
                Có, miễn là doanh nghiệp đã được Giáo vụ xác thực MST (hoặc có Giấy tiếp nhận BM01 hợp lệ), có Mentor hướng dẫn và sinh viên nộp đủ nhật ký tuần (≥ 80%) cùng báo cáo cuối kỳ đúng quy định.

                # 2. Nếu lỡ nộp nhầm đơn hoặc đã nhận Offer khác thì sao?
                Trong một đợt, sinh viên được gửi tối đa 5 đơn ứng tuyển. Đơn đang ở trạng thái Mới nộp hoặc Đang xem xét có thể tự rút lại nếu chưa nhận Offer. Khi đã bấm Chấp nhận 1 Offer, hệ thống tự tạo hồ sơ thực tập và khóa nhận thêm Offer khác để đảm bảo công bằng chỉ tiêu.

                # 3. Làm sao tăng cơ hội được tuyển chính thức sau thực tập?
                Duy trì kỷ luật giờ giấc, hoàn thành đúng hạn các task Mentor giao, chủ động viết tài liệu/test sạch sẽ và tích cực tham gia review cùng nhóm. Sau khi hoàn tất học phần Đạt và nhận chứng nhận Blockchain, hãy gắn mã QR / link xác minh `/verify?recordId=...` vào CV và LinkedIn để nhà tuyển dụng kiểm chứng ngay.
                """
        };

        foreach (var doc in LoadMarkdownResources(at))
            yield return doc;
    }

    private static IEnumerable<KbDocument> LoadMarkdownResources(DateTime baseTime)
    {
        var assembly = typeof(KnowledgeBaseSeeder).Assembly;
        const string marker = ".Persistence.KbMarkdown.";
        var resourceNames = assembly.GetManifestResourceNames()
            .Where(name => name.Contains(marker, StringComparison.OrdinalIgnoreCase)
                        && name.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase);

        foreach (var resourceName in resourceNames)
        {
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is null) continue;
            using var reader = new System.IO.StreamReader(stream, System.Text.Encoding.UTF8);
            var raw = reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal).TrimStart('\uFEFF');

            if (!raw.StartsWith("---\n", StringComparison.Ordinal))
                continue;

            var endIdx = raw.IndexOf("\n---\n", 4, StringComparison.Ordinal);
            if (endIdx < 0)
                continue;

            var frontmatter = raw[4..endIdx];
            var body = raw[(endIdx + 5)..].Trim();
            if (string.IsNullOrWhiteSpace(body))
                continue;

            var meta = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in frontmatter.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var colon = line.IndexOf(':');
                if (colon <= 0) continue;
                var key = line[..colon].Trim();
                var val = line[(colon + 1)..].Trim();
                meta[key] = val;
            }

            if (!meta.TryGetValue("title", out var title) || string.IsNullOrWhiteSpace(title))
                continue;

            var category = meta.TryGetValue("category", out var cat) && !string.IsNullOrWhiteSpace(cat)
                ? cat
                : "Hướng dẫn";
            var rolesCsv = meta.TryGetValue("visibilityRoles", out var roles) && !string.IsNullOrWhiteSpace(roles)
                ? roles
                : All;
            var summary = meta.TryGetValue("summary", out var sum) ? sum : string.Empty;
            var updatedBy = meta.TryGetValue("updatedBy", out var upd) && !string.IsNullOrWhiteSpace(upd)
                ? upd
                : "Giáo vụ Khoa";

            var markerIdx = resourceName.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            var fileName = markerIdx >= 0 ? resourceName[(markerIdx + marker.Length)..] : resourceName;

            yield return new KbDocument
            {
                Title = title,
                Category = category,
                VisibilityRoles = KbVisibility.Normalize(rolesCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)),
                FileName = fileName,
                Summary = summary,
                UpdatedByName = updatedBy,
                CreatedAt = baseTime,
                Content = body
            };
        }
    }
}
