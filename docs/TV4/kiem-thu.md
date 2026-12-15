# Biên bản kiểm thử TV4 ngày 15/12/2026

**Kết quả tại máy phát triển** gồm 30/30 ca xUnit, 3/3 ca Vitest và một kịch bản Playwright thành công. [Trích log xUnit và số đo](xunit.txt). Các số này áp dụng cho thư viện M4 và host Development. Chưa thay thế cổng mẫu bằng các module chung của nhóm.

## Ma trận truy vết

| Yêu cầu và công việc | Ca kiểm thử | Minh chứng và kết quả |
| --- | --- | --- |
| F04 · M4.1 nộp đơn | TC06, TC10 | DuplicateRace tạo 1 đơn và 1 sự kiện. Bốn trường hợp BlockingCommit kiểm tra yêu cầu chờ khóa trước khi tài khoản bị khóa hoặc tin bị đóng, đình chỉ. Đạt. |
| F04 · M4.2 danh sách, quyền tải | TC07 một phần, TC08, TC16, QA14–15 | OwnershipRolesVersions và ValidateInputs kiểm tra 401/403/404, trạng thái kết thúc, archive, ownership và tải tệp. Đạt. Đổi CV mặc định trên màn hình M2 còn chờ tích hợp. |
| F04 · M4.3 xét tuyển và rút | TC09, QA10–15 | PolicyTests kiểm tra toàn bộ đích cho mỗi trạng thái và vai trò. Không rút được sau khi nhận lời mời. Rút ở INTERVIEW, thu hồi ACCEPTED, chặn thu hồi CONFIRMED và kiểm tra version. Đạt. |
| F06 · M4.3 xác nhận, từ chối, hủy | TC11–12, QA10–13 | Hai lời mời cùng kỳ chỉ một xác nhận thành công. Sau khi hủy, sinh viên chọn được lời mời khác. Từ chối và hủy vẫn hoạt động khi doanh nghiệp bị đình chỉ. Đạt. |
| F06 · M4.4 thống kê | TC18 phần cổng M4 | ConfirmRace và SuspendKeeps kiểm tra số đếm từng tin, từng kỳ, xác nhận cần xem xét và ngoại lệ CLOSED. Dashboard M5 chưa ghép. |
| F04/F06 · M4.4 toàn vẹn | TC09–12, R04 | ConcurrentReviewAndWithdraw trả đúng một thành công và một VERSION_CONFLICT. HistoryWriteFailure cố ý tạo ràng buộc làm lỗi INSERT lịch sử, kiểm chứng trạng thái, phiên bản và xác nhận đều rollback. Đạt. |

[Kiểm thử API](../../backend/tests/TV4.Tests/ApiTests.cs) · [Ma trận trạng thái](../../backend/tests/TV4.Tests/PolicyTests.cs) · [Kiểm thử React](../../frontend/tv4/components.test.tsx) · [Kịch bản Playwright](../../frontend/tv4/flow.spec.ts).

## Môi trường và phép đo

- Windows x64, .NET SDK 10.0.102, runtime 10.0.2, EF Core 10.0.16, MySql.EntityFrameworkCore 10.0.12, MySQL Community 8.4.11 trên loopback. Coverlet ghi nhận 97,79% dòng và 83,04% nhánh trong assembly Internship.Applications.
- Node 24.14.0, npm 11.9.0, TypeScript 7.0.2, React 19, Tailwind 4, Radix UI. ESLint 10, Vitest 4 và Playwright 1.66 với Chromium headless.
- ListSmokeWithFiveConcurrentClients tạo 20 đơn trong bộ 36 tin. Năm HttpClient dùng JWT của cùng sinh viên. Mỗi client làm nóng 2 lượt rồi đo 20 GET /api/v1/applications/me. Mỗi lần chờ nhận hết response và kiểm đủ 20 dòng. Mẫu thứ 95 sau sắp xếp là **32,5 ms**, lớn nhất 33,1 ms. Kết quả của một lần chạy cục bộ, chưa đo mạng thực hoặc tải sản xuất.
- Đã kiểm tra dotnet restore --locked-mode, npm ci trên thư mục sạch, build frontend gốc, build và lint TV4. Docker Compose qua kiểm tra config. Docker Desktop trên máy kiểm thử không chạy được nên dùng MySQL bản ZIP, chưa chạy container.
- Hai project test có sẵn trong Internship.slnx không có test để thực thi. Chạy trực tiếp project TV4.Tests như trong [hướng dẫn](README.md). Lệnh npm run lint của kho báo 4 lỗi hooks tại EmployerPages.tsx và 14 lỗi trong .smoke-bundle.mjs, đều ở tệp gốc không chỉnh sửa. Vite cảnh báo bundle lớn trong bản build gốc.

## Minh chứng trình duyệt

| Thiết bị mô phỏng | Thao tác đã kiểm tra |
| --- | --- |
| 360 × 800 | [Chọn CV và ghi chú](apply.png), gửi đơn, mở chi tiết |
| 1366 × 840 | [Doanh nghiệp xét đơn](review.png), tải đúng tên tệp, đánh dấu đã xem, gửi lời mời |
| 768 × 900 | [Sinh viên xác nhận](confirmed.png), chặn hủy thiếu lý do và ghi lý do vào lịch sử |

Các ảnh dùng danh tính và CV hư cấu. Playwright kiểm tra chiều rộng nội dung tại ba điểm chụp. Kết quả chưa bao gồm trình duyệt khác Chromium hoặc kiểm thử trên thiết bị vật lý.

## Kiểm soát rủi ro còn lại

| Mã | Cách kiểm soát | Cần xác nhận khi ghép |
| --- | --- | --- |
| R04 | Thứ tự khóa toàn cục, version, cặp duy nhất, active_slot, rollback. Trả 503 nếu gặp deadlock hoặc lock timeout. | TV1 và TV3 kiểm tra trên DB tích hợp và duyệt migration. |
| R06 | Lọc quyền bên API, không có URL tĩnh, chặn tải mới khi kết thúc hoặc đình chỉ, giữ CV đã nộp. | TV2 kiểm tra kho tệp thực, upload và quota. |
| Tương thích | Không sửa handler cũ, main router, schema SQL Server hay chuỗi migration của TV1. | Chốt SharedContracts, thay adapters, chạy lại flow bằng đăng nhập chính thức, review nhóm và kiểm tra hai máy. |

Không có dữ liệu kế hoạch giờ, giờ công thực tế, số issue hay phê duyệt của thành viên trong hai tệp đầu vào. Nhóm cần ghi theo lịch sử công việc thực khi duyệt.
