# Báo cáo bàn giao Thành viên 2

## Căn cứ và phạm vi

Thực hiện các mục 4–6 của `docs/ba/BA_ThanhVien2.md`. Nhánh `BA_TV2_Tu_md` tích hợp phần bổ sung TV2 vào `develop` tại `bb843a0`, sau khi nhóm đã ghép quy trình doanh nghiệp, tuyển dụng và Offer. CV trong hồ sơ dùng cùng quy tắc tệp đính kèm với luồng ứng tuyển.

| Phạm vi | Kết quả |
|---|---|
| Xác thực và vòng đời phiên | Đăng nhập bằng email hoặc mã tài khoản, JWT có vai trò, khóa tạm 15 phút sau 5 lần sai, xác thực lại trên API khi trạng thái hoặc mật khẩu thay đổi. Sửa luồng khôi phục phiên khi tải lại một route bảo vệ. |
| Quản lý tài khoản | Tìm theo mã, email, tên, vai trò và trạng thái. Tạo hoặc import sinh viên, giảng viên, ghi riêng số bản ghi tạo mới, bỏ qua và lỗi. Khóa, mở khóa hoặc ngừng hoạt động có nhật ký. |
| Hồ sơ và CV | Sinh viên cập nhật điện thoại, kỹ năng, giới thiệu, CV và đồng ý chia sẻ. Doanh nghiệp đã nhận đơn có thể tải CV đính kèm trong lúc đồng ý còn hiệu lực. Kho tệp từ chối doanh nghiệp khác và ngừng cấp tệp khi sinh viên rút đồng ý. |
| Đợt thực tập | Giáo vụ tạo nháp, cấu hình mốc hạn, tín chỉ, thời lượng, định mức và trọng số, sau đó mở hoặc đóng đợt. Đợt nháp chỉ hiện với Giáo vụ. Sinh viên nhận lý do xét điều kiện từ API. Thông báo mở đợt và nhật ký thay đổi dùng dịch vụ hiện có. |
| Khôi phục mật khẩu | Bổ sung `POST /api/auth/forgot-password` và `POST /api/auth/reset-password`. Liên kết có hiệu lực 20 phút và hết hiệu lực sau khi đổi mật khẩu. API trả lỗi cấu hình khi SMTP chưa sẵn sàng. |

## Điểm tích hợp

| Thành viên | Điểm nối đã kiểm tra |
|---|---|
| TV1 | `PeriodService.CheckEligibilityAsync` trả chi tiết về tín chỉ, đạt TTCS và đăng ký còn hiệu lực. Quy trình ứng tuyển, duyệt và phân công dùng cấu hình của đợt. |
| TV3 | Đơn ứng tuyển lấy CV đã chọn trong hồ sơ, kiểm tra quyền sở hữu và đồng ý chia sẻ. Luồng offer và hạn mức tiếp tục dùng `PeriodConfig`. |
| TV4 | Hồ sơ dùng API kho tệp chung, trạng thái public lọc đợt nháp, lịch sử khóa tài khoản và chuyển trạng thái đợt dùng `AuditLogs`. |
| TV5 | Giữ trọng số, điểm đạt và các trường cấu hình bổ sung khi sửa đợt. Mở đợt phát thông báo. Đóng đợt trả `409` khi còn hồ sơ `Pending`, `Active` hoặc `Grading`. |

## Kết quả kiểm thử

