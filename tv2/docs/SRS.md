# SRS — Phần TV2/M2, Baseline 3.1

Nguồn: hai file Word ở thư mục gốc; bản trích toàn văn tại `docs/source/`. Đây là đặc tả triển khai M2 và tổng hợp yêu cầu hệ thống, nghiệp vụ giữ Baseline 3.1; công nghệ cập nhật theo yêu cầu người dùng 13/12/2026 trong TECHNOLOGY-UPDATE, không giả chữ ký phê duyệt nhóm.

## Mục tiêu và tác nhân

Sinh viên hoàn thiện hồ sơ, kỹ năng tự khai và ưu tiên để tìm cơ hội thực tập, quản lý PDF riêng tư và chọn CV khi ứng tuyển. Tác nhân chính STUDENT có account ACTIVE. M1 cấp danh tính; M4 kiểm CV đã tham chiếu; M4/M5 tiêu thụ Student/CV read ports. GUEST/EMPLOYER/SCHOOL_ADMIN/SYSTEM_ADMIN không có quyền gọi API cá nhân M2.

Toàn hệ thống có F01 tài khoản, F02 hồ sơ/CV, F03 doanh nghiệp/tin, F04 ứng tuyển, F05 khám phá/báo cáo, F06 xác nhận nơi thực tập. M2 thực hiện F02 và phần chung frontend được giao; không triển khai quản lý tiến độ/điểm/tín chỉ, OTP, chatbot, email hoặc module của thành viên khác.

## Yêu cầu và tiêu chí chấp nhận

| ID | Yêu cầu | Chấp nhận |
| --- | --- | --- |
| M2-P01 | Tạo/đọc/sửa profile của mình | GET thiếu 404; PUT create v0 ->201 v1; update đúng version ->200 v+1 |
| M2-P02 | Danh tính chỉ đọc | studentCode từ IUserReadPort; input studentCode/field lạ ->400 |
| M2-P03 | Validation | Tên trim 1–100; ngành catalog; năm1–8; bio<=2000; skill loại trùng<=50; mã lạ400; thời lượng null hoặc1–52 |
| M2-P04 | Skills/preferences atomic | Collection update và profile version cùng commit; stale409 không đổi dữ liệu |
| M2-C01 | Upload PDF riêng tư | <=5MiB; extension/MIME/signature/parser; staging trước metadata; invalid400/oversize413 |
| M2-C02 | Quota | <=3 active và <=50MiB tổng active+archived, transaction serialize trên user/profile; vượt409 CV_LIMIT_REACHED |
| M2-C03 | List | Page {items,page,pageSize,totalItems}; mặc định active; includeArchived; sort createdAt desc + cvId asc |
| M2-C04 | Default | Nullable; chỉ active owner; profile expectedVersion; upload không tự default; default mới không đổi đơn cũ |
| M2-C05 | Download | Owner tải active/archived bằng API attachment PDF + nosniff + no-store; không fileKey/path/static URL |
| M2-C06 | Archive | Active->archived; version profile; clear default; archived không được apply mới, file đơn cũ còn |
| M2-C07 | Delete | Chưa tham chiếu đơn; đã dùng409 CV_IN_USE; FK RESTRICT; cleanup sau commit có retry |
| M2-I01 | Ports | Nullable khi missing; DTO không EF; lock dùng transaction chung; stream typed nullable |
| M2-U01 | UI | Tiếng Việt; token chuẩn; 360/768/1366px; keyboard/focus/modal; loading/error/empty/disabled; lỗi theo code |
| M2-U02 | Shared frontend | AppShell, FormField/Input/Select/FileUpload/Modal/Button/Toast/Pagination, API client, RequireStudent/safeReturnUrl |
| M2-U03 | Xem trước PDF | Kho CV và CvPicker đọc file có auth; blob URL được thu hồi; active/archived owner; loading/error/retry và tải xuống dự phòng; modal lồng không mất lựa chọn |
| M2-U04 | Bảo vệ hồ sơ chưa lưu | Điều hướng nội bộ/Back/Forward phải chọn ở lại hoặc bỏ thay đổi; reload/đóng tab có cảnh báo native; đã lưu không nhắc lại |
| M2-C08 | Trạng thái sử dụng | Owner GET usage chỉ đọc trả isReferenced/canDelete; giữ CvRef/port/schema; UI không cho xóa CV đã dùng, DELETE kiểm lại trong transaction |
| M2-U05 | Checklist tương tác | Bấm mục đến và focus đúng trường hoặc điều hướng CV; tôn trọng reduced motion, không thay quy tắc profileComplete |
| M2-Q01 | Bàn giao | Source, lockfile, contract, fixtures/PDF, docs SRS/usecase/survey/RTM, test evidence và hướng dẫn ghép |

