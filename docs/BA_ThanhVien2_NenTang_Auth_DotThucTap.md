# BA CHI TIẾT — THÀNH VIÊN 2
## Phân hệ Nền tảng, Auth, Đợt thực tập, Tài khoản, Tệp & Cổng thông tin (Portal)

> Tài liệu này cụ thể hóa toàn bộ phần việc của **Thành viên 2** từ [BA_He_thong_Quan_ly_Thuc_tap.md](../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.4), cân bằng khối lượng công việc trong cơ cấu nhóm **4 thành viên** (`TV1 Nhóm trưởng` đã hoàn thành 100%; `TV2`, `TV3`, `TV5` đang triển khai), đồng thời đối chiếu trực tiếp với mô hình dữ liệu và các dịch vụ Backend/Frontend của dự án.

---

## 1. Phạm vi sở hữu của Thành viên 2

| Hạng mục | Chi tiết |
|---|---|
| **Vai trò** | Phụ trách trọn vẹn **Nền tảng hệ thống, Xác thực & Phân quyền (Auth/JWT), Quản trị Tài khoản & Import SV/GV, Quản lý Đợt thực tập (`PeriodConfig` & Kiểm tra điều kiện), Lưu trữ tệp dùng chung (`FileService`), Biểu mẫu, Nhật ký kiểm toán (`AuditLogs`) và Cổng thông tin công khai (Portal: Trang chủ, Tin tức, Thư viện ảnh)** |
| **Bảng CSDL sở hữu** | `Users`, `StudentProfiles` (`STUDENTS`), `LecturerProfiles` (`LECTURERS`), `Periods` (`InternshipPeriod`), `Attachments`, `PortalNews`, `GalleryPhotos`, `FormTemplates`, `AuditLogs` (9 bảng) |
| **Thành phần Backend** | `AuthService`, `AccountService`, `PeriodService`, `FileService`, `PortalService`, `AdminService` (`FormsAsync`, `AddFormAsync`), `UserEntities.cs` (`User`, `StudentProfile`, `LecturerProfile`), `RecruitmentEntities.cs` (`PeriodConfig`, `InternshipPeriod`), `SystemEntities.cs` (`AuditLog`, `Attachment`, `FormTemplate`, `PortalNews`, `GalleryPhoto`) |
| **API Endpoints (31 API)** | `POST /api/auth/login`, `GET /api/public/periods`, `GET /api/public/portal`, `GET /api/me`, `POST /api/me/change-password`, `PUT /api/me/student-profile`, `GET /api/admin/users`, `POST /api/admin/users/import-students`, `POST /api/admin/users/import-lecturers`, `PUT /api/admin/users/{id}/status`, `GET /api/admin/audit-logs`, `GET /api/admin/lecturers`, `GET/POST/PUT/DELETE /api/admin/news`, `GET/POST/PUT/DELETE /api/admin/gallery`, `GET/POST/PUT /api/periods`, `GET /api/periods/{id}/eligibility`, `POST /api/periods/{id}/open`, `POST /api/periods/{id}/close`, `POST /api/files`, `GET /api/files/{id}`, `GET/POST /api/forms` |
| **Màn hình Frontend** | **Công khai & Auth:** `/` (`HomePage`), `/tin-tuc` (`NewsPage`), `/tin-tuc/:id` (`NewsDetailPage`), `/thu-vien-anh` (`GalleryPage`), `/dang-nhap` (`LoginPage`), `/doi-mat-khau`, `/quen-mat-khau`, `/dat-lai-mat-khau`<br>**Sinh viên & Dùng chung:** `/app/dot-cua-toi` (`StudentPeriodsPage`), `/app/ho-so-ca-nhan` & `/app/bao-mat-tai-khoan` (`ProfilePage`)<br>**Giáo vụ (`Admin`):** `/app/dot-thuc-tap` (`AdminPeriodsPage`), `/app/tai-khoan` (`AdminAccountsPage`), `/app/noi-dung` (`AdminPortalPage`), `/app/bieu-mau` (`AdminFormsPage`), `/app/nhat-ky-he-thong` (`AdminAuditPage`) |

---

