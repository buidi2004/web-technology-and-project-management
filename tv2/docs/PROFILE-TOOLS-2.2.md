# TV2/M2 2.2 — Nháp, thông tin riêng CV và xem trước hồ sơ

Ba chức năng mở rộng theo yêu cầu người dùng ngày 15/12/2026, thuộc phạm vi TV2. Hai Word gốc được giữ nguyên. Không triển khai thay nghiệp vụ tìm kiếm/gợi ý của TV5 hay đơn ứng tuyển của TV4.

## Lưu nháp hồ sơ

Thay đổi hợp lệ về cấu trúc được tự lưu vào localStorage trên trình duyệt này theo user ID đã xác thực, không gửi API. Nháp chứa các trường biểu mẫu hồ sơ; không chứa token, mật khẩu, PDF hay metadata riêng của CV. Mỗi tài khoản có khóa riêng `internhub:m2:profile-draft:v1:{userId}`. Nháp tối đa 30 ngày, có schemaVersion, timestamp và expectedVersion gốc. Nội dung quá kích thước, sai kiểu, hết hạn, sai owner hoặc sai schema bị bỏ; khi đọc chỉ chọn các trường hợp lệ, không khôi phục studentCode/defaultCvId hay thuộc tính tùy ý.

Khi quay lại, biểu mẫu hiển thị dữ liệu hệ thống cùng thông báo có nháp. Người dùng chọn Khôi phục nháp hoặc Bỏ nháp trước khi chỉnh sửa tiếp. Không tự ghi đè dữ liệu mới trên hệ thống. Nếu version đã thay đổi, thông báo nhắc kiểm tra; khi người dùng chủ động khôi phục, expectedVersion lấy từ hồ sơ vừa tải. Mọi lần lưu vẫn qua optimistic concurrency của API. Lưu hồ sơ thành công hoặc Bỏ bản nháp sẽ xóa nháp; bỏ nháp đưa biểu mẫu về dữ liệu hệ thống.

Nếu storage bị chặn hoặc hết chỗ, UI thông báo và vẫn cho lưu API. Giá trị tạm ngoài giới hạn (ví dụ thời lượng 0 tuần) không thay thế nháp hợp lệ trước đó; UI báo nháp chưa được lưu. Khi đã có nháp hợp lệ, điều hướng vẫn hỏi vì hồ sơ chưa gửi lên hệ thống, nhưng nút rời trang nói rõ giữ nháp. Không đồng bộ nháp qua máy/trình duyệt khác. Hai tab cùng tài khoản dùng cùng một khóa nháp; optimistic concurrency bảo vệ dữ liệu trên server.

## Tên hiển thị và ghi chú riêng CV

Trong menu mỗi CV chọn Đổi tên & ghi chú. Tên hiển thị tối đa 100 ký tự, ghi chú riêng tối đa 1000 ký tự, cả hai tùy chọn; để trống để xóa. Tên tệp gốc vẫn hiển thị khi đã đặt tên riêng. Download và preview vẫn gắn với tên/tệp gốc. Chủ sở hữu sửa được cả CV active/archived và CV đã dùng trong đơn; không đổi bytes/hash/fileKey/ngày tải, archivedAt, default, hay reference của đơn. Metadata chỉ tăng profile version một lần.

API mới `PUT /api/v1/students/me/cvs/{id}/metadata`, body có đủ `{displayName: string|null, privateNote: string|null, expectedVersion}`. Thiếu trường trả 400 để tránh vô tình xóa trường khác. Dùng authorization STUDENT/owner, account ACTIVE, lock account → profile, transaction và stale-version check hiện hành. Thành công trả `OwnerCvDto`; danh sách CV của owner cũng trả DTO này với hai trường bổ sung.

`CvRef`, `ICvReadPort` và StudentMatch giữ nguyên. Không đưa tên nội bộ/ghi chú vào các ports dùng chung. CvPicker hiển thị tên riêng cho chủ sở hữu, chỉ emit cvId khi chọn, và lọc callback onLoaded về đúng sáu trường CvRef; ghi chú riêng không truyền sang callback M4 hoặc bản xem trước hồ sơ. Các consumer owner-list phải cập nhật schema từ CvRef sang OwnerCvDto; client cũ bỏ qua trường mới vẫn đọc được các trường cũ.

SQL bổ sung hai cột nullable trong student_cvs: display_name nvarchar(100), private_note nvarchar(1000). [Script idempotent](../contracts/sqlserver/20261215-cv-metadata.sql) không xóa/import lại dữ liệu. DevHost standalone Development tự áp dụng; TV1 đưa mapping tương đương vào migration chung.

## Xem trước hồ sơ

Nút Xem trước hồ sơ ở đầu trang mở bản tóm tắt từ biểu mẫu hiện tại, bao gồm thay đổi chưa gửi API. Hiển thị nhãn đã lưu/chưa lưu, danh tính chỉ đọc, năm học/Khác, giới thiệu, nhãn kỹ năng, nguyện vọng và tên tệp CV mặc định còn active. Trường thiếu có trạng thái rõ ràng. Không tự lưu API, không xuất bản hay tạo URL chia sẻ. Đóng bằng Escape/nút đóng/Tiếp tục chỉnh sửa vẫn giữ nội dung biểu mẫu. Không xuất hiện tên nội bộ hoặc ghi chú riêng CV trong bản tóm tắt.

## Ghép vào host M1

`RequireStudent` đã cung cấp StudentOwnerProvider với `session.userId` và remount children khi đổi tài khoản. Nếu host dùng auth guard riêng, bọc module bằng StudentOwnerProvider, truyền user ID từ auth store thật, và remount trang khi tài khoản đổi. Không lấy owner ID từ trường người dùng tự nhập hay tự giải mã token trong module.

```tsx
<StudentOwnerProvider userId={session.userId}>
  <ProfilePage key={session.userId} />
</StudentOwnerProvider>
```

Host gọi `clearProfileDraft(session.userId)` khi đăng xuất hoặc người dùng yêu cầu xóa dữ liệu cục bộ; hàm được export từ features/students/index.ts. Nếu browser cấm storage, host có thể catch lỗi này. Nháp không thể tạo trước hồ sơ đầu tiên nếu host không cung cấp danh tính; sau khi có hồ sơ, module có thể lấy owner ID từ response đã xác thực. DevShell đã cung cấp context cho cả hai danh tính demo.

## Kiểm chứng

Backend SQL Server: owner/role/anonymous/suspended, null/độ dài/thiếu trường, stale version, hai request cạnh tranh; metadata active/archived/referenced; bytes/history/default giữ nguyên; shared CvRef không có metadata riêng. Vitest: nháp tách tài khoản, expiry/corrupt/unknown fields, recovery/stale/discard/clear-on-save/storage failure, M1 owner context, metadata form, preview và callback CvPicker. Playwright: 36 ca UI trên 360/768/1366px, gồm tải lại/khôi phục nháp, đổi tài khoản, metadata/download và preview riêng tư; thêm 2 ca live API/SQL Server và Scalar. Không cộng lượt chạy lại hoặc layout smoke vào số ca duy nhất. Xem TEST-REPORT.md cho số liệu và giới hạn thực tế.
