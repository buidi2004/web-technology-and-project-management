# BÁO CÁO NGHIỆM THU & KIỂM THỬ E2E — THÀNH VIÊN 4 (BA-TV4)
## Phân hệ Cổng thông tin DThU (Portal), Kho Tệp dùng chung (`FileService`), Biểu mẫu (`FormTemplates`) & Nhật ký kiểm toán (`AuditLogs`)

> **Dự án:** Hệ thống Quản lý Thực tập — Trường Đại học Đồng Tháp (DThU)  
> **Người thực hiện gốc (BA-TV4):** Nguyễn Phi Long (`0023411981@student.dthu.edu.vn` — tích hợp vào `develop` tại `38bcca6`)  
> **Đợt rà soát, sửa lỗi, tối ưu & kiểm thử E2E SQL Server 2022:** 26/12/2026 (nhánh `develop`, phạm vi Backend + Frontend Web, không mở rộng Mobile)  
> **Trạng thái:** ✅ **Hoàn thành & nghiệm thu E2E SQL Server 2022 thật (`41/41 PASS`, `213/213` xUnit, `0` lỗi lint/build)**  
> **Đặc tả đối chiếu:** [BA_ThanhVien4.md](../ba/BA_ThanhVien4.md) · [BA_He_thong_Quan_ly_Thuc_tap.md](../../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.5)

---

## 0. Tổng hợp nghiệm thu toàn diện (100% số liệu đo thật)

| Lớp kiểm chứng | Phạm vi & Công cụ | Kết quả đo thật | Ghi chú |
|---|---|---|---|
| **Backend Build (`Release`)** | `dotnet build backend/Internship.slnx --configuration Release --no-restore` | ✅ **0 Warning, 0 Error** | Biên dịch sạch cả `Domain`, `Application`, `Infrastructure`, `Api`, `UnitTests` |
| **Backend Unit & Service Tests** | `dotnet test backend/Internship.slnx --configuration Release --no-build` | ✅ **213/213 PASS** (`20` Domain + `193` Application) | Gồm **36** ca kiểm thử BA-TV4 (`PortalAndFileServiceTests` + `PortalSeederTests`, có `LocalFileStorage` đĩa thật & `PublicPortalCache`) |
| **E2E HTTP + SQL Server 2022 thật** | `Internship.Api` (`Release`, `:5099`) + container `internship-sqlserver` (`Internship_E2E_BATV4`) + `LocalFileStorage` + dữ liệu seed DThU | ✅ **41/41 PASS** | Kiểm tra đầy đủ Portal CRUD, RBAC, anti-IDOR, XSS `ImageUrl`, CORS `Content-Disposition`, `SHA-256`, xóa tệp vật lý `404`, UTF-8 `NVARCHAR`, lọc `AuditLogs` |
| **Audit dữ liệu thật `PortalSeed`** | `dthu_portal_seed.json`, `dthu_jobs_seed.json`, `frontend/public/images/` | ✅ **0 ảnh thiếu, 0 trùng lặp** | `64` tin tức (4 nhóm), `60` ảnh (4 nhóm), `234` DN xác thực, `304` tin mở, `12` giảng viên, `5` biểu mẫu seed |
| **Hiệu năng `GET /api/public/portal`** | `curl` + `PublicPortalCache` (TTL 30s, `SemaphoreSlim`, tự invalidate khi Admin CRUD) | ✅ **Cold `312 ms` → Warm `25.8 – 34.7 ms`** | Giảm ~10× độ trễ khi hit cache, 0 truy vấn SQL lặp lại trong cửa sổ TTL; payload hiện tại `460,573 B` raw / `130,239 B` gzip |
| **Frontend Web Lint & Build** | `cd frontend && npx oxlint src && npm run build` | ✅ **0 Error** (`tsc -b && vite build` `1.06s`) | Đồng bộ `/app/noi-dung`, `/app/bieu-mau`, `/app/nhat-ky-he-thong`, tải tệp qua `Content-Disposition` |
| **Docs & Mermaid Integrity** | Script `docs-check` từ [ci.yml](../../.github/workflows/ci.yml) | ✅ **PASS 100%** | Toàn bộ liên kết tương đối, UTF-8 và sơ đồ Mermaid hợp lệ |

---

## Phần A — Kiến trúc Kho Tệp, Biểu mẫu, AuditLogs & Portal Cache