## 2. Nghiệp vụ cốt lõi & Quy tắc nghiệp vụ (Business Rules)

### 2.1 Quy tắc nghiệp vụ áp dụng cho Thành viên 2

| Mã | Quy tắc nghiệp vụ | Cơ chế thiết kế & thực thi |
|---|---|---|
| `BR-01` | Mỗi đợt thực tập gắn với một loại hình (`Ttcs` hoặc `Tttn`). Sinh viên chỉ được có tối đa **1 đăng ký hiệu lực** trong 1 đợt (`Status != Rejected && Status != Cancelled`). | `PeriodService.CheckEligibilityAsync` đối chiếu `Internships` theo `(StudentId, PeriodId)` trước khi mở form đăng ký. |
| `BR-02` | Sinh viên phải đạt điều kiện tín chỉ của đợt (`Credits >= PeriodConfig.MinCredits`, mặc định `TTCS >= 70`, `TTTN >= 110`) mới đủ điều kiện đăng ký tự động. | `PeriodService.CheckEligibilityAsync` trả danh sách `Reasons` chi tiết; ngoại lệ do Giáo vụ cấp ở phân hệ Thực tập kèm `AuditLog`. |
| `BR-03` | `TTTN` yêu cầu đã hoàn thành đạt `TTCS` (`HasPassedTtcs == true`) khi `PeriodConfig.RequirePassedTtcs == true` (có thể bật/tắt linh hoạt theo chương trình đào tạo). | `PeriodConfig.DefaultFor(InternshipType)` cấu hình mặc định và cho phép Giáo vụ tùy chỉnh khi tạo/sửa đợt (`Draft`/`Open`). |
| `BR-16` | Không xóa cứng dữ liệu người dùng, đợt thực tập hay nhật ký kiểm toán (`AuditLogs`); mọi thao tác khóa/mở khóa, mở/đóng đợt đều lưu vết `ActorUserId`, `Action`, `EntityType`, `EntityId`. | `AccountService.SetStatusAsync` chuyển `UserStatus` (`Active`/`Locked`/`Inactive`); `PeriodService` & `AdminService` ghi `Notifier.Audit(...)`. |
| `BR-26` & `BR-09` | Quản lý cấu hình giới hạn GVHD (`MaxStudentsPerLecturer = 15`) và GVPB (`MaxReviewStudents = 15`) theo từng đợt trong `PeriodConfig`. | Lưu trong `InternshipPeriod.ConfigJson` thông qua `PeriodConfig` để phân hệ Nhóm trưởng (`InternshipService.AssignAsync`) đọc nhất quán. |
| Bảo mật Auth & CV | Đăng nhập bằng Email hoặc Username (`MSSV`/`MSGV`); chống brute-force qua `FailedLoginCount` và `LockoutEndUtc`; tuân thủ bảo vệ dữ liệu cá nhân via cờ `CvShareConsent` trên `StudentProfile`. | `AuthService.LoginAsync` phát JWT Bearer kèm `ClaimTypes.Role`, `sub`; `AccountService.UpdateStudentProfileAsync` cập nhật `Skills`, `Bio`, `CvUrl`, `CvShareConsent`. |

### 2.2 Vòng đời Đợt thực tập & Luồng Xác thực

```mermaid
stateDiagram-v2
    state "Nháp (Draft)" as Draft
    state "Đang mở (Open)" as Open
    state "Đã đóng (Closed)" as Closed

    [*] --> Draft: "Giáo vụ tạo đợt + cấu hình PeriodConfig"
    Draft --> Draft: "Cập nhật mốc thời gian & công thức điểm"
    Draft --> Open: "Giáo vụ mở đợt (PeriodOpened -> Notify Role)"
    Open --> Open: "Điều chỉnh hạn / kiểm tra điều kiện SV"
    Open --> Closed: "Đóng đợt (khi không còn Pending/Active/Grading)"
    Closed --> [*]
```

