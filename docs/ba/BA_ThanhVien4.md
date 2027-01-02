# BA CHI TIẾT — THÀNH VIÊN 4
## Phân hệ Cổng thông tin (Portal), Kho Tệp, Biểu mẫu, AuditLogs & Dữ liệu DThU / Mobile

> Tài liệu này cụ thể hóa phần việc của **Thành viên 4** từ [BA_He_thong_Quan_ly_Thuc_tap.md](../../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.5), thuộc cơ cấu nhóm **5 thành viên**: **Thành viên 1 (Nhóm trưởng)** đã hoàn thành toàn bộ mã nguồn + báo cáo kết quả ([BA_ThanhVien1_NhomTruong.md](BA_ThanhVien1_NhomTruong.md) · [BaoCao_ThanhVien1_NhomTruong.md](../bao-cao/BaoCao_ThanhVien1_NhomTruong.md)); **4 thành viên còn lại (`TV2`, `TV3`, `TV4`, `TV5`)** chia đều các phân hệ lõi còn lại của hệ thống.

---

## 1. Phạm vi sở hữu của Thành viên 4

| Hạng mục | Chi tiết |
|---|---|
| **Vai trò** | Phụ trách trọn vẹn **Cổng thông tin công khai DThU (Portal: Trang chủ, Tin tức, Thư viện ảnh), Dịch vụ Lưu trữ Tệp dùng chung (`FileService`), Quản lý Biểu mẫu (`FormTemplates`), Nhật ký Kiểm toán Hệ thống (`AuditLogs`), Bộ nạp/Crawl dữ liệu thực tế DThU (`PortalSeed`) & Kết nối Ứng dụng Mobile (`mobile/`)** |
| **Bảng CSDL sở hữu** | `Attachments`, `PortalNews`, `GalleryPhotos`, `FormTemplates`, `AuditLogs` (5 bảng) |
| **Thành phần Backend & Scripts** | `FileService`, `PortalService`, `AdminService` (`FormsAsync`, `AddFormAsync`, `AuditLogs`), `PortalSeederTests.cs`, `SystemEntities.cs` (`Attachment`, `PortalNews`, `GalleryPhoto`, `FormTemplate`, `AuditLog`), `PortalSeed/` (`dthu_portal_seed.json`, `dthu_jobs_seed.json`), `scripts/crawl_dthu_portal.py`, `scripts/crawl_jobs_dthu.py` |
| **API Endpoints (15 API)** | `GET /api/public/portal`, `GET/POST/PUT/DELETE /api/admin/news`, `GET/POST/PUT/DELETE /api/admin/gallery`, `GET /api/admin/audit-logs`, `POST /api/files`, `GET /api/files/{id}`, `GET/POST /api/forms` |
| **Màn hình Frontend Web & Mobile** | **Công khai Web:** `/` (`HomePage` — Boxed Layout chuẩn DThU), `/tin-tuc` (`NewsPage`), `/tin-tuc/:id` (`NewsDetailPage`), `/thu-vien-anh` (`GalleryPage`)<br>**Giáo vụ (`Admin`):** `/app/noi-dung` (`AdminPortalPage`), `/app/bieu-mau` (`AdminFormsPage`), `/app/nhat-ky-he-thong` (`AdminAuditPage`)<br>**Mobile (Expo React Native):** chuẩn hóa `mobile/src/` kết nối REST/JWT tới Backend thực tập |

---

## 2. Nghiệp vụ cốt lõi & Quy tắc nghiệp vụ (Business Rules)

### 2.1 Quy tắc lưu trữ tệp dùng chung (`FileService.cs`)

| `Category` | Dung lượng tối đa | Định dạng cho phép | Phân hệ sử dụng |
|---|---:|---|---|
| `cv` | `5 MB` | `.pdf`, `.docx` | `TV2` (hồ sơ SV), `TV3` (ứng tuyển) |
| `acceptance` | `5 MB` | `.pdf`, `.jpg`, `.jpeg`, `.png` | `TV1` Nhóm trưởng (giấy tiếp nhận) |
| `log` | `5 MB` | `.pdf`, `.docx`, `.jpg`, `.jpeg`, `.png` | `TV1` Nhóm trưởng (minh chứng nhật ký) |
| `report` / `proposal` | `20 MB` | `.pdf`, `.docx` | `TV1` Nhóm trưởng (đề cương & báo cáo cuối) |
| `evaluation` | `5 MB` | `.pdf`, `.jpg`, `.jpeg`, `.png` | `TV5` (phiếu đánh giá có ký tên) |
| `company` | `5 MB` | `.pdf`, `.jpg`, `.jpeg`, `.png` | `TV3` (giấy phép ĐKKD doanh nghiệp) |
| `form` | `10 MB` | `.pdf`, `.docx` | `TV4` (biểu mẫu khoa ban hành) |