```mermaid
flowchart LR
    CL["Web Client (localhost:5173)"] -->|"POST /api/files?category=..."| FS["FileService.UploadAsync<br/>(8 Category · BoundedReadStream · SHA-256)"]
    FS --> ST[("LocalFileStorage<br/>(Xóa tệp dở khi lỗi)")]
    CL -->|"GET /api/files/{id} + JWT"| AUTHZ{"FileService.OpenWithContentTypeAsync<br/>(Chống IDOR · 404 khi mất tệp)"}
    AUTHZ -- "Hợp lệ" --> DL["Stream + Content-Type + Content-Disposition<br/>(CORS WithExposedHeaders)"]
    AUTHZ -- "Trái quyền" --> DENY["HTTP 403 ForbiddenException"]
    PUB["GET /api/public/portal"] --> CACHE{"PublicPortalCache<br/>(TTL 30s · SemaphoreSlim)"}
    CACHE -- "Miss / Expired" --> DB[("SQL Server 2022<br/>PortalNews · GalleryPhotos · Companies")]
    CACHE -- "Hit" --> FAST["Trả dữ liệu (~26 ms)"]
    ACT["Admin CRUD Tin tức / Ảnh / Biểu mẫu"] -->|"Invalidate() + Notifier.Audit()"| AUD[("Bảng AuditLogs bất biến (BR-16)")]
    AUD -->|"GET /api/admin/audit-logs?action=&entityType=&entityId="| UI_AUD["AdminAuditPage (/app/nhat-ky-he-thong)"]
```

> **Mô tả kiến trúc (Text fallback):** Mọi tệp tải lên qua `POST /api/files` được làm sạch tên tệp (`Path.GetFileName`), kiểm tra 8 `category` (`cv`, `acceptance`, `log`, `report`, `proposal`, `evaluation`, `company`, `form`), bọc `BoundedReadStream` chặn ghi quá dung lượng tối đa ngay cả khi giả mạo `length`, dọn sạch tệp dở nếu ghi thất bại, băm `SHA-256` và lưu metadata xuống SQL Server. Khi tải xuống qua `GET /api/files/{id}`, `FileService` kiểm tra quyền đa vai trò (anti-IDOR), trả `404` nếu tệp vật lý đã mất trên đĩa, và gửi kèm `Content-Type` cùng `Content-Disposition` (được CORS expose để trình duyệt lưu đúng đuôi `.docx`/`.pdf`/`.png`/`.jpg`). Trang công khai `GET /api/public/portal` đi qua `PublicPortalCache` (TTL 30s, chống cache stampede bằng `SemaphoreSlim`) và bị xóa ngay mỗi khi Admin thêm/sửa/xóa tin tức hoặc ảnh. Toàn bộ thao tác quản trị ghi bất biến vào `AuditLogs` (`BR-16`).

---

## Phần B — Danh sách 7 lỗi thật đã phát hiện & khắc phục triệt để