> **Tóm tắt vòng đời Đợt thực tập (Text fallback):** Đợt thực tập khởi tạo ở trạng thái `Draft` với bộ cấu hình mặc định từ `PeriodConfig.DefaultFor(Type)`. Chỉ Giáo vụ (`Admin`) mới xem được đợt `Draft` và chỉnh sửa trước khi bấm mở đợt (`Open`). Khi chuyển `Open`, hệ thống gửi thông báo `PeriodOpened` tới `Student`, `Lecturer`, `CompanyMember` và hiển thị công khai tại `/api/public/periods`. Chỉ được phép đóng đợt (`Closed`) khi toàn bộ đăng ký trong đợt không còn ở trạng thái `Pending`, `Active` hoặc `Grading`; đợt `Closed` bị khóa chỉnh sửa hoàn toàn.

```mermaid
flowchart LR
    U["Người dùng (Email/MSSV + Password)"] --> LOGIN["POST /api/auth/login"]
    LOGIN --> CHK{"Kiểm tra Status, LockoutEndUtc & PasswordHash"}
    CHK -- "Sai mật khẩu" --> FAIL["Tăng FailedLoginCount / Khóa tạm LockoutEndUtc"]
    CHK -- "Active & Hợp lệ" --> JWT["Cấp JWT Bearer + UserInfo (Role, Profile)"]
    JWT --> ME["GET /api/me & Phân quyền Endpoint/Route"]
```

> **Tóm tắt luồng xác thực (Text fallback):** Người dùng đăng nhập bằng `Email` hoặc `Username` tại `POST /api/auth/login`. Hệ thống kiểm tra trạng thái tài khoản (`UserStatus.Active`), kiểm tra khóa tạm thời (`LockoutEndUtc`) và đối chiếu mật khẩu; nếu hợp lệ thì cấp JWT chứa danh tính và `Role` để sử dụng đồng bộ cho tất cả API `/api/*` và các `RoleRoute` phía Frontend.

---

## 3. Đặc tả API Endpoints thuộc phạm vi Thành viên 2 (31 API)

### 3.1 Nhóm Xác thực, Tài khoản & Công khai (6 API)

| Method & Path | Quyền | Mô tả nghiệp vụ | Request / Response chính |
|---|---|---|---|
| `POST /api/auth/login` | `AllowAnonymous` | Đăng nhập bằng Email hoặc MSSV/MSGV | `{ emailOrUsername, password }` → `{ accessToken, user }` |
| `GET /api/public/periods` | `AllowAnonymous` | Danh sách đợt thực tập công khai (`Status != Draft`) | `PeriodDto[]` |
| `GET /api/public/portal` | `AllowAnonymous` | Dữ liệu trang chủ: tin tức đã xuất bản, thư viện ảnh, giảng viên & thống kê tổng hợp | `PublicPortalDto` |
| `GET /api/me` | `Authenticated` | Lấy thông tin người dùng hiện tại + hồ sơ SV/GV/DN tương ứng | `UserInfo` |
| `POST /api/me/change-password` | `Authenticated` | Đổi mật khẩu tài khoản hiện tại | `{ currentPassword, newPassword }` |
| `PUT /api/me/student-profile` | `Student` | Cập nhật `Skills`, `Bio`, `CvUrl`, `CvShareConsent` của SV | `UpdateStudentProfileRequest` |

### 3.2 Nhóm Đợt thực tập & Kiểm tra điều kiện (7 API)

| Method & Path | Quyền | Mô tả nghiệp vụ | Ràng buộc / Ghi chú |
|---|---|---|---|
| `GET /api/periods` | `Authenticated` | Danh sách đợt (lọc `status`; non-Admin không thấy `Draft`) | Dùng chung cho SV, GV, NTD, Giáo vụ |
| `GET /api/periods/{id}` | `Authenticated` | Chi tiết đợt thực tập và toàn bộ `PeriodConfig` | `NotFound` nếu không tồn tại |
| `GET /api/periods/{id}/eligibility` | `Student` | Kiểm tra SV hiện tại đủ điều kiện tham gia đợt hay không (`BR-01`..`BR-03`) | Trả `{ eligible, reasons[] }` |
| `POST /api/periods` | `Admin` | Tạo đợt thực tập mới ở trạng thái `Draft` kèm `PeriodConfig` | Ghi `AuditLog("CreatePeriod")` |
| `PUT /api/periods/{id}` | `Admin` | Cập nhật tên, mốc thời gian và `PeriodConfig` | Chặn nếu `Status == Closed` |
| `POST /api/periods/{id}/open` | `Admin` | Mở đợt (`Draft → Open`) và phát thông báo `PeriodOpened` | Chỉ mở được từ `Draft` |
| `POST /api/periods/{id}/close` | `Admin` | Đóng đợt (`Open → Closed`) | Chặn nếu còn `Pending`/`Active`/`Grading` |