Preferences: mảng rỗng = không ưu tiên; ngày sớm nhất có thể bắt đầu, số tuần tối đa có thể tham gia. Hoàn thành profile chỉ cần tên hợp lệ, ngành hợp lệ và identity đã claim; không bắt buộc kỹ năng, CV hoặc lịch. Tỷ lệ hoàn thiện giao diện là checklist chuẩn bị, không phải điều kiện business `profileComplete`.

## Phi chức năng và dữ liệu

SQL Server 2022; GUID uniqueidentifier, datetime2(6) UTC; DateOnly dùng cho ngày. Có index owner/archived, unique file key và FK NO ACTION/RESTRICT. User account/profile khóa theo thứ tự baseline; không đọc bytes lúc giữ transaction. Không tuyên bố PDF đã được quét virus hoặc kỹ năng đã xác minh. NFR p95 cần đo riêng; chưa đo không ghi đạt.

M2 không giữ student_code có thể sửa, không sở hữu auth/application tables. Danh mục demo do M2 quản, versioned JSON để M3/M5 dùng chung. Bản triển khai có harness Development-only; JWT/tokenVersion và application policy thật do M1/M4 cung cấp.

## Điều kiện hoàn thành phần TV2 theo phạm vi người dùng chốt

M2 có UI/API/SQL Server/file storage thật, đầy đủ validation, quota, ownership, version và transaction; build/lint/test đạt. Có ports/DTO, CvPicker, shared shell/forms, adapter phát triển, fixtures, hướng dẫn chạy và khung ghép rõ ràng. Source ZIP không chứa cấu hình bí mật hoặc dependencies đã cài. Theo yêu cầu người dùng, nối M1/M3/M4/M5 thật và nghiệm thu hệ thống chung không thuộc nhiệm vụ TV2 trong gói này.

Review/PR/SHA, migration chain chung và E2E năm module là công việc của nhóm sau khi nhận gói. RTM giữ đúng evidence đã chạy, không tự điền chữ ký hoặc đánh PASS cho module khác. Khảo sát chỉ có kế hoạch/bộ câu hỏi, chưa có người trả lời thực tế; không bịa dữ liệu.

## Mở rộng người dùng yêu cầu ngày 14/12/2026

| Mã | Hành vi bổ sung |
| --- | --- |
| M2-P06 | Năm học 1–4 và Khác; ghi chú Khác không bắt buộc, tối đa 100 ký tự; nhận năm 5–8 từ client cũ |
| M2-P07 | 34 tỉnh/thành; chọn tỉnh trước khu vực; lưu nhiều địa điểm, kiểm quan hệ cha-con, toàn tỉnh hoặc không giới hạn |
| M2-C09 | Bỏ lưu trữ CV owner; tối đa 3 active, version/transaction; giữ bytes/history, không tự default |

Chi tiết schema/semantics: [bản cập nhật 2.1](PROFILE-CV-UPDATE-2.1.md).

## Mở rộng người dùng yêu cầu ngày 15/12/2026

| Mã | Hành vi |
| --- | --- |
| M2-P08 | Tự lưu nháp local theo owner, 30 ngày; khôi phục/bỏ chủ động, stale warning; xóa khi lưu thành công; lỗi storage không chặn API |
| M2-C10 | Tên hiển thị <=100 và ghi chú riêng <=1000; nullable để xóa, owner/version/transaction; không sửa PDF/history/default; không truyền metadata riêng qua CvRef/onLoaded M4 |
| M2-U06 | Xem trước biểu mẫu đang sửa; nhãn chưa lưu, danh tính/catalog/preferences/CV mặc định; responsive/keyboard; không tự save hay chia sẻ |

Chi tiết [PROFILE-TOOLS-2.2](PROFILE-TOOLS-2.2.md).
