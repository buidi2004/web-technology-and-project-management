# TV4 · Ứng tuyển và xác nhận thực tập

## Tiến độ của Minh Chiến (TV4)

- **Bản TV4 cũ đã làm.** Nộp và theo dõi đơn, kiểm tra quyền tải CV, xét đơn, gửi lời mời, xác nhận và hủy xác nhận. Bản demo chạy riêng trên MySQL. Kiểm thử cục bộ đạt 30/30 xUnit, 3/3 Vitest và một luồng Playwright. [Minh chứng kiểm thử bản cũ](kiem-thu.md)
- **Phần BA-TV3 đã làm trên hệ thống chung.** Chiến phụ trách doanh nghiệp, duyệt tin, ứng tuyển và Offer 72 giờ trên SQL Server của nhóm. Đã kiểm thử nhận suất đồng thời, tạo hồ sơ thực tập và hoàn chỉ tiêu qua luồng của TV1. Bản triển khai đạt 131/131 xUnit, Playwright trên desktop và mobile mô phỏng, cùng 4/4 kiểm tra CI. [PR và báo cáo BA-TV3](https://github.com/buidi2004/web-technology-and-project-management/pull/1)
- **Còn lại.** Bản MySQL cũ chưa ghép vào hệ thống chung. PR BA-TV3 còn ở trạng thái nháp, chưa gộp vào `develop` và chưa nghiệm thu cùng nhóm trưởng. Chưa xác minh gửi email thật qua SMTP. Báo cáo này chưa ghi nhận Chiến thực hiện các hạng mục Portal DThU, biểu mẫu, trang AuditLogs, dữ liệu DThU hoặc mobile theo BA-TV4 mới. Phần kho tệp chỉ ghi nhận xử lý CV và giấy phép phục vụ BA-TV3.

**Phạm vi bàn giao** gồm F04 và phần sinh viên, doanh nghiệp của F06 theo Baseline 3.1. M5 nhận các số đếm để báo cáo. [Sơ đồ hoạt động và trình tự](luong-nghiep-vu.md) · [Kiểm thử và RTM](kiem-thu.md) · [Dữ liệu mẫu v1](fixtures.json).

Mốc gốc là `origin/main` tại `76a3b27`. Kho này có hệ thống SQL Server, DTO dùng CvUrl, quy trình Offered và các màn hình cũ. Chưa có host MySQL v1, SharedContracts, migration chung, CvPicker hoặc bộ cổng M1–M3 như tài liệu bàn giao mô tả. Để nhóm tiếp tục làm việc, nhánh này giữ nguyên API, router và migration cũ. Thư viện M4 dùng DB thật, đi kèm một host và trang chạy thử riêng trong Development. Merging nhánh này chưa tự chuyển website cũ sang nghiệp vụ 3.1.

## Chạy trên máy mới

Cần .NET SDK 10, Node 24, npm 11, PowerShell và Docker Compose v2 với Linux containers. Từ thư mục gốc, chạy lần lượt các lệnh sau. Chạy lệnh web ở cửa sổ PowerShell thứ hai.

```powershell
./scripts/tv4.ps1 setup
./scripts/tv4.ps1 test
./scripts/tv4.ps1 api
```

```powershell
./scripts/tv4.ps1 web
```

Mở [giao diện](http://127.0.0.1:5184/), [Scalar](http://127.0.0.1:5084/scalar/v1) hoặc [OpenAPI](http://127.0.0.1:5084/openapi/v1.json). Dừng web và API bằng Ctrl+C, sau đó chạy `./scripts/tv4.ps1 stop`. Docker dùng volume riêng và lắng nghe MySQL trên 127.0.0.1 cổng 3384. Script tạo hai mật khẩu ngẫu nhiên trong `.env.tv4.local` đã được Git bỏ qua. Giữ tệp này khi dùng lại volume. Để khởi động lại sau khi dừng, chạy setup.

Nếu đã có MySQL 8.4 cục bộ, tạo riêng hai schema `internship_tv4` và `internship_tv4_test` với utf8mb4, cấp tài khoản `tv4` quyền quản lý hai schema, đặt `TV4_PASSWORD` trong môi trường và thêm `-NativeMySql` cho setup, api và test. Cổng vẫn là 3384. Không dùng DB của nhóm. Máy chủ thử nghiệm dùng EnsureCreated cho DB trống. Test xóa và nạp lại **dữ liệu M4 trong internship_tv4_test**. Chạy xUnit và Playwright tuần tự. API demo và test dùng hai DB khác nhau. Không đưa host demo lên mạng.

## Kịch bản báo cáo hai môn

1. Chọn sinh viên Minh An, ứng tuyển vị trí Frontend, chọn CV và gửi lời nhắn. Mở chi tiết, kiểm tra bản CV, thời điểm và sự kiện nộp. Quay lại tin để thấy nút xem đơn thay cho nộp lại.
2. Đổi sang Sen Studio, mở ứng viên của đúng tin, tải CV. Mở chi tiết không tự đổi trạng thái. Chọn **Đánh dấu đã xem**, sau đó **Gửi lời mời**. Có thể qua bước sơ tuyển và phỏng vấn.
3. Đổi về Minh An, vào Đơn của tôi, mở lời mời và xác nhận. Trình bày lịch sử cùng số phiên bản. Đổi sang Gia Bình để minh họa danh sách độc lập.
4. Dùng ca `ConfirmRaceCancelAndChooseAgainUpdatesPorts` để trình bày hai lời mời đồng thời. Chỉ một nơi được xác nhận. Nhập lý do hủy rồi chọn lời mời còn lại. Dữ liệu đã kết thúc được giữ lại. Lần demo tiếp theo dùng tin hoặc sinh viên khác.
5. Đối chiếu [sơ đồ](luong-nghiep-vu.md) với [minh chứng](kiem-thu.md). Phần quản lý dự án trình bày rủi ro ghi đồng thời, quyền CV, cách kiểm chứng và các điều kiện tích hợp còn mở.

## Ghép vào host chung

| Thành phần | Điểm ghép và người phối hợp |
| --- | --- |
| M1, TV1 | Tham chiếu `backend/src/Internship.Applications`. Cung cấp JWT có sub, role, ver và kiểm tra ACTIVE cùng tokenVersion mỗi request. Đăng ký các cổng đọc của [Dependencies.cs](../../backend/src/Internship.Applications/Dependencies.cs) trong cùng scope với AppDbContext. Đây là các chữ ký M4 tiêu thụ để so khớp khi SharedContracts sẵn sàng. |
| EF Core và TV1 | Gọi `modelBuilder.ConfigureApplications<User, StudentProfile, InternshipPost, StudentCv>()` với kiểu principal tương ứng trong OnModelCreating. Tất cả khóa dùng GUID CHAR(36). Kiểm tra DDL của provider và FK RESTRICT trước khi TV1 tạo migration trong chuỗi chung. Không nhập bảng mẫu từ DemoDb. |
| ASP.NET Core | Gọi `services.AddApplications<AppDbContext>()` rồi lần lượt UseRouting, UseApplicationErrors, UseAuthentication, UseAuthorization, MapApplications. Chỉ một host phát hành. Host thử nghiệm từ chối chạy ngoài Development. |
| M2 | ICvReadPort mở stream sau kiểm quyền. M2 giữ bất biến bản CV, kiểm tra PDF khi upload, trả kể cả CV đã lưu trữ cho đơn cũ. Dùng IsCvReferencedAsync trước khi xóa. M4 không đọc đường dẫn hoặc mở URL do người dùng nhập. |
| M3 | IPostReadPort trả title nội bộ cả khi đóng tin. LockForApplyAsync khóa doanh nghiệp trước tin. Liên kết từ tin sở hữu tới `/employer/posts/:id/applications`. Dùng GetCountsByPostAsync để cảnh báo chỉ tiêu. |
| M5 | IApplicationStatsPort cung cấp tổng đơn, số xác nhận còn hiệu lực và số cần xem xét theo kỳ. Không dùng hạn tin để gắn cờ. Cắm ApplyDialog vào trang chi tiết tin khi đã đăng nhập vai trò STUDENT. |
| TV2 và TV5 | Import từ `@/features/applications`, tạo một `createApplicationApi(authenticatedFetch)` ổn định theo phiên. Truyền `api`, `postId`, `postTitle` và tùy chọn `Picker`, `onApplied` vào ApplyDialog. Picker nhận items, value, onChange và disabled. Đăng ký ApplicationList và ApplicationDetail trong guard tương ứng. Route mẫu trong [Demo.tsx](../../frontend/tv4/Demo.tsx). |

Các API có tiền tố `/api/v1`. Dùng POST `/dev/session/{number}` trên host Development để lấy JWT thử bằng Scalar. Số 1 và 2 là sinh viên, 3 và 4 là doanh nghiệp, 5 là trường, 6 là quản trị hệ thống. Token chỉ lưu trong bộ nhớ, thời hạn 30 phút. Không có API cấp token mẫu trong thư viện M4.

| Phương thức | Đường dẫn | Chủ thể và dữ liệu |
| --- | --- | --- |
| POST | /applications | Sinh viên gửi postId, cvId, note tùy chọn. Trả 201 kèm lịch sử. |
| GET | /applications/me | Sinh viên lọc status, postId, page, pageSize. |
| GET | /employers/me/posts/{postId}/applications | Chủ tin xem danh sách phân trang và lọc trạng thái. |
| GET | /applications/{id} | Chủ đơn hoặc chủ tin xem chi tiết và lịch sử theo quyền. |
| GET | /applications/{id}/cv | Tệp đính kèm application/pdf, nosniff, no-store. |
| PATCH | /applications/{id}/status | Chủ tin gửi status, expectedVersion và reason nếu cần. |
| POST | /applications/{id}/withdraw | Sinh viên rút trước khi nhận lời mời. |
| POST | /applications/{id}/confirm | Sinh viên xác nhận đơn ACCEPTED. |
| POST | /applications/{id}/decline | Sinh viên từ chối lời mời. |
| POST | /applications/{id}/cancel-confirmation | Sinh viên hủy xác nhận có lý do. |

Các thao tác trên đơn có sẵn dùng expectedVersion của đơn. GET không cập nhật trạng thái. Trang bắt đầu từ 1, kích thước mặc định 20 và tối đa 100. Trường hợp doanh nghiệp bị hạn chế, API trả tên CV rỗng, tên ứng viên và ghi chú null, lịch sử rỗng. Cần đối chiếu cách biểu diễn này khi TV1 chốt DTO. UI không cấp nút tải hoặc xét trong trường hợp đó.

## Trước khi duyệt tích hợp

TV5 rà soát UI và hợp đồng tiêu thụ. TV1 và TV3 rà soát thứ tự khóa, kiểu khóa ngoại và race trong DB chung. TV2 ghép route, CvPicker, HTTP client và đối chiếu RTM. Chạy lại toàn bộ với đăng nhập thật và adapter M1–M3 của nhóm, bao gồm đóng tin, đình chỉ, khóa tài khoản và đổi CV mặc định. Chưa có bằng chứng review chéo, migration/rollback chung, nghiệm thu trên hai máy hoặc triển khai release.