| Kiểm tra | Kết quả |
|---|---|
| .NET 10, `dotnet build Internship.slnx` | Thành công, 0 lỗi và 0 cảnh báo. |
| `dotnet test Internship.slnx` | 144/144 đạt ở cấu hình Release, gồm 135 test Application và 9 test Domain. Bổ sung 11 ca cho phạm vi TV2. Hai kịch bản xuyên module hiện có dùng kho tệp thử nghiệm và blockchain mô phỏng. |
| Gọi API với SQL Server 2022 trong Docker | Xác minh import hỗn hợp, quyền truy cập 403, JWT cũ trả 401 sau khóa, trạng thái nháp trả 404 cho sinh viên, mở đợt và lý do thiếu tín chỉ, chưa đạt TTCS. |
| Playwright trên Microsoft Edge, 1440 × 900 và 390 × 844 | Xác minh đăng nhập bằng mã, tạo/sửa/mở/đóng đợt trên trang Giáo vụ, mặc định TTTN, tìm tài khoản bằng email, điều kiện sinh viên, lưu và tải lại hồ sơ, tải lên và tải xuống CV, giữ tên CV sau khi tải lại, từ chối tài khoản khác tải CV, chặn điều hướng sai vai trò, đổi mật khẩu và màn hình đăng xuất. Các ca chạy không phát sinh lỗi JavaScript. |
| Mailpit cục bộ và Edge | Nhận thư SMTP, mở liên kết, đặt mật khẩu mới, từ chối dùng lại liên kết và thu hồi JWT cũ. Cũng kiểm tra HTTP 503 với cấu hình SMTP trống. |
| `npm run build` và lint mã nguồn `oxlint src` | Frontend build thành công. Lint mã nguồn không có lỗi và còn cảnh báo. Lệnh `npm run lint` dùng cùng phạm vi mã nguồn với CI. |
| Hồi quy tuyển dụng trên SQL Server | Đạt bốn nhóm ca, gồm phân quyền và giấy phép, kiểm tra giới hạn đơn khi nộp đồng thời, giới hạn thời gian Offer, chấp nhận Offer đồng thời và hoàn chỉ tiêu. Luồng tuyển dụng trên Edge cũng đạt ở 1440 × 900 và 390 × 844. |
| Hardhat và kiểm tra tài liệu | 34/34 ca hợp đồng đạt. Markdown, sơ đồ và liên kết tương đối qua bước kiểm tra của CI. |

Kiểm tra phối hợp được thực hiện bằng kịch bản tự động trên mã của các module trong `develop`. Blockchain chạy ở chế độ mô phỏng, SMTP thử bằng Mailpit. Phiên chạy chưa sử dụng hạ tầng email thật hoặc chữ ký blockchain thật.

## Cấu hình bàn giao

- Phiên JWT được cấp trước thay đổi cần đăng nhập lại. Thay đổi này dùng cột hiện có trong SQL Server.
- Cấu hình SMTP trên môi trường triển khai qua `PasswordReset__Host`, `PasswordReset__Port`, `PasswordReset__Sender`, `PasswordReset__FrontendOrigin` và `PasswordReset__EnableTls`. Dùng `PasswordReset__Username` và `PasswordReset__Password` nếu máy chủ yêu cầu xác thực. Lưu mật khẩu SMTP trong hệ quản lý bí mật. Đặt `FrontendOrigin` thành địa chỉ HTTPS của ứng dụng.
- Nếu chạy nhiều bản API, cấu hình chung vùng khóa ASP.NET Data Protection và giữ khóa qua các lần triển khai để liên kết đặt lại hoạt động đến hết hạn.
- Khi nhập danh sách, dùng mẫu CSV hoặc dán dữ liệu từ Excel. Hệ thống báo kết quả từng dòng và giữ mã sinh viên có số 0 ở đầu. Kiểm tra tín chỉ và trạng thái TTCS trước khi cấp tài khoản.

## Đợt rà soát & kiểm thử lại TV2 trên SQL Server 2022 (26/12/2026)

