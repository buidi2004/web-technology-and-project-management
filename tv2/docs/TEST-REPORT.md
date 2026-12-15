# Báo cáo kiểm thử TV2/M2 2.2.1 — SQL Server

Ngày cập nhật: **2026-12-15**, múi giờ Việt Nam. Tổng **197 ca đạt**, 0 ca thất bại/skip ở bộ nghiệm thu hiện tại. Không cộng contract/audit/coverage/fresh build vào số ca test.

| Nhóm | Kết quả thực tế | Evidence |
| --- | --- | --- |
| Backend/API/DB SQL Server thật | 91/91 PASS | [SQL Server TRX](evidence/sqlserver/m2-api.trx), [log](evidence/backend-sqlserver-check.log) |
| Vitest frontend/component/client | 68/68 PASS | [vitest.json](evidence/vitest.json) |
| Playwright | 38 PASS, 0 FAIL/SKIP/FLAKY | [playwright.json](evidence/playwright.json) |
| Coverage M2 lines | 92.67% (493/532) | [Cobertura](evidence/sqlserver/coverage.cobertura.xml), [coverage.json](evidence/coverage.json) |
| Coverage M2 branches | 72.76% (211/290) | Cùng Cobertura; không đặt ngưỡng hoặc suy ra không còn bug |
| Contract/fixtures | 12 operations, 7 fixtures, 4 catalogs PASS | [contracts.json](evidence/contracts.json) |
| Frontend build + lint | PASS | [build](evidence/frontend-build.log), [lint](evidence/frontend-lint.log) |
| NuGet audit, gồm transitive | 0 advisory findings; locked restore không tắt audit/warnings-as-errors | [JSON](evidence/nuget-audit.json), [restore log](evidence/nuget-sqlserver-audit.log), [summary](evidence/nuget-audit-summary.json) |
| npm audit dev + prod | 0 advisory findings ở lần chạy cuối | [npm-audit.json](evidence/npm-audit.json) |
| Release guard | Frontend từ chối DevAuth=true; DevHost từ chối Production/Integration (xUnit) | [frontend guard](evidence/frontend-release-guard.log), SQL Server TRX |
| Word gốc | SHA256 giữ nguyên cả hai file | [original-word-integrity.json](evidence/original-word-integrity.json) |
| Fresh ZIP smoke | PASS: npm ci, frontend build/tests và locked backend build | [fresh-package.json](evidence/fresh-package.json) |

## Môi trường và phạm vi đo

SDK 10.0.405; runtime/ASP.NET Core/EF Core/SqlServer/Mvc.Testing 10.0.16. SQL Server 2022 Developer trong Docker Linux, image pin digest; [phiên bản DB thực tế](evidence/sqlserver-version.log). Node 24.14.0; React 19.2.0, Router 7.18.7, TypeScript 5.9.3, Vite 7.3.8, Tailwind/plugin 4.3.5, radix-ui 1.8.1, Lucide 1.72.0, Vitest 4.1.12, Playwright 1.56.1 dùng Edge.

xUnit sử dụng API request, connection và SQL Server thật; mỗi fixture tạo m2_test_GUID riêng và xóa đúng DB nó tạo. Không dùng EF InMemory/SQLite thay FK, transaction, unique hoặc locking. Coverlet chỉ đo Students.dll (M2 library), không tính DevHost/tests; có bao gồm async state machines. Số phần trăm tính từ counters Cobertura, làm tròn 2 chữ số.

Playwright: 36 UI fixture cases ở 360/768/1366px; một live flow HTTP -> M2 API -> SQL Server -> private file; một Scalar case tải contract và render bằng local assets. Danh tính/reference adapters vẫn thuộc Development harness, chưa phải M1/M4 thật. Fixture UI PASS không thay thế DB/auth integration PASS.

## Các rủi ro nghiệp vụ đã rà soát

401/403/404 ownership, readonly studentCode, validation/catalog/dedup/null fields; FluentValidation trả ErrorDto/details và không ghi dữ liệu khi invalid. Create v0/v1, concurrent create khi profile chưa có, stale collections rollback, concurrent update. PDF giả qua extension/MIME/signature/parser, 5MiB đúng biên/+1 byte, quota 3 active và 50MiB tính archived với hai request thật đồng thời. Fixture 49MiB gồm nhiều metadata <=5MiB/CV, không giả một CV 49MiB.

Private PDF bytes/attachment/nosniff/no-store, DTO không fileKey/hash. Default không đổi CV đã tham chiếu. Archive giữ bytes và loại khỏi apply; referenced delete409; stale CV mutation; SQL FK NO ACTION vẫn chặn khi reference port sai và rollback version. Cleanup kiểm metadata, retry I/O và không starvation. Lock ports dùng transaction chung, nullable not-found và stream chỉ mở ngoài transaction. TimeProvider host được giữ. Upload bị ngắt/hủy không tạo metadata/file rác.

## Công nghệ và giao diện mới đã kiểm

SQL mapping uniqueidentifier/date/datetime2(6) UTC, numeric version giữ contract; UPDLOCK,HOLDLOCK account -> profile -> CV. SQL errors 547/1205/1222 được map tương ứng. Scalar phục vụ contract đã review, không sinh schema cạnh tranh, local JS assets và request OpenAPI 200 được browser kiểm. Restore đầu phát hiện PKCS 9.0.4 qua SqlClient; đã pin 10.0.16 và đồng bộ runtime/EF servicing, không bỏ qua cảnh báo.

