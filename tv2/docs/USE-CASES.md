# Use case và luồng TV2

## UC-M2-01: Quản lý hồ sơ

Actor: STUDENT ACTIVE; identity M1 đã claim. Tiền điều kiện: đăng nhập, đúng vai trò. Luồng: GET profile -> nếu404 hiển thị form tạo -> nhập tên/ngành/năm/bio/skills/preferences -> PUT expectedVersion0 hoặc version đã đọc -> backend validate catalog, lock user/profile -> tạo/sửa và collections cùng commit -> UI hiển thị dữ liệu đã lưu/version mới.

Ngoại lệ: payload studentCode/field lạ400; invalid400 không ghi; stale409 giữ bản nhập, người dùng tải lại; account bị khóa401; sai role403. Hậu điều kiện: mã SV không đổi; dữ liệu không tự điền từ client identity.

## UC-M2-02: Upload và chọn CV

Actor: STUDENT ACTIVE có profile. Chọn đúng một PDF -> client kiểm loại/size -> server stream vào staging và giới hạn5MiB -> kiểm MIME/extension/signature/parser -> mở transaction, lock user/profile -> kiểm3active và50MiB tổng -> move private key, metadata và version -> commit -> trả201 CvRef -> client đọc lại profile để lấy version. Người dùng chọn CV mặc định riêng qua PUT default-cv; có thể bỏ mặc định bằng null.

Ngoại lệ: PDF giả/parser lỗi400; >5MiB413; quota409; thiếu profile404; I/O/DB lỗi không cho truy cập file; commit không rõ dùng metadata-aware cleanup. Hai upload đồng thời ở ngưỡng chỉ một được chấp nhận.

## UC-M2-03: Archive CV và giữ lịch sử

Actor: owner STUDENT. Chọn Lưu trữ -> hộp thoại giải thích -> POST archive với version profile -> lock theo thứ tự -> kiểm owner/version/state -> set archivedAt UTC -> clear default nếu trùng -> v+1 ->204. Active list bỏ CV; archived list và owner download vẫn có. TV4 lock apply loại archived; đơn đã tham chiếu giữ cvId/bytes cũ.

Ngoại lệ: sai owner404; stale409; archive lần hai409 INVALID_STATE_TRANSITION; account khóa401. Không có unarchive trong baseline.

## UC-M2-04: Xóa CV chưa nộp

Actor: owner STUDENT. Chọn Xóa -> xác nhận -> DELETE expectedVersion query -> lock user/profile -> owner/version -> M4 IsCvReferenced -> nếu dùng409 hướng dẫn archive -> nếu chưa dùng reset default và xóa metadata cùng transaction -> FK RESTRICT kiểm cuối -> commit204 -> cleanup worker xóa bytes, retry khi I/O lỗi. Nếu rollback, marker không được xóa file còn metadata.

## UC-M2-05: Tải CV riêng tư

Owner gọi GET /students/me/cvs/{id}/file -> API STUDENT+ACTIVE -> kiểm owned metadata -> mở stream sau transaction -> attachment PDF, nosniff và cache no-store. Archived vẫn tải được. Guest401, role khác403, sinh viên khác404. Route tải CV theo đơn là M4: M4 kiểm employer/đơn/state trước khi gọi ICvReadPort.OpenContentAsync; M2 không cấp quyền tự động cho trường/admin.

## UC-M2-06: Xem trước PDF và kiểm tra sử dụng

Owner bấm Xem trước trong kho CV hoặc CvPicker -> fetch endpoint file có auth -> nhận PDF/no-store -> mở iframe blob riêng tư. Có loading/error/retry, tải xuống dự phòng; đóng/thay CV hủy request và thu hồi blob URL. Xem archived vẫn được, picker chỉ list active. Preview không đổi radio selection; nếu lồng trong ApplyDialog, Escape chỉ đóng preview và trả focus về picker.

Mỗi thẻ CV đọc GET usage -> hiển thị Đã dùng/Chưa dùng trong đơn. Khi lỗi/đang kiểm tra, Xóa bị khóa, người dùng có thể thử lại. CV đã dùng vẫn được lưu trữ nhưng không xóa; status không thay thế kiểm lại reference/FK lúc DELETE.

## UC-M2-07: Rời hồ sơ chưa lưu và checklist

Sinh viên sửa trường -> chọn route khác/Back/Forward -> hộp thoại ở lại hoặc bỏ thay đổi. Ở lại giữ nguyên form; bỏ thay đổi tiếp tục đúng route đã chọn. Lưu thành công rồi điều hướng không nhắc lại. Reload/đóng tab dùng cảnh báo native, trình duyệt tự quyết định câu chữ. Bấm checklist cuộn/focus trường tương ứng; mục CV đi qua cùng guard. Checklist tính trên hồ sơ đã lưu, không sửa `profileComplete`.

## Luồng component cho TV4

```mermaid
sequenceDiagram
 participant UI as ApplyDialog (TV4)
 participant Picker as CvPicker (TV2)
 participant M4 as M4 API
 participant M2 as M2 ports
 participant DB as AppDbContext/SQL Server
 UI->>Picker: value/onChange/defaultCvId
 Picker->>M2: GET /students/me/cvs (active)
 M2-->>Picker: Page<CvRef>
 Picker-->>UI: cvId người dùng chọn
 UI->>M4: POST /applications
 M4->>DB: BEGIN và khóa accounts/employer/post
 M4->>M2: LockStudentAsync, LockOwnedForApplyAsync
 M2->>DB: khóa profile rồi CV, đọc lại owner/state
 M2-->>M4: DTO hoặc CV_NOT_SELECTABLE/null
 M4->>DB: application/history + COMMIT
```

Sơ đồ mô tả hợp đồng cần ghép, không phải minh chứng E2E đã chạy với M4 thật.

## UC mở rộng 2.2

1. Sinh viên chỉnh hồ sơ → trình duyệt lưu nháp theo tài khoản → tải lại/quay lại → chọn Khôi phục hoặc Bỏ → review → lưu API theo version hiện tại → xóa nháp. Nhánh lỗi: storage không khả dụng, nháp sai/hết hạn, version hệ thống mới hơn.
2. Sinh viên mở menu CV → Đổi tên & ghi chú → nhập hoặc xóa giá trị → lưu với expectedVersion → cập nhật owner-list. Quyền không đúng/stale/validation lỗi không ghi. PDF, reference và default không đổi.
3. Sinh viên bấm Xem trước hồ sơ → xem nội dung biểu mẫu và trạng thái chưa lưu → đóng/Escape/Tiếp tục chỉnh sửa → giữ nguyên biểu mẫu. Không gửi save API, không chia sẻ metadata riêng CV.