> **Lưu ý phân chia trong `/api/periods`:** 2 endpoint `/api/periods/{id}/auto-assign` và `/api/periods/{id}/unregistered` thuộc **Nhóm trưởng (TV1 — Đã xong)**; endpoint `/api/periods/{id}/publish-scores` thuộc **Thành viên 5**.

### 3.3 Nhóm Quản trị Tài khoản, Cổng thông tin, Tệp & Biểu mẫu (18 API)

| Nhóm API | Method & Path | Quyền | Chức năng chính |
|---|---|---|---|
| **Quản trị tài khoản & Log** | `GET /api/admin/users` | `Admin` | Lọc danh sách người dùng theo `role`, `status`, từ khóa |
| | `POST /api/admin/users/import-students` | `Admin` | Import hàng loạt SV (`StudentCode`, `ClassName`, `Major`, `Credits`, `HasPassedTtcs`) |
| | `POST /api/admin/users/import-lecturers` | `Admin` | Import hàng loạt GV (`LecturerCode`, `Department`, `Specialization`, `MaxStudents`) |
| | `PUT /api/admin/users/{id}/status` | `Admin` | Khóa/mở khóa/ngừng hoạt động tài khoản (`UserStatus`) + `AuditLog` |
| | `GET /api/admin/lecturers` | `Admin` | Danh sách giảng viên kèm tải hướng dẫn phục vụ quản trị & phân công |
| | `GET /api/admin/audit-logs` | `Admin` | Tra cứu nhật ký thao tác hệ thống theo `action` / thực thể |
| **Portal Tin tức & Ảnh** | `GET /api/admin/news`, `POST /api/admin/news`, `PUT /api/admin/news/{id}`, `DELETE /api/admin/news/{id}` | `Admin` | CRUD bài viết `PortalNews` (`Title`, `Category`, `Summary`, `Content`, `ImageUrl`, `IsPublished`, `IsFeatured`) |
| | `GET /api/admin/gallery`, `POST /api/admin/gallery`, `PUT /api/admin/gallery/{id}`, `DELETE /api/admin/gallery/{id}` | `Admin` | CRUD ảnh hoạt động `GalleryPhoto` (`Title`, `Category`, `Caption`, `ImageUrl`, `SortOrder`, `IsPublished`) |
| **Tệp & Biểu mẫu dùng chung** | `POST /api/files` | `Authenticated` | Upload tệp dùng chung (`multipart/form-data`), tính `Sha256Hash`, lưu `Attachment` |
| | `GET /api/files/{id}` | `Authenticated` *(có phân quyền sở hữu)* | Tải tệp an toàn theo ID (kiểm tra quyền truy cập tệp riêng tư) |
| | `GET /api/forms`, `POST /api/forms` | `Authenticated` / `Admin` | Danh sách biểu mẫu thực tập (`GET`) và tải lên biểu mẫu mới (`POST`, `Admin`) |

---

## 4. Giao diện Frontend & Cấu trúc dữ liệu cốt lõi

### 4.1 Màn hình Frontend thuộc Thành viên 2