### 2.2 Quy tắc nghiệp vụ Portal, Biểu mẫu & Nhật ký Kiểm toán

| Quy tắc | Mô tả nghiệp vụ | Cơ chế thực thi |
|---|---|---|
| **Toàn vẹn & Chống trùng tệp** | Mọi tệp upload qua `POST /api/files` phải được kiểm tra phần mở rộng, giới hạn dung lượng, lưu qua `IFileStorage`, tính `Sha256Hash` và gắn `UploadedByUserId` để chống IDOR ở các phân hệ tiêu thụ. | `FileService.UploadAsync`, `OpenAsync`, `GetAsync` |
| **Xuất bản nội dung Portal (`IsPublished`)** | Chỉ bài viết `PortalNews` (`Tin tức`, `Thông báo`, `Sự kiện`, `Hội thảo`) và ảnh `GalleryPhoto` có `IsPublished = true` mới xuất hiện tại `GET /api/public/portal`; hỗ trợ ảnh nội tuyến cục bộ (`/images/dthu/crawl/...`), loại bỏ ký tự rác/nguồn ngoài. | `PortalService.GetPublicAsync`, `DbSeeder`, `PortalSeederTests` |
| **Boxed Layout & Thanh điều hướng** | Trang chủ và các trang thông tin áp dụng bố cục `Boxed Layout` trên nền chuẩn DThU (không can thiệp Hero Banner) và ẩn/hiện navbar hợp lý khi cuộn trang trên desktop & mobile. | `PublicLayout.tsx`, `HomePage`, `PublicPages.tsx`, `NewsPages.tsx` |
| **Không xóa cứng & Truy vết (`BR-16`)** | Toàn bộ hành động trọng yếu từ mọi thành viên (`OpenPeriod`, `ApproveInternship`, `AssignCompany`, `UnlockEvaluation`, `VerifyCompany`, `IssueCertificate`...) được ghi bất biến vào `AuditLogs` (`ActorUserId`, `Action`, `EntityType`, `EntityId`, `OldValuesJson`, `NewValuesJson`, `Reason`). | `Notifier.Audit(...)`, `GET /api/admin/audit-logs`, `AdminAuditPage` |

### 2.3 Luồng Lưu trữ Tệp & Xuất bản Cổng thông tin

```mermaid
flowchart LR
    UP["Client gửi multipart + category"] --> VAL{"FileService kiểm tra Category, Ext & MaxSize"}
    VAL -- "Không hợp lệ" --> ERR["HTTP 400 BadRequestException"]
    VAL -- "Hợp lệ" --> STO["IFileStorage lưu disk + Tính SHA-256"]
    STO --> DB[("Bảng Attachments (UploadedByUserId, Sha256Hash)")]
    DB --> RES["Trả AttachmentDto (/api/files/{id}) cho TV1, TV2, TV3, TV5"]
```

> **Tóm tắt luồng tệp dùng chung (Text fallback):** Khi người dùng tải tệp lên `/api/files`, `FileService` xác thực `category` (`cv`, `acceptance`, `log`, `report`, `proposal`, `evaluation`, `company`, `form`), phần mở rộng và dung lượng tối đa trước khi lưu trữ vật lý, tính mã băm `SHA-256` và trả về đường dẫn `/api/files/{id}`. Các dịch vụ nghiệp vụ của **TV1 (Nhóm trưởng)**, **TV2**, **TV3**, **TV5** dựa vào `UploadedByUserId` và `Category` để kiểm soát quyền truy cập, chống IDOR.

---

## 3. Đặc tả API Endpoints thuộc phạm vi Thành viên 4 (15 API)

### 3.1 Nhóm Tệp, Biểu mẫu & Nhật ký Kiểm toán (5 API)

| Method & Path | Quyền | Mô tả nghiệp vụ | Ràng buộc / Ghi chú |
|---|---|---|---|
| `POST /api/files` | `Authenticated` *(mở cho đăng ký DN `anonymousOk`)* | Upload tệp dùng chung theo `category` | Trả `AttachmentDto` (`Id`, `FileName`, `Url`, `SizeBytes`, `Sha256`, `Category`) |
| `GET /api/files/{id}` | `Authenticated` | Mở luồng tải tệp vật lý an toàn | Dùng kèm JWT Bearer (`api.downloadFile` phía FE) |
| `GET /api/forms` | `Authenticated` | Danh sách biểu mẫu thực tập hiện hành (`FormTemplate`) | Phân nhóm theo `Category` (`TTCS`, `TTTN`, chung) |
| `POST /api/forms` | `Admin` | Thêm biểu mẫu mới (`Title`, `Category`, `Description`, `FileUrl`) | Ghi nhận `UploadedByUserId` |
| `GET /api/admin/audit-logs` | `Admin` | Tra cứu nhật ký thao tác hệ thống | Lọc theo `action`, `entityType`, phân trang |

