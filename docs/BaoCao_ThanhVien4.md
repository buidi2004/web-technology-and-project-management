# BÁO CÁO NGHIỆM THU — THÀNH VIÊN 4 (PHỤ TRÁCH: TV3 — NGUYỄN PHI LONG)
## Phân hệ Cổng thông tin DThU (Portal), Kho Tệp dùng chung, Biểu mẫu, AuditLogs & Ứng dụng Mobile Expo

> **Dự án:** Hệ thống Quản lý Thực tập — Trường Đại học Đồng Tháp (DThU)  
> **Thành viên thực hiện:** Nguyễn Phi Long (`0023411981@student.dthu.edu.vn` — Nhánh `feat/tv3-long`)  
> **Ngày hoàn thiện & nghiệm thu:** 17/12/2026 · **Trạng thái:** ✅ **Hoàn thành 100%**  
> **Đặc tả đối chiếu:** [BA_ThanhVien4.md](BA_ThanhVien4.md) · [BA_He_thong_Quan_ly_Thuc_tap.md](../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.5)

---

## 0. Tổng hợp nghiệm thu toàn diện

| Lớp kiểm chứng | Phạm vi & Công cụ | Kết quả | Điểm nhấn kỹ thuật |
|---|---|---|---|
| **Backend Unit Tests (Portal, File, Forms, Audit)** | [PortalAndFileServiceTests.cs](../backend/tests/Internship.Application.UnitTests/Portal/PortalAndFileServiceTests.cs) (`26`) + [PortalSeederTests.cs](../backend/tests/Internship.Application.UnitTests/PortalSeederTests.cs) (`2`) | ✅ **28/28 PASS** (`132/132` toàn Backend) | Bao phủ đủ `8` `category` tệp, ngưỡng biên `5/10/20 MB`, `SHA-256`, chặn IDOR chéo vai trò |
| **Dữ liệu thực tế DThU (`PortalSeed`)** | `dthu_portal_seed.json`, `dthu_jobs_seed.json`, `frontend/public/images/dthu/*` | ✅ **143/143 ảnh `200 OK`** | Idempotent 100%, `>= 45` bài viết (4 danh mục), `>= 45` ảnh (4 danh mục), `>= 100` DN, `>= 220` tin |
| **Frontend Web Lint & Build** | `npx oxlint src` + `tsc -b && vite build` | ✅ **0 Error** | Đồng bộ trực tiếp `/app/noi-dung`, `/app/bieu-mau` (`GET/POST /api/forms`), `/app/nhat-ky-he-thong` |
| **Mobile Expo SDK 58 Typecheck** | `mobile/` (`React Native 0.88` + `expo-router` + `expo-camera`) · `npx tsc --noEmit` | ✅ **0 Error** | Đăng nhập JWT 4 vai trò, xem đợt/hồ sơ/lịch họp/nhật ký/thông báo & quét QR `/api/public/verify` |
| **Docs & Mermaid CI Integrity** | Script `docs-check` từ [ci.yml](../.github/workflows/ci.yml) | ✅ **PASS 100%** | Toàn bộ liên kết tương đối, mã UTF-8 và sơ đồ Mermaid hợp lệ |

---

## Phần A — Kho Tệp dùng chung (`FileService`), Biểu mẫu (`FormTemplates`) & Nhật ký kiểm toán (`AuditLogs`)

### 1. Kiến trúc bảo mật luồng Tệp & Truy vết Kiểm toán (`BR-16`)

```mermaid
flowchart LR
    CL["Web / Mobile Client"] -->|"POST /api/files?category=..."| FS["FileService.UploadAsync<br/>(8 Category · Ext · MaxSize · SHA-256)"]
    FS --> ST[("LocalFileStorage + Bảng Attachments")]
    CL -->|"GET /api/files/{id} + JWT"| AUTHZ{"FileService.AuthorizeReadAsync<br/>(Chống IDOR đa vai trò)"}
    AUTHZ -- "Hợp lệ (Owner / Admin / Form / GVHD / DN liên quan)" --> DL["Stream tệp + MIME ContentType chuẩn"]
    AUTHZ -- "Trái quyền" --> DENY["HTTP 403 ForbiddenException"]
    ACT["Mọi thao tác quản trị & Portal"] -->|"Notifier.Audit(...)"| AUD[("Bảng AuditLogs bất biến - BR-16")]
    AUD -->|"GET /api/admin/audit-logs?action=&entityType="| UI_AUD["AdminAuditPage (/app/nhat-ky-he-thong)"]
```