### Lỗi thật đã phát hiện & khắc phục
| # | Tệp | Lỗi | Cách khắc phục |
|---|---|---|---|
| 1 | [PeriodService.cs](../../backend/src/Internship.Application/Services/PeriodService.cs) | `CloseAsync` chỉ chặn `Pending`, `Active`, `Grading`; bỏ sót `Approved`, `NeedsRevision` và hồ sơ `Passed`/`Failed` chưa công bố điểm. Chưa cập nhật `UpdatedAt` khi mở/đóng đợt. | Chặn đóng đợt cho cả `NeedsRevision`, `Approved` và `Passed`/`Failed` có `IsScorePublished == false`; cập nhật `UpdatedAt = clock.GetUtcNow().UtcDateTime` ở `OpenAsync`/`CloseAsync`. |
| 2 | [PeriodService.cs](../../backend/src/Internship.Application/Services/PeriodService.cs) | `Apply()` dùng `.ToUniversalTime()`, khiến ngày giờ `DateTimeKind.Unspecified` (không kèm `Z`) bị lệch `-7` giờ theo múi giờ máy chủ UTC+7. | Dùng hàm `Utc(...)` đồng nhất để giữ nguyên `Unspecified` là UTC (chỉ chuyển khi `Local`). |
| 3 | [AccountService.cs](../../backend/src/Internship.Application/Services/AccountService.cs) | Tài khoản `Active` bị khóa tạm brute-force (`FailedLoginCount = 5`, `LockoutEndUtc > now`) khi Giáo vụ gọi `PUT /status = Active` bị bỏ qua sớm (`if (old == status) return;`) nên không mở khóa được. | Chỉ return sớm khi không còn khóa tạm; khi mở khóa tạm, reset `FailedLoginCount = 0`, `LockoutEndUtc = null` và ghi `AuditLog("UnlockBruteForceLockout")`. |
| 4 | [AccountService.cs](../../backend/src/Internship.Application/Services/AccountService.cs) | `UpdateStudentProfileAsync` không kiểm tra độ dài `Phone`, `Skills`, `Bio`, có nguy cơ gây lỗi cắt chuỗi `500` trên SQL Server. | Cắt khoảng trắng và giới hạn `Phone <= 30`, `Skills <= 1000`, `Bio <= 2000` (trả `400` sạch). |
| 5 | [AdminPages.tsx](../../frontend/src/features/admin/AdminPages.tsx) | `parseImportText` chưa bỏ ký tự UTF-8 BOM (`\uFEFF`) do Excel CSV UTF-8 thêm vào đầu tệp, có thể làm bẩn mã sinh viên/giảng viên dòng đầu. | Strip `^\uFEFF` trước khi tách dòng. |

### Kết quả kiểm chứng sau khi sửa
- **Backend Build (`Release`):** `0 Warning, 0 Error`.
- **Unit Tests:** **219/219 PASS** (`20` Domain + `199` Application — bổ sung các ca `NeedsRevision`/`Approved`/`Passed`/`Failed`, `Utc` timezone, `UnlockBruteForceLockout`, và giới hạn độ dài hồ sơ SV trong [MemberTwoTests.cs](../../backend/tests/Internship.Application.UnitTests/MemberTwoTests.cs)).
- **E2E HTTP + SQL Server 2022 thật (`Internship_E2E_TV2`, `:5097`):** **25/25 PASS** (đăng nhập MSSV hoa/email, `forgot-password` trả `503` khi chưa cấu hình SMTP, import hỗn hợp SV/GV giữ số `0` đầu, brute-force lockout + mở khóa `Active`, thu hồi JWT cũ `401` khi khóa, tự khóa `400`, validation hồ sơ + upload CV/consent, vòng đời đợt + múi giờ `Unspecified` giữ `00:00:00Z`, `eligibility`, chặn đóng đợt đang có hồ sơ `409`, `AuditLogs` ghi `UnlockBruteForceLockout`).
- **Frontend Web:** `npx oxlint src/features/admin/AdminPages.tsx` **0 Error**, `tsc -b && vite build` OK (`1.75s`).
- **Lưu ý thiết kế chưa đổi:** `JwtOptions.ExpiryDays = 7` (chưa tách access `30 phút` + refresh token `7 ngày` như đặc tả tổng thể để giữ tương thích Frontend hiện hành); SMTP thật chưa thử lại trong đợt này (chỉ kiểm tra `503` khi trống).