### 3.2 Nhóm Cổng thông tin DThU — Portal, Tin tức & Thư viện ảnh (10 API)

| Method & Path | Quyền | Mô tả nghiệp vụ | Ràng buộc / Ghi chú |
|---|---|---|---|
| `GET /api/public/portal` | `AllowAnonymous` | Tổng hợp đợt đang mở, thống kê nổi bật, bài viết `PortalNews`, ảnh `GalleryPhoto` và danh sách GV Khoa | Chỉ trả mục `IsPublished = true` |
| `GET /api/admin/news` | `Admin` | Danh sách toàn bộ bài viết (cả nháp & đã xuất bản) | Sắp xếp theo `PublishedAt` giảm dần |
| `POST /api/admin/news` | `Admin` | Tạo bài viết mới (`Title`, `Category`, `Summary`, `Content`, `ImageUrl`, `IsFeatured`, `IsPublished`) | Hỗ trợ chèn ảnh nội tuyến cục bộ |
| `PUT /api/admin/news/{id}` | `Admin` | Cập nhật nội dung bài viết | Lưu `UpdatedByUserId` |
| `DELETE /api/admin/news/{id}` | `Admin` | Xóa bài viết khỏi Portal | Không ảnh hưởng dữ liệu học vụ |
| `GET /api/admin/gallery` | `Admin` | Danh sách ảnh thư viện (`GalleryPhoto`) | Sắp xếp theo `SortOrder` |
| `POST /api/admin/gallery` | `Admin` | Thêm ảnh hoạt động mới (`Title`, `Category`, `Caption`, `ImageUrl`, `TakenAt`, `SortOrder`) | Ảnh nằm trong `/images/dthu/` |
| `PUT /api/admin/gallery/{id}` | `Admin` | Cập nhật thông tin/thứ tự hiển thị ảnh | — |
| `DELETE /api/admin/gallery/{id}` | `Admin` | Xóa ảnh khỏi thư viện | — |

---

## 4. Giao diện Frontend Web & Ứng dụng Mobile Expo

| Nền tảng / Tuyến đường | Component / Thư mục | Vai trò truy cập | Nhiệm vụ chính |
|---|---|---|---|
| Web: `/`, `/tin-tuc`, `/tin-tuc/:id`, `/thu-vien-anh` | `HomePage`, `NewsPage`, `NewsDetailPage`, `GalleryPage` (`PublicLayout`) | Công khai | Hiển thị thông tin thực tập DThU theo Boxed Layout, lọc tin tức theo danh mục, xem bài chi tiết có ảnh nội tuyến & gallery phân trang |
| Web: `/app/noi-dung` | `AdminPortalPage` | `Admin` | CRUD bài viết tin tức/thông báo và thư viện ảnh; bật/tắt xuất bản & bài nổi bật |
| Web: `/app/bieu-mau` | `AdminFormsPage` | `Admin` | Upload và công bố biểu mẫu thực tập cho sinh viên & doanh nghiệp |
| Web: `/app/nhat-ky-he-thong` | `AdminAuditPage` | `Admin` | Tra cứu, lọc nhật ký kiểm toán thao tác của toàn hệ thống |
| Mobile (`mobile/src/`) | `auth/`, `activities/`, `scan/`, `api/client.ts` | Tất cả vai trò | Chuyển hóa bộ khung Expo SDK 58 (`mobile/src/`) sang gọi API thực tập DThU (`/api/auth/login`, `/api/public/portal`, tra cứu lịch/nhật ký & quét QR `/xac-minh`) |

---

## 5. Khớp nối dữ liệu & API với Nhóm trưởng (TV1) và các thành viên khác

