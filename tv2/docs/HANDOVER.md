# Bàn giao TV2/M2 2.2.1 — SQL Server

Ngày cập nhật: 13/12/2026. Phạm vi: M2 đầy đủ và khung ghép cho nhóm, theo yêu cầu người dùng. Bộ công nghệ 2.0 đã thay bản MySQL 1.1 làm bản bàn giao hiện hành. Số liệu nghiệm thu thực tế xem TEST-REPORT và evidence/summary.json.

## Đã cung cấp

Hồ sơ, skills/preferences, danh tính chỉ đọc, catalog demo; PDF private upload/list/default/download/archive/delete; quota, immutable bytes, optimistic version, transaction và cleanup; owner usage API, preview active/archived, dirty navigation guard và checklist tương tác. Student/CV ports, fake/fixtures và CvPicker controlled cho TV4/M5. Có shared form/client/auth guard/shell/data-router routes.

SQL Server mapping/locking và FluentValidation hoạt động trong thư viện M2. DevHost cung cấp SQL Server harness, fake M1/M4 có release guard, Scalar/OpenAPI. UI dùng Tailwind 4/Radix/Lucide và DTHU-compatible tokens; không nhân đôi toàn bộ UI kit nhóm. Coverlet thu coverage M2, CI mẫu đã đổi sang SQL Server.

## File giao nhóm

| Nhóm | Đầu ra TV2 |
| --- | --- |
| TV1 | api/Students.csproj, IStudentsDbContext, ConfigureStudents, AddStudentsModule/MapStudentsModule, ErrorDto, locking/DI docs |
| TV4 | IStudentReadPort/ICvReadPort, IApplicationReadPort cần adapter, CvPicker, CvPreviewDialog, usage và CV immutable fixtures |
| TV5 | StudentMatch, catalogs, fixtures, studentRoutes/shared UI token bridge |
| QLDA | SRS, USE-CASES, SURVEY plan, TRACEABILITY, ISSUES-AND-DECISIONS, TECHNOLOGY-UPDATE và TEST-REPORT |

## Điều kiện ghép

TV1 hợp nhất vào AppDbContext/transaction/migration chain duy nhất; bổ sung auth/application FK NO ACTION. Nối JWT/account lock và reference port thật. Nếu main dùng Student/student thay STUDENT, map claims/policy thống nhất ở host; không chỉ thay frontend guard. Review prefix /api so với M2 /api/v1 và ErrorDto so với ProblemDetails cùng consumer. Giữ numeric expectedVersion nếu chưa duyệt thay wire contract. Hướng dẫn đầy đủ trong INTEGRATION.

Không đưa host/, DevAuth, dev_accounts/dev_cv_references, .env, .local hoặc fake ports vào release. Standalone App.tsx là entry demo; import module vào router/shell chung. Hai Word giữ nguyên; TECHNOLOGY-UPDATE ghi quyết định công nghệ mới của người dùng. Bản này chưa xác nhận đã merge repository nhóm hay nghiệm thu toàn hệ thống.

## Minh chứng và thông tin thực tế

M2 được kiểm thử trên SQL Server thật. TEST-REPORT ghi PASS/FAIL/coverage, audit và fresh ZIP build. Khảo sát thực tế vẫn 0 người; đã có kế hoạch/bộ câu hỏi, không bịa kết quả. Repository tham khảo đã đọc là buidi2004/web-technology-and-project-management main tại 92fbbb2; source hiện đã được đẩy lên nhánh TV2 trong thư mục tv2/ theo GITHUB-HANDOVER.md. PR/reviewer/ký nhận độc lập vẫn chờ nhóm sau review thật. Nối module thật không thuộc nhiệm vụ phát triển TV2 trong gói người dùng đã chốt.

## Mở rộng 2.1 — ngày 14/12/2026

Đã thêm Năm 1–4/Khác với ghi chú tùy chọn, địa điểm tỉnh → thành phố/khu vực (34 tỉnh, 93 khu vực chọn lọc), và Bỏ lưu trữ CV có kiểm quota/ownership/version. Xem [chi tiết contract, nâng cấp DB và phân công](PROFILE-CV-UPDATE-2.1.md). Hai Word gốc giữ nguyên.

## Mở rộng 2.2 — ngày 15/12/2026

Đã thêm tự lưu/khôi phục/bỏ nháp theo tài khoản trên trình duyệt; tên hiển thị và ghi chú riêng CV; xem trước hồ sơ từ biểu mẫu hiện tại. Có nâng cấp SQL bổ sung, OwnerCvDto riêng và hướng dẫn auth context/logout để ghép M1. Xem [chức năng và contract 2.2](PROFILE-TOOLS-2.2.md). Shared CvRef/ports và hai Word gốc giữ nguyên.

## Bản rà soát 2.2.1 trước khi đưa lên GitHub

Đã sửa việc nháp còn lại sau khi hoàn tác toàn bộ và so sánh các tập lựa chọn không phụ thuộc thứ tự; có test hồi quy. Source đầy đủ được bàn giao trong tv2/ trên nhánh TV2, tách với ứng dụng TV4. Xem [hướng dẫn GitHub](GITHUB-HANDOVER.md) và TEST-REPORT.md.