| Tuyến đường (`router.tsx`) | Component | Vai trò truy cập | Nhiệm vụ chính |
|---|---|---|---|
| `/`, `/tin-tuc`, `/tin-tuc/:id`, `/thu-vien-anh` | `HomePage`, `NewsPage`, `NewsDetailPage`, `GalleryPage` | Công khai | Cổng thông tin công khai (Boxed Layout chuẩn DThU, không đụng Hero Banner), tin tức, thư viện ảnh, thông tin đợt đang mở |
| `/dang-nhap`, `/doi-mat-khau`, `/quen-mat-khau`, `/dat-lai-mat-khau` | `LoginPage` & Auth routes | Công khai / Đã ĐN | Đăng nhập JWT (Email/MSSV), điều hướng theo vai trò, đổi mật khẩu |
| `/app/dot-cua-toi` | `StudentPeriodsPage` | `Student` | Xem đợt đang mở, đối chiếu trực tiếp điều kiện tín chỉ & đạt TTCS (`GET /api/periods/{id}/eligibility`) |
| `/app/ho-so-ca-nhan`, `/app/bao-mat-tai-khoan` | `ProfilePage` | Mọi vai trò đăng nhập | Cập nhật kỹ năng, giới thiệu, CV, công tắc `CvShareConsent` và bảo mật mật khẩu |
| `/app/dot-thuc-tap` | `AdminPeriodsPage` | `Admin` | Tạo/sửa đợt thực tập, cấu hình `PeriodConfig` (tín chỉ, % nhật ký, công thức trọng số `1.0`), mở/đóng đợt |
| `/app/tai-khoan` | `AdminAccountsPage` | `Admin` | Tìm kiếm/khóa/mở tài khoản, Import danh sách SV & GV hàng loạt (`CSV`/`JSON`) |
| `/app/noi-dung`, `/app/bieu-mau`, `/app/nhat-ky-he-thong` | `AdminPortalPage`, `AdminFormsPage`, `AdminAuditPage` | `Admin` | Quản lý Tin tức/Ảnh Portal, Biểu mẫu mẫu thực tập và tra cứu `AuditLogs` |

### 4.2 Cấu hình `PeriodConfig` mặc định (`RecruitmentEntities.cs`)

| Tham số | Giá trị `TTCS` | Giá trị `TTTN` | Ý nghĩa sử dụng xuyên suốt hệ thống |
|---|---:|---:|---|
| `MinCredits` / `RequirePassedTtcs` | `70` / `false` | `110` / `true` | Điều kiện tối thiểu khi xét duyệt đăng ký (`BR-02`, `BR-03`) |
| `MinDurationWeeks` – `MaxDurationWeeks` | `6 – 8` tuần | `10 – 15` tuần | Thời lượng tính số tuần nhật ký (`TotalWeeks`) |
| `RequireProposal` / `MinLogPercent` | `false` / `80%` | `true` / `80%` | Bắt buộc đề cương & ngưỡng nhật ký tối thiểu (`BR-12`, `BR-23`) |
| `MaxApplicationsPerStudent` / `OfferExpiryDays` | `5` đơn / `3` ngày | `5` đơn / `3` ngày | Giới hạn ứng tuyển & hạn Offer 72h cho TV3 (`BR-05`, `BR-07`) |
| `MaxStudentsPerLecturer` / `MaxReviewStudents` | `15` / `15` | `15` / `15` | Giới hạn GVHD & GVPB cho Nhóm trưởng (`BR-09`, `BR-26`) |
| `CompanyWeight / ProcessWeight / ReportWeight / ReviewerWeight` | `0.4 / 0.2 / 0.4 / 0.0` | `0.3 / 0.0 / 0.3 / 0.4` | Công thức tính điểm tổng kết cho TV5 (`PassScore = 5.0`) |

---

## 5. Khớp nối dữ liệu & API với Nhóm trưởng (TV1) và các thành viên khác

| Thành viên phối hợp | Điểm khớp nối chuẩn | Ghi chú đồng bộ |
|---|---|---|
| **Nhóm trưởng (TV1 — ✅ Đã sẵn sàng)** | `PeriodService.CheckEligibilityAsync`, `PeriodConfig` (`MaxStudentsPerLecturer`, `MaxReviewStudents`, `MinLogPercent`), `FileService`, `AuditLog` | `InternshipService` và `TrackingService` đã gọi trực tiếp các dịch vụ này; bất kỳ thay đổi nào trên `PeriodConfig` hoặc `FileService` phải giữ nguyên contract DTO. |
| **TV3 (Doanh nghiệp & Tuyển dụng)** | `Users` (`Role.CompanyMember`), `Periods` (`Status == Open`), `PeriodConfig` (`MaxApplicationsPerStudent`, `OfferExpiryDays`) | TV3 kiểm tra đợt đang mở trước khi cho phép đăng tin và đọc cấu hình giới hạn đơn/hạn Offer từ `PeriodConfig`. |
| **TV5 (Đánh giá, Thông báo & QA)** | `PeriodConfig` (4 trọng số điểm & `PassScore`), `PeriodService.CloseAsync` (kiểm tra hết `Grading`), `AuditLog`, `Notifier` | TV5 dựa vào trọng số từ `PeriodConfig` để tính điểm và khóa sửa `Periods` trước khi đóng đợt; TV2 gọi `Notifier` khi `OpenPeriod`. |