| # | Mức độ | Tệp bị ảnh hưởng | Lỗi thực tế phát hiện | Cách khắc phục đã áp dụng & kiểm chứng |
|---|---|---|---|---|
| 1 | **Cao** | [ApiServiceCollectionExtensions.cs](../../backend/src/Internship.Api/Extensions/ApiServiceCollectionExtensions.cs) · [api.ts](../../frontend/src/lib/api.ts) · [AdminFormsPage.tsx](../../frontend/src/features/admin/AdminFormsPage.tsx) | CORS chưa expose `Content-Disposition`; `slugFileName()` tìm đuôi tệp trên `/api/files/{guid}` (không có đuôi) nên **mọi biểu mẫu `.docx` tải về đều bị ép đổi thành `.pdf`**. | Thêm `.WithExposedHeaders("Content-Disposition")` cho CORS; sửa `api.downloadFile()` đọc filename/extension từ `Content-Disposition` và fallback theo `Content-Type`; bỏ ép `.pdf` trong `AdminFormsPage.tsx`. Đã xác nhận `CORS 01 PASS` trên HTTP thật. |
| 2 | **Cao** | [AuditLogPage.tsx](../../frontend/src/features/admin/AuditLogPage.tsx) | Khi Admin lọc theo `Action` hoặc `EntityType`, giao diện vẫn trộn toàn bộ dữ liệu tổng hợp phía client (`state.applications/logs/reports/evaluations/certificates`) vào bảng và file CSV; lỗi API bị nuốt im lặng. | Khi có `actionFilter` hoặc `entityTypeFilter`, chỉ hiển thị đúng dữ liệu máy chủ (`remoteEntries`) từ `GET /api/admin/audit-logs`; hiện thông báo lỗi rõ ràng nếu tải thất bại. |
| 3 | **Trung bình** | [AdminPortalPage.tsx](../../frontend/src/features/admin/AdminPortalPage.tsx) | `submitNews()` và `submitPhoto()` không `await` (`runMutation` rethrow khi lỗi) và luôn đóng dialog ngay, gây mất bản nháp và unhandled promise rejection. | Chuyển sang `async/await`, thêm trạng thái `savingNews`/`savingPhoto` chặn gửi trùng, chỉ đóng dialog khi lưu thành công, bắt lỗi cho nút ẩn/hiện/xóa. |
| 4 | **Cao (Bảo mật)** | [PortalService.cs](../../backend/src/Internship.Application/Services/PortalService.cs) | `CreateNewsAsync`, `UpdateNewsAsync`, `CreatePhotoAsync`, `UpdatePhotoAsync` chưa kiểm tra scheme của `ImageUrl`, cho phép lưu `javascript:...`, `data:text/html,...`, `/images/../...`. | Thêm `NormalizeImageUrl(...)` chỉ chấp nhận `/images/...` (không có `..`), `http://` hoặc `https://`, chặn ký tự điều khiển. Đã xác nhận `400` cho cả News và Gallery trong unit test và SQL Server E2E. |
| 5 | **Trung bình** | [FileService.cs](../../backend/src/Internship.Application/Services/FileService.cs) · [LocalFileStorage.cs](../../backend/src/Internship.Infrastructure/Storage/LocalFileStorage.cs) | Upload giả mạo `length` nhỏ hơn stream thực tế sẽ ghi tệp quá dung lượng xuống ổ đĩa rồi mới ném lỗi (rò rỉ tệp rác); xóa tệp vật lý khiến API trả `500 FileNotFoundException`. | Bọc `BoundedReadStream(content, rule.Max)` trong `FileService.UploadAsync`, xóa tệp dở trong `catch` của `LocalFileStorage.SaveAsync`, ánh xạ `FileNotFoundException`/`DirectoryNotFoundException` sang `NotFoundException` (`404`). Đã xác nhận bằng đĩa thật (`FILES 04`, `FILES 07 PASS`). |
| 6 | **Thấp–TB** | [Endpoints.cs](../../backend/src/Internship.Api/Endpoints/Endpoints.cs) | `POST /api/files` bind `[FromQuery] string category` bắt buộc (thiếu trả lỗi framework thô) và kiểm tra `category == "company"` phân biệt hoa/thường. | Đổi `[FromQuery] string? category` để trả `400` tiếng Việt sạch (`Loại tệp không hợp lệ`), so sánh `company` với `StringComparison.OrdinalIgnoreCase`. Đã xác nhận `FILES 01`, `FILES 05 PASS`. |
| 7 | **Trung bình (UX dữ liệu thật)** | [AdminFormsPage.tsx](../../frontend/src/features/admin/AdminFormsPage.tsx) | 5 dòng `FormTemplates` seed sẵn trên SQL Server đều có `FileUrl = "/tin-tuc"` và category riêng (`Đăng ký thực tập`, `Báo cáo học thuật`, `Theo dõi tiến độ`, `Đánh giá Rubric`), nhưng nút luôn ghi *"Tải tệp biểu mẫu"* và dropdown lọc thiếu các category này. | Nạp động `availableCategories` từ `remoteForms` vào dropdown lọc và hiển thị nhãn *"Mở trang hướng dẫn"* khi `fileUrl` không bắt đầu bằng `/api/files/`. |

### Tối ưu hiệu năng đã triển khai
- **`PublicPortalCache`** ([PortalService.cs](../../backend/src/Internship.Application/Services/PortalService.cs) · [DependencyInjection.cs](../../backend/src/Internship.Application/DependencyInjection.cs)): Cache singleton trong bộ nhớ TTL `30s`, chống cache stampede bằng `SemaphoreSlim`, tự động `Invalidate()` (kèm version guard chống race condition) trên mọi thao tác `Create/Update/Delete` của `PortalNews` và `GalleryPhoto`.
- **Số liệu đo thực tế trên SQL Server 2022 (`GET /api/public/portal`, `gzip`):** Cold `312.0 ms` → Warm `34.7 ms`, `29.0 ms`, `25.8 ms`, `26.8 ms`.

---

## Phần C — Ma trận kết quả kiểm thử E2E HTTP + SQL Server 2022 (`41/41 PASS`)