Radix Dialog thay modal tự quản lý: focus trap/restore qua busy, Escape chỉ đóng lớp trên, preview trong picker không đổi selection và giữ scroll lock. Tailwind 4 và DTHU-compatible token bridge được build và kiểm ảnh. Preview private blob có abort/revoke/retry, active/archived; binary client auth/MIME/401. Dirty guard bảo vệ link/Back/beforeunload; checklist focus đúng trường và chuyển CV qua guard. Seed demo đã chạy lặp hai lần trên API SQL Server, không thêm trùng.

## Mở rộng 2.1 đã kiểm

Năm học Khác để trống/tùy chỉnh; dữ liệu năm 5–8 cũ; giới hạn ghi chú. Danh mục 34 tỉnh, 93 khu vực chọn lọc; đổi tỉnh reset khu vực đang soạn, lưu và tải lại các địa điểm, cấm tỉnh/khu vực không khớp; client cũ giữ khu vực của tỉnh còn lại. Bỏ lưu trữ CV giữ tệp/ngày tải/lịch sử, không tự default; chặn quota, ownership, role, stale/state; race restore/upload và hai restore không vượt 3 active hoặc tăng version hai lần. Xem PROFILE-CV-UPDATE-2.1.md.

## Mở rộng 2.2 đã kiểm

Nháp local riêng từng owner: reload/recovery/discard, stale draft explicit review, clear sau API save, expiry/corrupt/unknown fields và storage failure. RequireStudent cung cấp owner M1 và remount khi đổi tài khoản. Owner CV metadata active/archived/referenced: null/limits/required/ownership/auth/stale/concurrent; bytes/hash/history/default giữ nguyên. CvRef C# và CvPicker.onLoaded không lộ tên/ghi chú riêng. Preview đọc form hiện tại, nhãn chưa lưu, không gọi save và không hiện metadata riêng; desktop/mobile và Escape giữ nội dung. Xem PROFILE-TOOLS-2.2.md.

## Rà soát 2.2.1 trước GitHub

Đã sửa và kiểm thử hồi quy: xóa nháp khi hoàn tác mọi sửa đổi về baseline; so sánh skills/provinces/modes/locations như tập hợp để thứ tự lựa chọn không tạo false dirty. Luồng browser xác nhận undo rồi reload không làm sống lại dữ liệu đã bỏ. PDF live flow kiểm magic/size/type của blob mà iframe thật sử dụng, cùng status/cache/nosniff của request hoàn tất; không đọc nhầm probe bị StrictMode hủy. Có unit test cho StrictMode abort-first/render-active. Source M2 được đóng gói riêng dưới tv2/ khi đưa lên branch TV2 từ TV4; chưa gộp nghiệp vụ các module khác.

## Minh chứng giao diện

- ui-profile-ui-{1366,768,360}.png, ui-cvs-ui-{1366,768,360}.png, ui-preview-ui-{1366,768,360}.png: HTTP fixture, kiểm UI.
- profile-preview-ui-{1366,768,360}.png: bản tóm tắt hồ sơ từ form chưa lưu; profile-preview-layout.log kiểm lại bố cục trên 3 viewport, không cộng thêm vào tổng test.
- location-preferences-ui-{1366,768,360}.png và cv-restore-ui-{1366,768,360}.png: luồng mới và kiểm overflow.
- [live-m2-cvs.png](evidence/live-m2-cvs.png), [live-m2-preview.png](evidence/live-m2-preview.png): API/SQL Server thật, dữ liệu hư cấu.
- [scalar-sqlserver.png](evidence/scalar-sqlserver.png): Scalar render contract hiện hành. PDF plugin native được xem bằng ảnh; test DOM kiểm bytes/blob/lifecycle, không đọc nội dung trong plugin.

## Bảo toàn và giới hạn

Hai Word gốc, ZIP MySQL 1.1, volume m2_mysql và storage .local/cvs được bảo toàn. SQL Server sử dụng volume và .local/cvs-sqlserver riêng, không tự import hoặc xóa dữ liệu cũ. Công nghệ mới có TECHNOLOGY-UPDATE và SQLSERVER-MIGRATION. Source/dependencies/output và Docker data đang ở D; không tắt Windows Application Control. SDK mới dùng official image khỏe, không cần workaround SDK mount cũ.

Gói M2 và khung ghép đã được kiểm riêng. Chưa chạy: JWT/tokenVersion/allowlist M1 thật, policy application download và M4 apply thật, M5 matching, migration chain/rollback chung TV1, E2E đủ năm module, fresh install hai máy, PR/review/sign-off của nhóm. Chưa đo p95. Khảo sát thực tế 0 người; có kế hoạch/câu hỏi. Source đã được đẩy lên nhánh TV2; PR/review độc lập vẫn chờ nhóm. CI riêng chạy trên GitHub Actions (runner ubuntu-24.04 để tương thích Playwright 1.56.1); trạng thái thực thi xem workflow TV2 M2 build and tests trên repository, không suy ra từ PASS cục bộ. Những mục này không được đánh PASS hoặc biến thành phần việc TV2 ngoài phạm vi người dùng chốt.

Contract verification kiểm schema fixtures, internal refs, response structure và catalogs; chưa thay full OAS meta-schema lint/consumer sign-off. Test pass và coverage không bảo đảm zero bug, PDF đã quét virus hoặc an toàn tuyệt đối. Các file root m2-api.trx/backend-check.log/diagnostic.trx là lịch sử MySQL; kết quả hiện hành chỉ lấy sqlserver/m2-api.trx và summary.json.

## Kiểm tra ZIP sạch

PASS trên cùng máy: npm ci bằng lockfile, build frontend, 68 test frontend và build backend/tests bằng locked restore trong Docker. SDK/NuGet cache được tái sử dụng. Fingerprint application source trong fresh-package.json được đối chiếu với ZIP cuối; docs/evidence có thể được cập nhật sau smoke. Không phải nghiệm thu trên hai máy.

