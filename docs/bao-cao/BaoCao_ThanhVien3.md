# Báo cáo kiểm thử BA-TV3 — Minh Chiến (TV4)

**Phân hệ doanh nghiệp, tin tuyển dụng, ứng tuyển và Offer 72 giờ**

Minh Chiến (TV4, GitHub `MingJien`) · 17/12/2026 · Nhánh `tv4-Chiến` · Mốc gốc `develop@b2a3620`

Phạm vi lấy từ [BA thành viên 3](../ba/BA_ThanhVien3.md) và [BA hệ thống](../../BA_He_thong_Quan_ly_Thuc_tap.md). Bản này kế thừa API, thực thể, phân quyền JWT, giao diện và quy trình thực tập của nhóm. Các kết quả dưới đây đo trên môi trường thử. Nhóm trưởng vẫn cần rà soát PR trước khi gộp.

## Đối chiếu hai tài liệu ban đầu

Nguồn gốc là `BTL_THUC_TAP_BASELINE_3_1_FINAL (1).docx` và `Phan_cong_va_ban_giao.docx`, phần TV4/M4. Hai file được đối chiếu theo từng nhóm nghiệp vụ. Phân công cập nhật giao Minh Chiến (TV4) thực hiện BA-TV3 trên hệ thống SQL Server chung.

| Yêu cầu ban đầu | Bản bàn giao BA-TV3 |
|---|---|
| F04/M4.1–M4.2, nộp CV, chống nộp trùng, xem đơn và xét tuyển | Chọn CV của sinh viên, kiểm tra đồng ý chia sẻ, lưu đường dẫn của bản đã nộp, chặn tải CV khi đơn kết thúc hoặc doanh nghiệp bị khóa. Giữ giới hạn 5 đơn đang xử lý và cho nộp lại sau khi rút theo BA-TV3. |
| F04/M4.3, chuyển trạng thái, lý do và lịch sử | Sinh viên và phía tuyển dụng của đúng doanh nghiệp xem lịch sử xử lý qua API bổ sung. Hệ thống ghi nộp, nộp lại, xem xét, phỏng vấn, đề nghị, nhận, từ chối, rút và hết hạn. Đơn cũ bắt đầu có lịch sử từ lần thao tác được ghi. |
| F06/M4.3–M4.4, nhận hoặc từ chối và hủy xác nhận | BA-TV3 dùng Offer 72 giờ và tạo hồ sơ thực tập `SystemOffer/Pending`. Hủy hoặc từ chối hồ sơ qua nghiệp vụ TV1 hoàn chỉ tiêu theo BR-22. Giới hạn chỉ tiêu chặn nhận quá suất theo BR-08. |
| Hợp đồng MySQL và mã trạng thái `CONFIRMED/DECLINED/CANCELLED` | Bản demo gốc được lưu tại commit `ae3b599`. Bản bàn giao dùng API, trạng thái và quy chế của BA-TV3. |

Đăng ký doanh nghiệp mới yêu cầu nộp giấy phép ở giao diện và API. Lịch sử tận dụng `AuditLogs`, kiểm tra quyền theo đơn và được lưu cùng giao dịch cập nhật. Khi nộp đơn, SQL Server giữ khóa đọc trên tin để thao tác đóng tin và nhận đơn thực hiện theo thứ tự giao dịch.

## 1. Phạm vi bàn giao

| Nhóm | Số API | Phần đã kiểm tra qua HTTP |
|---|---:|---|
| Đăng ký và doanh nghiệp | 9 | Đăng ký, danh sách lọc theo MST và trạng thái, xem chi tiết, đọc và cập nhật hồ sơ, liệt kê và thêm nhân sự, xét duyệt, khóa |
| Tin tuyển dụng | 11 | Tìm kiếm, chi tiết, tin của doanh nghiệp, tạo, sửa, nhân bản, gửi duyệt, đóng, hàng chờ, duyệt, từ chối |
| Ứng tuyển và thống kê | 8 | Nộp, đơn của sinh viên, rút, nhận, từ chối, danh sách ứng viên, quyết định của HR, bảng thống kê doanh nghiệp |
| **Tổng theo BA-TV3** | **28** | [Kịch bản HTTP và SQL Server](../../backend/tests/e2e/recruitment-tv3.mjs) dùng tài khoản thật của bộ dữ liệu mẫu, JWT và tệp thử |

Ngoài 28 API gốc, bản này có bốn API bổ sung.

