# Cập nhật công nghệ TV2/M2 2.2

Ngày 13/12/2026. Căn cứ: người dùng yêu cầu cập nhật riêng TV2 theo bộ công nghệ đã thống nhất trong hội thoại. Đây là ghi nhận thay đổi trong gói TV2; không tự nhận là phê duyệt hay migration của toàn nhóm. Hai Word gốc không bị sửa.

| Phần | Bản 2.0 áp dụng |
| --- | --- |
| .NET | SDK 10.0.405; runtime/ASP.NET Core 10.0.16, nguồn Microsoft release metadata |
| ORM/provider | EF Core Relational/SqlServer/Mvc.Testing 10.0.16; bỏ Oracle MySQL provider |
| DB | SQL Server 2022, image official pin digest trong Compose; DB/volume riêng |
| Mapping | uniqueidentifier, nvarchar, date/DateOnly, datetime2(6) UTC; BIGINT version số giữ wire contract |
| Transaction | READ COMMITTED; UPDLOCK,HOLDLOCK theo thứ tự account -> profile -> CV; FK NO ACTION |
| Validation | FluentValidation 12.2.0; validation trước transaction, normalization sau validation; lỗi vẫn ErrorDto |
| API docs | Scalar.AspNetCore 2.21.0, local assets; phục vụ chính OpenAPI đã review, không tạo bản schema khác |
| PDF | Giữ PdfPig 0.1.13 và protected file storage |
| UI | Tailwind CSS/@tailwindcss/vite 4.3.5; radix-ui 1.8.1; Lucide 1.72.0 |
| UI kit | Token names/màu DTHU, data-slot conventions; shared Modal dùng Radix và utilities Tailwind; local feature CSS giữ bố cục M2 |
| Frontend | Giữ React 19.2.0, Router 7.18.7, TypeScript 5.9.3, Vite 7.3.8 vì tương thích peer dependencies mới |
| Tests | Giữ xUnit/Vitest/Testing Library/Playwright; thêm coverlet.collector 6.0.2 |

Không thêm framework backend thứ hai, mobile, blockchain, OTP, hoặc module ứng tuyển. API/DTO/CvRef/ports, limits 5MiB/3active/50MiB, immutable bytes, version và quyền M2 không đổi. Prefix mặc định /api/v1 giữ để không phá consumer hiện tại; TV1 có thể gắn reverse proxy/adapter hoặc thống nhất route mới với consumer khi ghép.

## Điểm vá dependency và kiểm chứng

Lần restore SQL Server đầu kéo PKCS 9.0.4 qua SqlClient, NuGet phát hiện hai advisory. Host pin System.Security.Cryptography.Pkcs 10.0.16 đã vá, đồng thời cập nhật toolchain/EF 10.0.16; không tắt audit hay hạ warning thành thông tin. Nguồn: https://github.com/advisories/GHSA-2fmv-rv2c-59x7 và https://github.com/advisories/GHSA-846f-f764-76mx.

Radix trả focus khi đóng theo lifecycle bất đồng bộ; regression tests đợi focus thật, kiểm modal lồng chỉ đóng lớp trên và scroll lock còn hiệu lực. Coverage bao gồm async state machines để số liệu phản ánh nghiệp vụ thật. Số PASS/coverage chỉ lấy từ evidence lần chạy cuối.

## Phối hợp nhóm

Host nhóm cần .NET/EF 10 đồng bộ, SQL Server AppDbContext chung, identity/reference adapters thật và UI token provider. Không mang EnsureCreated/DevAuth vào release. Tên namespace/entity trùng với main phải được TV1/owner hợp nhất; không tạo hai nguồn student profile cạnh tranh. Các thay đổi role, API prefix, ProblemDetails hoặc rowversion dạng bytes chưa được tự áp vào contract M2. Xem INTEGRATION và SQLSERVER-MIGRATION.

## Mở rộng 2.1 — ngày 14/12/2026

Đã thêm Năm 1–4/Khác với ghi chú tùy chọn, địa điểm tỉnh → thành phố/khu vực (34 tỉnh, 93 khu vực chọn lọc), và Bỏ lưu trữ CV có kiểm quota/ownership/version. Xem [chi tiết contract, nâng cấp DB và phân công](PROFILE-CV-UPDATE-2.1.md). Hai Word gốc giữ nguyên.

## Mở rộng 2.2 — ngày 15/12/2026

Đã thêm tự lưu/khôi phục/bỏ nháp theo tài khoản trên trình duyệt; tên hiển thị và ghi chú riêng CV; xem trước hồ sơ từ biểu mẫu hiện tại. Có nâng cấp SQL bổ sung, OwnerCvDto riêng và hướng dẫn auth context/logout để ghép M1. Xem [chức năng và contract 2.2](PROFILE-TOOLS-2.2.md). Shared CvRef/ports và hai Word gốc giữ nguyên.