> **Mô tả kiến trúc (Text fallback):** Mọi tệp tải lên qua `POST /api/files` được chuẩn hóa tên tệp, kiểm tra nghiêm ngặt theo 8 danh mục (`cv`, `acceptance`, `log`, `report`, `proposal`, `evaluation`, `company`, `form`), băm `SHA-256` và gắn `UploadedByUserId` (riêng `company` hỗ trợ `anonymousOk` phục vụ đăng ký đối tác mới). Khi tải xuống qua `GET /api/files/{id}`, `AuthorizeReadAsync` kiểm tra quyền sở hữu và quan hệ nghiệp vụ (Sinh viên, GVHD/GVPB, Doanh nghiệp tiếp nhận hồ sơ không phải `Draft`, Giáo vụ, hoặc biểu mẫu `form` công khai nội bộ) trước khi trả luồng dữ liệu kèm đúng MIME type.

### 2. Các hạng mục kỹ thuật đã hoàn thiện

| Thành phần | Tệp nguồn chính | Kết quả triển khai & Gia cố bảo mật |
|---|---|---|
| **Dịch vụ Kho tệp (`FileService`)** | [FileService.cs](../backend/src/Internship.Application/Services/FileService.cs) · [Endpoints.cs](../backend/src/Internship.Api/Endpoints/Endpoints.cs) | Kiểm chứng đủ 8 `category` (`5 MB` / `10 MB` / `20 MB`), chặn tệp rỗng `0 byte` và đuôi nguy hiểm (`.exe`, `.bat`); tự động suy diễn `ContentType` (`application/pdf`, `.docx`, `image/jpeg`, `image/png`); bổ sung `AuthorizeReadAsync` chặn triệt để lỗ hổng IDOR giữa các sinh viên và giữa các doanh nghiệp; mở `anonymousOk` riêng cho `category=company`. |
| **Quản lý Biểu mẫu (`FormTemplates`)** | [MiscServices.cs](../backend/src/Internship.Application/Services/MiscServices.cs) · [AdminFormsPage.tsx](../frontend/src/features/admin/AdminFormsPage.tsx) | Ràng buộc `AddFormAsync` chỉ nhận đính kèm thuộc `category = "form"`, ghi `UploadedByUserId` và tự động ghi `AuditLog("AddFormTemplate")`. Trên Web `/app/bieu-mau`, kết nối trực tiếp `GET /api/forms`, hộp thoại upload `.pdf`/`.docx <= 10 MB` (`POST /api/files?category=form` -> `POST /api/forms`) và tải tệp qua `api.downloadFile` kèm JWT. |
| **Nhật ký Hệ thống (`AuditLogs` — `BR-16`)** | [MiscServices.cs](../backend/src/Internship.Application/Services/MiscServices.cs) · [AuditLogPage.tsx](../frontend/src/features/admin/AuditLogPage.tsx) | Mở rộng `GET /api/admin/audit-logs` hỗ trợ lọc đồng thời theo `action` (không phân biệt hoa/thường), `entityType`, `entityId` và phân trang. Nâng cấp `AuditLogPage.tsx` đồng bộ bộ lọc máy chủ và phân loại chính xác toàn bộ nhóm sự kiện (`InternshipPeriod`, `Company`, `Evaluation`, `BlockchainRecord`, `FormTemplate`, `PortalNews`, `GalleryPhoto`). |

---

## Phần B — Cổng thông tin DThU (Portal), Tin tức, Thư viện ảnh & Dữ liệu thực tế

| Hạng mục | Tệp nguồn chính | Kết quả đạt được |
|---|---|---|
| **API & Dịch vụ Portal (10 API)** | [PortalService.cs](../backend/src/Internship.Application/Services/PortalService.cs) | `GET /api/public/portal` chỉ xuất bản tin tức (`PortalNews`), ảnh (`GalleryPhoto`) có `IsPublished = true` và doanh nghiệp `Verified`, tổng hợp thống kê thời gian thực; nhóm `GET/POST/PUT/DELETE /api/admin/news` và `/api/admin/gallery` kiểm tra dữ liệu đầu vào và ghi vết `AuditLogs` cho mọi thao tác biên tập. |
| **Giao diện Portal Boxed Layout** | [PublicLayout.tsx](../frontend/src/layout/PublicLayout.tsx) · [PublicPages.tsx](../frontend/src/features/public/PublicPages.tsx) · [NewsPages.tsx](../frontend/src/features/public/NewsPages.tsx) · [PortalShowcasePages.tsx](../frontend/src/features/public/PortalShowcasePages.tsx) · [AdminPortalPage.tsx](../frontend/src/features/admin/AdminPortalPage.tsx) | Áp dụng khung `Boxed Layout` chuẩn nhận diện Trường Đại học Đồng Tháp, giữ nguyên Hero Banner trang chủ, ẩn/hiện thanh điều hướng mượt khi cuộn trang, hỗ trợ ảnh nội tuyến `/images/dthu/crawl/*`, hộp xem ảnh phóng to (`PhotoLightboxDialog`) và trang quản trị CMS `/app/noi-dung`. |
| **Bộ dữ liệu DThU (`PortalSeed`)** | [DbSeeder.cs](../backend/src/Internship.Infrastructure/Persistence/DbSeeder.cs) · [PortalSeederTests.cs](../backend/tests/Internship.Application.UnitTests/PortalSeederTests.cs) | Kiểm chứng tự động `143/143` đường dẫn ảnh cục bộ tồn tại thật (`0` ảnh lỗi), `>= 45` tin tức phủ đủ 4 chuyên mục (*Tin tức, Thông báo, Sự kiện, Hội thảo*), `>= 45` ảnh thư viện phủ đủ 4 nhóm hoạt động, loại bỏ hoàn toàn chuỗi trích nguồn thô và đảm bảo tính Idempotent khi chạy `SeedAsync()` lặp lại. |