- `POST /api/auth/company-review` và `POST /api/auth/resubmit-company` xác thực bằng email và mật khẩu của chủ hồ sơ. Cả hai dùng chung cơ chế khóa tạm khi sai mật khẩu và không cấp JWT. Vào [trang tra cứu](http://localhost:5174/tra-cuu-doanh-nghiep) từ trang đăng nhập hoặc đăng ký. Chủ hồ sơ bị từ chối xem lý do, chọn tệp thay thế và gửi lại. Tài khoản và MST giữ nguyên. Giáo vụ nhận thông báo, xét duyệt lại và thao tác được ghi vào nhật ký.
- `GET /api/job-posts/majors` trả các ngành từ toàn bộ tin đủ điều kiện hiển thị. Trang tìm kiếm dùng API để lọc, sắp xếp theo hạn nộp, số chỗ còn trống hoặc tên và phân trang 24 tin. URL giữ bộ lọc và số trang. Chi tiết và trang sửa lấy tin theo ID khi mở trực tiếp.
- `GET /api/applications/{id}/history` trả lịch sử theo quyền.

### Doanh nghiệp và tin tuyển dụng

- Đăng ký tài khoản đại diện bằng email, mật khẩu do người đăng ký đặt và MST 10 hoặc 13 chữ số. Tài khoản chờ Giáo vụ duyệt. Hồ sơ trùng MST hoặc email trả về lỗi xung đột.
- Giấy phép đi qua kho tệp chung. Trước khi đăng nhập, người đăng ký chỉ được tải lên loại `company`. Hệ thống kiểm tra kích thước, phần mở rộng và chữ ký đầu tệp PDF, JPG hoặc PNG, giới hạn 10 lượt mỗi phút theo IP. Kiểm tra này chưa bao gồm quét mã độc. Khi đăng ký, tệp được gắn với tài khoản đại diện.
- Giáo vụ kiểm tra tài liệu, xác thực hoặc từ chối, khóa kèm lý do và ghi nhật ký. Hồ sơ xem từ bên ngoài doanh nghiệp ẩn giấy phép và ghi chú nội bộ. Khóa doanh nghiệp đóng cả tin đang tuyển, tin chờ duyệt và tin đủ chỉ tiêu để tránh mở lại khi hoàn suất.
- Quản trị doanh nghiệp thêm tài khoản nội bộ. HR và quản trị doanh nghiệp xử lý tin và ứng viên trong đơn vị. Mentor dùng các chức năng hướng dẫn của TV1. Công khai chỉ hiển thị tin đang tuyển, còn hạn, còn suất của doanh nghiệp đã xác thực trong đợt mở.
- Sửa nội dung tin đang tuyển đưa tin về hàng chờ. Sửa tin bị từ chối đưa về nháp. Nhân bản chọn đợt mở còn hạn, cho phép chỉ định `periodId`, đặt lại số người đã nhận và thông tin duyệt. Tìm kiếm giữ tham số cũ `type` và nhận thêm `internshipType`, `companyId`.

### Ứng tuyển, Offer và liên thông

| Quy tắc | Cách kiểm chứng | Kết quả |
|---|---|---|
| BR-04 | Chặn gửi hoặc duyệt với doanh nghiệp chưa xác thực hay bị khóa. Khách mở tin nháp nhận 404 | Đạt |
| BR-05, BR-25 | Bốn trạng thái đang xử lý cùng tính vào giới hạn. Từ 4 đơn, nộp 2 đơn đồng thời | Một đơn thành công, một đơn nhận HTTP 409 |
| BR-06 | Một sinh viên có hai Offer, nhận hai đề nghị song song | Một hồ sơ `SystemOffer/Pending`, đề nghị còn lại thành `Withdrawn` |
| BR-07 | So sánh thời hạn trả về qua HTTP. Đồng hồ kiểm thử chạy đến đúng 72 giờ rồi quá hạn. Chạy dọn hạn lặp lại | Đúng hạn còn nhận được. Quá hạn chuyển `Expired`, phát một thông báo, giữ nguyên chỉ tiêu |
| BR-08 | Hai sinh viên cùng nhận tin chỉ có một suất trên SQL Server 2022 | Một HTTP 200, một HTTP 409. Tin `QuotaReached`, `AcceptedCount = 1` |
| BR-22 | Giáo vụ hủy hồ sơ đầu, sinh viên thứ hai nhận suất vừa hoàn, Giáo vụ từ chối hồ sơ thứ hai | Sau mỗi lần hoàn, tin còn hạn chuyển `Open` với `AcceptedCount = 0` |

Trong giao dịch SQL Server, khóa cập nhật trên dòng sinh viên tuần tự hóa các lần nộp và nhận Offer của cùng một người. `JobPost.RowVersion` kiểm soát cạnh tranh giữa các sinh viên. Trạng thái đơn cũng tham gia điều kiện cập nhật để tiến trình dọn hạn không ghi đè quyết định đã lưu. Việc nhận suất, rút các đơn khác, tạo hồ sơ và ghi thông báo cùng thành công hoặc cùng được hoàn tác.

Các quyết định triển khai để giữ tương thích với dữ liệu chung gồm những điểm sau.

- Giữ khóa duy nhất `(JobPostId, StudentId)`. Chỉ đơn đã rút mới được nộp lại. Khi nộp lại, hệ thống dùng cùng mã đơn, xóa lịch, lý do, thời hạn cũ và ghi sự kiện `Resubmitted`.
- Mặc định 5 đơn và 3 ngày. Quy chế của đợt do TV2 quản lý vẫn được ưu tiên khi có cấu hình riêng. Hạn nộp tin và hạn trả lời Offer được kiểm tra riêng. Tin hết hạn nhận hồ sơ vẫn cho phép trả lời đề nghị còn hạn khi đợt vẫn mở.
- CV phải thuộc sinh viên và đã đồng ý chia sẻ. Từ chối Offer lưu lý do và thông báo doanh nghiệp. Khi khách hàng cũ gọi API từ chối không kèm nội dung, hệ thống dùng lý do mặc định.
- TV1 vẫn sở hữu xử lý hồ sơ và hoàn suất. Hai kịch bản tích hợp cũ dùng CV có bản ghi trong kho tệp và tài khoản tuyển dụng đúng quyền. Giữ nguyên các bước kiểm tra của TV1.
- Dùng `Notifier` chung cho các sự kiện nộp đơn, lịch phỏng vấn, đề nghị, nhận suất và duyệt. Đã kiểm tra bản ghi thông báo. Chưa xác minh chuyển phát thư qua SMTP thật.

## 2. Kết quả kiểm thử cục bộ

| Hạng mục | Kết quả |
|---|---|
| .NET 10 Release | Build thành công, 0 lỗi và 0 cảnh báo |
| xUnit | 133/133 đạt, gồm 9 ca miền nghiệp vụ, 97 ca ứng dụng gốc và 27 ca [tuyển dụng mới](../../backend/tests/Internship.Application.UnitTests/Recruitment/RecruitmentTests.cs) |
| SQL Server 2022 Developer | Kiểm thử API thật qua HTTP, cả ba tình huống chạy đồng thời và hai đường hoàn chỉ tiêu đều đạt |
| TypeScript và Vite | `npm ci` và build thành công. Giữ nguyên hai tệp package của ứng dụng chung |
| oxlint | 0 lỗi, 80 cảnh báo. Cùng phiên bản oxlint trên mã gốc báo 82 cảnh báo |
| Chromium qua Playwright 1.66.0 | 1440 × 900 và 390 × 844 đều hoàn tất. Không có lỗi console, lỗi JavaScript, API ngoài dự kiến hoặc tràn chiều rộng toàn trang trong kịch bản |

[Kịch bản trình duyệt](../../frontend/tests/recruitment-tv3.mjs) kiểm tra đăng ký, từ chối, xem lý do, gửi lại giấy phép và duyệt doanh nghiệp. Sau đó, doanh nghiệp đăng tin, Giáo vụ duyệt, sinh viên tìm kiếm và nộp đơn. HR xét đơn, hẹn phỏng vấn và gửi Offer. Sinh viên xem lịch sử rồi nhận Offer. Giáo vụ hủy hồ sơ qua giao diện TV1 và kiểm tra tin mở lại. Sinh viên khác từ chối Offer có lý do. Cuối cùng Giáo vụ khóa doanh nghiệp, kiểm tra tin đóng và quyền truy cập trang ứng viên. Kịch bản còn kiểm tra tải lại trang sửa tin, gồm cả quyền lợi và đợt, cùng thao tác chuyển trang trên máy tính với 25 tin thật. xUnit kiểm tra tìm kiếm, sắp xếp và phân trang với 501 tin.

Từng vai trò đăng nhập bằng biểu mẫu thật. API hỗ trợ chuẩn bị CV, Offer thứ hai, các tin phục vụ kiểm tra phân trang và đối chiếu kết quả. Kích thước điện thoại được mô phỏng trên Chromium. Môi trường thử dùng kho tệp riêng, blockchain mô phỏng và CSDL thử tách biệt. Máy thử thiếu bộ nhớ khi các truy vấn tải trang chạy đồng thời, vì vậy chỉ CSDL thử được giới hạn mức song song và bộ nhớ cấp cho từng truy vấn đọc. Các thiết lập này không nằm trong mã nguồn hay cấu hình dùng chung. Kết quả không đo tải 500 người dùng của TV5.

## 3. Chạy lại trên môi trường thử

Cần .NET 10, Node.js 22 trở lên và SQL Server 2022 theo [hướng dẫn cài đặt chung](../../SETUP.md). Dùng cơ sở dữ liệu và kho tệp dành riêng cho kiểm thử. Các kịch bản tạo dữ liệu, thay CV của tài khoản mẫu, gửi và hủy hồ sơ. Mỗi lần chạy trọn bộ nên dùng một CSDL thử mới để bộ đếm đơn độc lập.

Chạy từ thư mục gốc bằng PowerShell sau khi đặt `ConnectionStrings__Default` cho CSDL thử. Chọn khóa JWT ngẫu nhiên dùng riêng cho lần chạy.

```powershell
dotnet test backend/Internship.slnx -c Release
$env:Seed__Enabled = 'true'
$env:Blockchain__UseSimulation = 'true'
$env:Jwt__Key = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
$env:Urls = 'http://127.0.0.1:5187'
dotnet run --no-launch-profile --project backend/src/Internship.Api
```

Mở cửa sổ thứ hai tại thư mục gốc sau khi API sẵn sàng.

```powershell
$env:TV3_API = 'http://127.0.0.1:5187/api'
node backend/tests/e2e/recruitment-tv3.mjs
$env:VITE_API_URL = $env:TV3_API
Set-Location frontend
npm ci
npx oxlint src
npm run build
npm run preview -- --host localhost --port 5174 --strictPort
```

Cửa sổ thứ ba chạy kiểm thử trình duyệt. Bộ kiểm thử có lockfile riêng trong `frontend/tests`.

```powershell
$env:TV3_API = 'http://127.0.0.1:5187/api'
Set-Location frontend/tests
npm ci
npx playwright install chromium
npm run test:tv3
```

## 4. Phạm vi tích hợp Git

PR từ `tv4-Chiến` nhắm vào `develop`. [CI chung](../../.github/workflows/ci.yml) kiểm tra backend, frontend, hợp đồng thông minh và tài liệu. Hai kịch bản HTTP và Playwright chạy riêng vì cần SQL Server đang hoạt động và tài khoản mẫu. Bản demo MySQL cũ được lưu trong lịch sử Git tại `38b9a9f`. Bản bàn giao dùng solution và lược đồ SQL Server hiện có của nhóm. Nhóm trưởng quyết định nghiệm thu và gộp sau khi rà soát.

## 5. Bổ sung tích hợp từ Thành viên 3 (`Long-Thv3`, commit `b17c471`)

- **Điều khoản Offer chi tiết (`NTD-07`):** Bổ sung các trường `OfferPositionTitle`, `OfferMentorUserId`, `OfferMentorName`, `OfferStartDate`, `OfferEndDate` trên thực thể `Application`, `ApplicationDto`, `ApplicationDecisionRequest` và tự động nâng cấp schema SQL Server (`EnsureApplicationSchemaAsync`). Khi doanh nghiệp nhập điều khoản Offer (vị trí, Mentor thuộc doanh nghiệp, thời gian nằm trong phạm vi đợt), hệ thống kiểm tra hợp lệ, hiển thị cho sinh viên trước khi xác nhận và chuyển nguyên vẹn sang hồ sơ `Internship` khi sinh viên chấp nhận (`AcceptOfferAsync`), đồng thời giữ tương thích ngược với các lời gọi API không truyền điều khoản tùy chỉnh.
- **Ràng buộc loại đợt & khóa doanh nghiệp:** Chặn ứng tuyển nếu `JobPost.InternshipType` không khớp `Period.Type`; khi khóa doanh nghiệp (`CompanyService.LockAsync`), đóng toàn bộ tin chưa kết thúc gồm `Draft`, `PendingApproval`, `Open`, `QuotaReached`.
- **Giao diện Frontend:** Bổ sung chọn Mentor, vị trí và ngày thực tập khi gửi Offer tại `EmployerCandidatesPage` và hiển thị đầy đủ điều khoản Offer tại `MyApplicationsPage`.
- **Unit Tests:** Bổ sung 3 bài kiểm thử trong `RecruitmentTests.cs` (`Apply_is_rejected_when_job_type_does_not_match_period`, `Offer_terms_are_validated_and_transferred_to_internship`, `Locking_company_closes_draft_pending_open_and_quota_posts`).