---

## 6. Tiêu chí chấp nhận & Checklist triển khai cho Thành viên 2

### 6.1 Tiêu chí chấp nhận trọng yếu (Given / When / Then)
1. **Auth & Khóa brute-force:** Cho tài khoản nhập sai mật khẩu vượt ngưỡng, khi đăng nhập tiếp trong thời gian `LockoutEndUtc`, API `POST /api/auth/login` từ chối và không cấp JWT; khi đúng mật khẩu của `UserStatus.Active`, trả token chứa đúng `Role`.
2. **Import & Không xóa cứng (`BR-16`):** Cho file danh sách sinh viên/giảng viên có dòng trùng lặp hoặc lỗi tín chỉ, khi gọi `import-students` / `import-lecturers`, hệ thống trả `ImportResult` tách rõ số bản ghi thành công/bỏ qua/lỗi mà không crash batch.
3. **Kiểm tra điều kiện đợt (`BR-01`..`BR-03`):** Cho SV có `65` tín chỉ hoặc chưa đạt TTCS ở đợt TTTN, khi gọi `GET /api/periods/{id}/eligibility`, trả `eligible = false` kèm danh sách `reasons` chính xác theo `PeriodConfig`.
4. **Đóng đợt an toàn:** Cho đợt vẫn còn ít nhất 1 hồ sơ `Pending`, `Active` hoặc `Grading`, khi Giáo vụ gọi `POST /api/periods/{id}/close`, API trả `Conflict` (HTTP `409`) và giữ nguyên trạng thái `Open`.
5. **Upload/Download tệp dùng chung & Portal:** Cho tệp upload qua `POST /api/files`, hệ thống lưu `Sha256Hash` và trả về ID hợp lệ; bài viết/ảnh `IsPublished = false` không được rò rỉ ra `GET /api/public/portal`.

### 6.2 Checklist công việc triển khai & kiểm thử
- [ ] **Auth & Profile:** Hoàn thiện & kiểm thử đơn vị (Unit Test) cho `AuthService` (đăng nhập Email/MSSV, lockout, đổi mật khẩu) và `AccountService` (import SV/GV, cập nhật hồ sơ, bật/tắt `CvShareConsent`, khóa/mở tài khoản).
- [ ] **PeriodService & PeriodConfig:** Viết Unit Test kiểm chứng `PeriodService` (tạo/sửa/mở/đóng đợt, validate tổng trọng số điểm = `1.0`, `CheckEligibilityAsync` cho `TTCS`/`TTTN`/trùng đăng ký).
- [ ] **FileService & Portal:** Kiểm thử upload/download đa vai trò, chống truy cập trái phép tệp riêng tư, và CRUD Tin tức/Ảnh/Biểu mẫu hiển thị chuẩn trên `/`, `/tin-tuc`, `/thu-vien-anh`.
- [ ] **Frontend & RBAC:** Rà soát 10 màn hình TV2 (`AdminPeriodsPage`, `AdminAccountsPage`, `AdminPortalPage`, `AdminFormsPage`, `AdminAuditPage`, `StudentPeriodsPage`, `ProfilePage`, Portal công khai) không lỗi console, chặn đúng route theo `RoleRoute`, responsive trên desktop & mobile.
- [ ] **Báo cáo bàn giao TV2:** Chạy E2E phối hợp với **Nhóm trưởng (TV1)**, **TV3**, **TV5** và lập `docs/BaoCao_ThanhVien2.md` kèm kết quả Unit Test + Integration Test + Playwright.
