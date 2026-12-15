# InternHub — TV2/M2 2.2.1 · SQL Server

Gói phát triển Hồ sơ sinh viên và CV của TV2. Nghiệp vụ theo hai Word gốc; công nghệ được cập nhật theo yêu cầu người dùng ngày 13/12/2026: .NET 10, EF Core 10, SQL Server 2022, Tailwind 4/Radix, FluentValidation, Scalar và coverage. Hai file Word được giữ nguyên.

Đọc [HANDOVER](docs/HANDOVER.md), [INTEGRATION](docs/INTEGRATION.md), [TECHNOLOGY-UPDATE](docs/TECHNOLOGY-UPDATE.md) và [TEST-REPORT](docs/TEST-REPORT.md).

## Phạm vi

M2 chạy thật trên UI/API/SQL Server/private file storage, kèm ports/DTO, adapters Development, catalog/fixtures, CvPicker, preview, shared forms và khung ghép. Nối M1/M3/M4/M5 thật thuộc nhóm nhận bàn giao; không phải yêu cầu TV2 thực hiện trong gói này. Không clone/copy repository tham khảo và không đưa bản backend/frontend thứ hai vào repository nhóm.

## Chạy phát triển

Yêu cầu Docker Desktop Linux containers và Node >=22.12. SDK native chỉ cần nếu chọn -Native: 10.0.405. Compose dùng image SDK 10.0.405, runtime 10.0.16; EF Core/SqlServer/Mvc.Testing 10.0.16. Các package và npm dependencies có lockfiles.

    ./scripts/setup-dev.ps1
    ./scripts/run-dev.ps1 -Module M2 -UseFakes
    # Terminal thứ hai:
    $env:VITE_ENABLE_DEV_AUTH='true'
    npm --prefix web run dev

UI: http://127.0.0.1:5173/student/profile; kho CV: /student/cvs. API: http://127.0.0.1:5082/api/v1; Scalar: http://127.0.0.1:5082/scalar/; contract: /openapi/v1.json. SQL Server M2 riêng: 127.0.0.1,33433, database m2_development. Đợi /health trả database=SQL Server trước khi seed/test.

setup-dev tạo mật khẩu ngẫu nhiên trong .env (không commit), khởi động SQL Server, locked restore trong Docker và npm ci. Nếu cần ghi caches/output sang D, đặt M2_RUNTIME_ROOT=D:/thu-muc-runtime-rieng trong .env trước setup; npm cache và NuGet/artifacts đều dùng vị trí đó. Không cần junction hoặc SDK workaround của máy bàn giao.

DevAuth chỉ trong Development. Danh tính demo 1 và 2: 10000000-0000-0000-0000-000000000001 / ...0002. X-Dev-User là header harness; OpenAPI mô tả JWT của host tích hợp, khi thử API bằng Scalar trên harness cần thêm header X-Dev-User vào request. Chạy ./scripts/seed-demo.ps1 để tạo hồ sơ/CV hư cấu; chạy lại không nhân bản hoặc ghi đè dữ liệu đang có.

## Kiểm tra

    ./scripts/test-module.ps1
    # Khi API và Vite đang chạy:
    $env:M2_LIVE='true'
    npm --prefix web run test:e2e

Playwright mặc định dùng Edge đã cài. CI dùng Chromium. Backend test mở database m2_test_GUID riêng trên SQL Server thật và chỉ xóa DB nó tạo. Coverlet xuất Cobertura cho thư viện M2; không loại logic async khỏi coverage. Xem TEST-REPORT để lấy số liệu thực tế.

Build production từ chối VITE_ENABLE_DEV_AUTH=true; entry standalone production hiển thị hướng dẫn tích hợp. Host nhóm import các component/pages M2 và auth thật; DevHost tự từ chối khởi động ngoài Development.

## Dữ liệu và bàn giao

SQL Server dùng volume m2_sqlserver và private storage .local/cvs-sqlserver. Volume MySQL và .local/cvs của bản trước được bảo toàn, không tự chuyển dữ liệu hoặc xóa. Bản ZIP MySQL 1.1 được giữ riêng trong delivery để đối chiếu. Chuyển dữ liệu hiện có vào schema chung phải theo SQLSERVER-MIGRATION.md.

Tạo gói: ./scripts/package-handover.ps1; kiểm tra: node scripts/verify-package.mjs. ZIP có manifest SHA-256, loại .env, .local, node_modules/bin/obj/dist và override cục bộ. Các file quan trọng: api/Modules/Students, api/SharedContracts, api/Infrastructure, web/src/features/students, web/src/shared, contracts/v1, contracts/catalogs, docs và tests.

## Mở rộng 2.1 — ngày 14/12/2026

Đã thêm Năm 1–4/Khác với ghi chú tùy chọn, địa điểm tỉnh → thành phố/khu vực (34 tỉnh, 93 khu vực chọn lọc), và Bỏ lưu trữ CV có kiểm quota/ownership/version. Xem [chi tiết contract, nâng cấp DB và phân công](docs/PROFILE-CV-UPDATE-2.1.md). Hai Word gốc giữ nguyên.

## Mở rộng 2.2 — ngày 15/12/2026

Đã thêm tự lưu/khôi phục/bỏ nháp theo tài khoản trên trình duyệt; tên hiển thị và ghi chú riêng CV; xem trước hồ sơ từ biểu mẫu hiện tại. Có nâng cấp SQL bổ sung, OwnerCvDto riêng và hướng dẫn auth context/logout để ghép M1. Xem [chức năng và contract 2.2](docs/PROFILE-TOOLS-2.2.md). Shared CvRef/ports và hai Word gốc giữ nguyên.

## Bản rà soát 2.2.1 trước khi đưa lên GitHub

Đã sửa việc nháp còn lại sau khi hoàn tác toàn bộ và so sánh các tập lựa chọn không phụ thuộc thứ tự; có test hồi quy. Source đầy đủ được bàn giao trong tv2/ trên nhánh TV2, tách với ứng dụng TV4. Xem [hướng dẫn GitHub](docs/GITHUB-HANDOVER.md) và TEST-REPORT.md.