| Nhóm kiểm thử | Kịch bản chính đã chạy trên SQL Server 2022 thật | Kết quả |
|---|---|---|
| **Auth & Dữ liệu seed (`AUTH`, `PORTAL 01–07`)** | Đăng nhập `admin`, `sv001`, `sv002`, `gv001`, `hr@fpt-demo.vn`, `careers@vng-partner.vn`; kiểm chứng `64` tin tức, `60` ảnh, `234` DN, `304` tin mở, `12` GV; đối chiếu số dòng trực tiếp bằng `sqlcmd`; `0` ảnh thiếu trong `frontend/public/images/`; giữ đúng Unicode tiếng Việt `NVARCHAR`. | ✅ **8/8 PASS** |
| **RBAC & Chống XSS (`RBAC`, `XSS`)** | `Student`, `Lecturer`, `Company` bị chặn `403` khỏi `/admin/news`, `/admin/gallery`, `/admin/audit-logs`; `Anonymous` nhận `401`; `Student` bị chặn `403` khỏi `POST /api/forms`; từ chối `javascript:`, `data:text/html`, `/images/../appsettings.json` (`400`). | ✅ **8/8 PASS** |
| **Vòng đời Portal & Gallery (`PORTAL 08–12`, `GALLERY 01–02`)** | Tạo tin nháp (`IsPublished=false`) → ẩn khỏi public → cập nhật/xuất bản → hiện ngay (chứng minh cache invalidate) → xác nhận `NVARCHAR` SQL Server → xóa khỏi public; tạo/ẩn/xóa ảnh thư viện. | ✅ **7/7 PASS** |
| **Kho tệp, CORS & Anti-IDOR (`FILES 01–07`, `FORMS 01–04`, `IDOR 01–02`, `CORS 01`)** | Thiếu `?category` → `400`; `.exe`/`0 byte`/`CV > 5 MB`/PDF giả magic byte → `400` không rác trên đĩa; `?category=COMPANY` ẩn danh → `200`; upload `.docx` kiểm tra `SHA-256`; chặn `403` SV tải form chưa công bố và chặn `sv2`/`FPT` tải CV riêng `sv1`; chặn `400` gắn tệp `cv` làm `form`; tải `.docx` có `Origin: http://localhost:5173` expose `Content-Disposition` & đúng byte/MIME; xóa tệp vật lý trả `404`; tên tệp `../../evil.pdf` được làm sạch thành `evil.pdf`. | ✅ **14/14 PASS** |
| **AuditLogs `BR-16` & Perf (`AUDIT 01–03`, `PERF 01`)** | Đủ 3 bản ghi `CreatePortalNews`/`UpdatePortalNews`/`DeletePortalNews`; lọc không phân biệt hoa/thường `action` + `entityType`; `pageSize=150` hoạt động sạch; thử SQLi `' OR 1=1--` và `entityId=not-a-guid` trả `200 total=0`; độ trễ `/api/public/portal` `53.8 ms` (`< 1000 ms`). | ✅ **4/4 PASS** |

---

## Phần D — Phạm vi chưa kiểm chứng / khuyến nghị tiếp theo

Để đảm bảo trung thực tuyệt đối với phạm vi đã chạy thật:
- **Không mở rộng Mobile** trong đợt này theo yêu cầu; các kiểm tra trên thiết bị Android/iOS thật và camera quét QR chưa thực hiện.
- **Playwright bấm UI trực tiếp trên trình duyệt thật** cho 3 trang `/app/noi-dung`, `/app/bieu-mau`, `/app/nhat-ky-he-thong` chưa chạy (đã kiểm tra build/lint + toàn bộ HTTP API thật).
- **Qdrant (`:6333`) & Gmail SMTP** không nằm trong phạm vi BA-TV4 nên chưa bật/kiểm chứng trong phiên E2E này.
- **Tối ưu tiếp theo cho tải 500 CCU (BA-TV5):** Payload `GET /api/public/portal` hiện là **`460,573 B` raw / `130,239 B` gzip** vì trả toàn bộ `Content` của 64 bài viết và `Description` của 234 doanh nghiệp. Khuyến nghị giai đoạn sau tách endpoint chi tiết bài viết hoặc lược bỏ `content` khỏi payload tổng quan trang chủ để giảm băng thông.
- **5 biểu mẫu seed trong `DbSeeder.cs`:** Hiện trỏ về `/tin-tuc` thay vì tệp `.pdf`/`.docx` đính kèm sẵn. Đã xử lý đúng nhãn trên UI; khi triển khai chính thức, Giáo vụ nên tải lên 5 tệp `.pdf`/`.docx` thật qua `/app/bieu-mau`.
- **Ghi chú về script cũ:** File [acceptance_tv4.py](../../backend/tests/e2e/acceptance_tv4.py) trong repo là kịch bản cho **TV4 cũ (Thực tập & Theo dõi — nay là TV1)**, không phải BA-TV4.

---

## Phần E — Lệnh kiểm thử & tái lập nhanh

```bash
# 1. Backend (.NET 10): Build Release & chạy toàn bộ 213 Unit/Service Tests
dotnet build backend/Internship.slnx --configuration Release --no-restore
dotnet test backend/Internship.slnx --configuration Release --no-build --verbosity minimal

# 2. Frontend Web (React 19 + Vite 8): Kiểm tra oxlint & build Production
cd frontend && npx oxlint src && npm run build
```