| Thành viên phối hợp | Điểm khớp nối chuẩn | Ràng buộc đồng bộ |
|---|---|---|
| **Nhóm trưởng (TV1 — ✅ Đã sẵn sàng)** | `FileService` (`acceptance`, `log`, `proposal`, `report` + `Attachment.UploadedByUserId`), `AuditLogs` | `InternshipService` và `TrackingService` đã dùng trực tiếp `FileService` + `api.downloadFile`; không đổi cấu trúc `AttachmentDto` hoặc quy tắc `Rules`. |
| **TV2 (Nền tảng, Auth & Đợt)** | `FileService` (`cv`), `AuditLogs` (`OpenPeriod`, `ClosePeriod`, `UserStatus`), `HomePage` hiển thị đợt đang mở | TV2 đọc danh sách đợt đang mở lên `HomePage` (`GET /api/public/periods`); TV4 ghi log thao tác từ TV2 vào `AdminAuditPage`. |
| **TV3 (Doanh nghiệp & Tuyển dụng)** | `FileService` (`company`, `cv`), `dthu_jobs_seed.json`, `HomePage` (doanh nghiệp tiêu biểu & tin nổi bật) | Giấy phép ĐKKD và CV ứng tuyển dùng chung `/api/files`; `PortalSeederTests` kiểm chứng cả seed DN/việc làm (`>= 100` DN, `>= 220` tin) lẫn tin tức/ảnh DThU. |
| **TV5 (Đánh giá, Thông báo & QA)** | `FileService` (`evaluation`), `AuditLogs` (`UnlockEvaluation` `BR-15`) | Phiếu đánh giá có ký tên tải qua `/api/files`; mọi lịch sử mở khóa điểm được hiển thị minh bạch trên `/app/nhat-ky-he-thong`. |

---

## 6. Tiêu chí chấp nhận & Checklist triển khai cho Thành viên 4

### 6.1 Tiêu chí chấp nhận trọng yếu (Given / When / Then)
1. **Kiểm soát định dạng & dung lượng tệp:** Cho tệp `.exe` hoặc tệp báo cáo `> 20 MB` gửi lên `POST /api/files`, hệ thống từ chối ngay bằng HTTP `400`; tệp hợp lệ trả `AttachmentDto` kèm `Sha256` đúng 64 ký tự hex.
2. **Cách ly nội dung nháp Portal:** Cho bài viết hoặc ảnh đặt `IsPublished = false`, khi khách gọi `GET /api/public/portal`, mục đó không xuất hiện; chỉ hiển thị trong `/api/admin/news` và `/api/admin/gallery` của Giáo vụ.
3. **Tính idempotent của Dữ liệu DThU (`PortalSeederTests`):** Chạy `DbSeeder.SeedAsync()` 2 lần liên tiếp không sinh bản ghi trùng tiêu đề/ảnh, bảo đảm đủ 4 danh mục tin tức & 4 danh mục ảnh hoạt động, không sót chuỗi trích nguồn thô.
4. **Truy vết `AuditLogs` (`BR-16`):** Mọi thao tác quản trị (duyệt/hủy/mở khóa điểm/cấp chứng nhận/xác minh DN) đều xuất hiện trên `/app/nhat-ky-he-thong` đúng `ActorEmail`, `Action`, `EntityType` và thời gian.

### 6.2 Checklist công việc triển khai & kiểm thử
- [x] **FileService & FormTemplates:** Đã viết Unit Test kiểm chứng toàn bộ 8 `category` (dung lượng biên, đuôi tệp hoa/thường, tên tệp đặc biệt), chặn IDOR đa vai trò (bao gồm kiểm thử bảo vệ CV), `BoundedReadStream` + dọn rác đĩa thật, ánh xạ mất tệp `404`, CORS `Content-Disposition`, và luồng upload/tải `.docx` `FormTemplate`.
- [x] **Portal & Crawler DThU:** Đã kiểm thử CRUD `PortalService` (`News`/`Gallery`), chặn XSS `ImageUrl`, kiểm tra `64` bài / `60` ảnh / `234` DN / `304` tin mở (**0** ảnh thiếu), bổ sung `PublicPortalCache` (30s TTL, invalidation tức thì) và áp dụng Boxed Layout trên desktop + mobile.
- [x] **AuditLogs & Bảo mật tải tệp:** Đã rà soát phân quyền `/app/nhat-ky-he-thong`, `/app/bieu-mau`, `/app/noi-dung`, sửa lỗi trộn dữ liệu giả khi lọc máy chủ `action`/`entityType`, kiểm chứng `entityId` và đảm bảo không rò rỉ tệp riêng tư hay `AuditLogs` cho vai trò không phải `Admin`.
- [x] **E2E SQL Server 2022 thật & Báo cáo BA-TV4:** Đã hoàn tất kiểm thử HTTP + SQL Server 2022 thật (**41/41 PASS**), `213/213` xUnit, `0` warning/error build `Release`, `0` error `oxlint`/Vite build và cập nhật đầy đủ [BaoCao_ThanhVien4.md](../bao-cao/BaoCao_ThanhVien4.md).
- [ ] **Hạng mục ngoài phạm vi Backend/Web (ghi chú bàn giao):** Chưa chạy Playwright bấm UI trên trình duyệt cho CMS/Forms/AuditLogs, chưa kiểm thử thiết bị Mobile thật (không mở rộng Mobile theo yêu cầu), và 5 biểu mẫu seed trong `DbSeeder.cs` đang trỏ `/tin-tuc` chờ Giáo vụ thay bằng tệp `.pdf`/`.docx` chính thức.