---

## Phần C — Ứng dụng Di động Mobile Expo (`mobile/`)

```mermaid
flowchart LR
    AUTH["LoginScreen & RegisterScreen<br/>(JWT SecureStore · 4 vai trò)"] --> HUB["ActivitiesScreen (4 Tab)<br/>Thực tập · Thông báo · Cổng DThU · Biểu mẫu"]
    HUB --> DET["ActivityDetailScreen<br/>(Hồ sơ · Điểm Rubric · Lịch họp · Nhật ký tuần)"]
    AUTH --> QR["ScanScreen (expo-camera)<br/>Quét QR & Đối chiếu SHA-256"]
    HUB --> QR
    DET --> QR
    QR -->|"GET/POST /api/public/verify"| API["Backend .NET 10 (:5000)<br/>& Polygon Amoy (ChainId 80002)"]
```

> **Mô tả kiến trúc Mobile (Text fallback):** Ứng dụng Expo SDK 58 (`mobile/src/`) lưu JWT an toàn qua `expo-secure-store`, tự động khôi phục phiên với `GET /api/me`, cung cấp giao diện 4 tab cho mọi vai trò (Đợt mở & Hồ sơ thực tập, Thông báo chưa đọc, Tin tức & Thống kê Cổng DThU, Biểu mẫu khoa), màn hình chi tiết lịch họp/nhật ký tuần/điểm thành phần và màn hình `ScanScreen` dùng `expo-camera` quét mã QR chứng nhận đối chiếu trực tiếp trên Blockchain Polygon Amoy (kèm liên kết mở giao dịch trên PolygonScan).

### Danh mục tệp Mobile Expo đã chuyển hóa hoàn chỉnh
- **Cấu hình & Kiểu dữ liệu:** [app.json](../mobile/app.json) (`Thực tập số DThU`), [config.ts](../mobile/src/lib/config.ts) (`EXPO_PUBLIC_API_URL` / Android `10.0.2.2:5000` / `localhost:5000`), [theme.ts](../mobile/src/lib/theme.ts), [types.ts](../mobile/src/api/types.ts), [format.ts](../mobile/src/lib/format.ts), [qr.ts](../mobile/src/lib/qr.ts).
- **Tầng gọi API REST/JWT:** [client.ts](../mobile/src/api/client.ts), [auth.ts](../mobile/src/api/auth.ts), [activities.ts](../mobile/src/api/activities.ts), [participations.ts](../mobile/src/api/participations.ts).
- **Màn hình & Điều hướng (`expo-router`):** [_layout.tsx](../mobile/src/app/_layout.tsx), [AuthContext.tsx](../mobile/src/features/auth/AuthContext.tsx), [LoginScreen.tsx](../mobile/src/features/auth/LoginScreen.tsx), [RegisterScreen.tsx](../mobile/src/features/auth/RegisterScreen.tsx), [ActivitiesScreen.tsx](../mobile/src/features/activities/ActivitiesScreen.tsx), [ActivityCard.tsx](../mobile/src/features/activities/ActivityCard.tsx), [ActivityDetailScreen.tsx](../mobile/src/features/activities/ActivityDetailScreen.tsx), [ScanScreen.tsx](../mobile/src/features/scan/ScanScreen.tsx).

---

## Phần D — Hướng dẫn Kiểm thử & Nghiệm thu nhanh

```bash
# 1. Backend (.NET 10): Build & chạy toàn bộ Unit Tests (gồm PortalSeederTests + PortalAndFileServiceTests)
dotnet build backend/Internship.slnx --configuration Release
dotnet test backend/Internship.slnx --configuration Release --no-build

# 2. Frontend Web (React 19 + Vite 8): Kiểm tra oxlint & đóng gói Production
cd frontend && npx oxlint src && npm run build

# 3. Mobile (Expo SDK 58 + React Native): Kiểm tra kiểu tĩnh TypeScript
cd mobile && npx tsc --noEmit
```

