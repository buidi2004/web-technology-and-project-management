# BA CHI TIẾT — THÀNH VIÊN 2
## Phân hệ Nền tảng, Xác thực JWT, Quản lý Tài khoản & Đợt thực tập

> Tài liệu này cụ thể hóa phần việc của **Thành viên 2** từ [BA_He_thong_Quan_ly_Thuc_tap.md](../../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.5), thuộc cơ cấu nhóm **5 thành viên**: **Thành viên 1 (Nhóm trưởng)** đã hoàn thành toàn bộ mã nguồn + báo cáo kết quả ([BA_ThanhVien1_NhomTruong.md](BA_ThanhVien1_NhomTruong.md) · [BaoCao_ThanhVien1_NhomTruong.md](../bao-cao/BaoCao_ThanhVien1_NhomTruong.md)); **4 thành viên còn lại (`TV2`, `TV3`, `TV4`, `TV5`)** đảm nhận phần nghiệp vụ lõi còn lại của hệ thống. *(Phần Cổng thông tin Portal, Kho Tệp & `AuditLogs` đã tách sang [BA_ThanhVien4.md](BA_ThanhVien4.md) để cân bằng khối lượng công việc).*

---

## 1. Phạm vi sở hữu của Thành viên 2

| Hạng mục | Chi tiết |
|---|---|
| **Vai trò** | Phụ trách trọn vẹn **Nền tảng Xác thực & Phân quyền (Auth/JWT), Quản trị Tài khoản & Import danh sách SV/GV, Hồ sơ cá nhân & Chia sẻ CV, Quản lý Đợt thực tập (`PeriodConfig`) & Động cơ kiểm tra điều kiện đăng ký (`BR-01`..`BR-03`)** |
| **Bảng CSDL sở hữu** | `Users`, `StudentProfiles` (`STUDENTS`), `LecturerProfiles` (`LECTURERS`), `InternshipPeriods` (`PERIODS`) (4 bảng lõi) |
| **Thành phần Backend** | `AuthService` (`LoginAsync`, `MeAsync`, `ChangePasswordAsync`, `BuildInfoAsync`), `AccountService` (`ImportStudentsAsync`, `ImportLecturersAsync`, `SetStatusAsync`, `UpdateStudentProfileAsync`), `PeriodService` (`ListAsync`, `GetAsync`, `CreateAsync`, `UpdateAsync`, `OpenAsync`, `CloseAsync`, `CheckEligibilityAsync`), `UserEntities.cs` (`User`, `StudentProfile`, `LecturerProfile`), `RecruitmentEntities.cs` (`PeriodConfig`, `InternshipPeriod`) |
| **API Endpoints (16 API)** | `POST /api/auth/login`, `GET /api/public/periods`, `GET /api/me`, `POST /api/me/change-password`, `PUT /api/me/student-profile`, `GET /api/admin/users`, `POST /api/admin/users/import-students`, `POST /api/admin/users/import-lecturers`, `PUT /api/admin/users/{id}/status`, `GET /api/admin/lecturers`, `GET/POST/PUT /api/periods`, `GET /api/periods/{id}`, `GET /api/periods/{id}/eligibility`, `POST /api/periods/{id}/open`, `POST /api/periods/{id}/close` |
| **Màn hình Frontend** | **Auth:** `/dang-nhap` (`LoginPage`), `/doi-mat-khau`, `/quen-mat-khau`, `/dat-lai-mat-khau`, `/da-dang-xuat`<br>**Sinh viên & Dùng chung:** `/app/dot-cua-toi` (`StudentPeriodsPage`), `/app/ho-so-ca-nhan` & `/app/bao-mat-tai-khoan` (`ProfilePage`)<br>**Giáo vụ (`Admin`):** `/app/dot-thuc-tap` (`AdminPeriodsPage`), `/app/tai-khoan` (`AdminAccountsPage`) |

---

## 2. Nghiệp vụ cốt lõi & Quy tắc nghiệp vụ (Business Rules)

### 2.1 Quy tắc nghiệp vụ áp dụng cho Thành viên 2

| Mã | Quy tắc nghiệp vụ | Cơ chế thiết kế & thực thi |
|---|---|---|
| `BR-01` | Mỗi đợt thực tập gắn với một loại hình (`Ttcs` hoặc `Tttn`). Sinh viên chỉ được có tối đa **1 đăng ký hiệu lực** trong 1 đợt (`Status != Rejected && Status != Cancelled`). | `PeriodService.CheckEligibilityAsync` đối chiếu `Internships` theo `(StudentId, PeriodId)` trước khi mở form đăng ký. |
| `BR-02` | Sinh viên phải đạt điều kiện tín chỉ của đợt (`Credits >= PeriodConfig.MinCredits`, mặc định `TTCS >= 70`, `TTTN >= 110`) mới đủ điều kiện đăng ký tự động. | `PeriodService.CheckEligibilityAsync` trả danh sách `Reasons` chi tiết; ngoại lệ do Giáo vụ cấp ở phân hệ Thực tập kèm `AuditLog`. |
| `BR-03` | `TTTN` yêu cầu đã hoàn thành đạt `TTCS` (`HasPassedTtcs == true`) khi `PeriodConfig.RequirePassedTtcs == true` (có thể bật/tắt linh hoạt theo chương trình đào tạo). | `PeriodConfig.DefaultFor(InternshipType)` cấu hình mặc định và cho phép Giáo vụ tùy chỉnh khi tạo/sửa đợt (`Draft`/`Open`). |
| `BR-09` & `BR-26` | Quản lý cấu hình giới hạn GVHD (`MaxStudentsPerLecturer = 15`) và GVPB (`MaxReviewStudents = 15`) theo từng đợt trong `PeriodConfig`. | Lưu trong `InternshipPeriod.ConfigJson` thông qua `PeriodConfig` để phân hệ Nhóm trưởng (`InternshipService.AssignAsync`) đọc nhất quán. |
| `BR-16` | Không xóa cứng dữ liệu người dùng hay đợt thực tập; khóa/mở khóa tài khoản chỉ đổi `UserStatus` (`Active`/`Locked`/`Inactive`) và lưu `AuditLog`. | `AccountService.SetStatusAsync` & `PeriodService` ghi nhận thay đổi trạng thái kèm `AuditLog`. |
| **Bảo mật Auth & CV** | Đăng nhập bằng Email hoặc Username (`MSSV`/`MSGV`); chống brute-force qua `FailedLoginCount` và `LockoutEndUtc`; tuân thủ bảo vệ dữ liệu cá nhân qua cờ `CvShareConsent` trên `StudentProfile`. | `AuthService.LoginAsync` phát JWT Bearer kèm `ClaimTypes.Role`, `sub`; `AccountService.UpdateStudentProfileAsync` cập nhật `Skills`, `Bio`, `CvUrl`, `CvShareConsent`. |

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

> **Tóm tắt vòng đời Đợt thực tập (Text fallback):** Đợt thực tập khởi tạo ở trạng thái `Draft` với cấu hình mặc định từ `PeriodConfig.DefaultFor(Type)`. Chỉ Giáo vụ (`Admin`) mới xem được đợt `Draft` và chỉnh sửa trước khi mở đợt (`Open`). Khi chuyển `Open`, hệ thống gửi thông báo `PeriodOpened` tới `Student`, `Lecturer`, `CompanyMember` và hiển thị tại `/api/public/periods`. Chỉ được đóng đợt (`Closed`) khi toàn bộ đăng ký trong đợt không còn `Pending`, `Active` hoặc `Grading`.

```mermaid
flowchart LR
    U["Người dùng (Email/MSSV + Password)"] --> LOGIN["POST /api/auth/login"]
    LOGIN --> CHK{"Kiểm tra Status, LockoutEndUtc & PasswordHash"}
    CHK -- "Sai mật khẩu" --> FAIL["Tăng FailedLoginCount / Khóa tạm LockoutEndUtc"]
    CHK -- "Active & Hợp lệ" --> JWT["Cấp JWT Bearer + UserInfo (Role, Profile)"]
    JWT --> ME["GET /api/me & Phân quyền Endpoint/Route"]
```

> **Tóm tắt luồng xác thực (Text fallback):** Người dùng đăng nhập bằng `Email` hoặc `Username` tại `POST /api/auth/login`. Hệ thống kiểm tra trạng thái `UserStatus.Active`, khóa tạm `LockoutEndUtc` và đối chiếu mật khẩu; nếu hợp lệ thì cấp JWT chứa danh tính và `Role` để dùng đồng bộ cho tất cả API `/api/*` và `RoleRoute` phía Frontend.

---

## 3. Đặc tả API Endpoints thuộc phạm vi Thành viên 2 (16 API)

### 3.1 Nhóm Xác thực & Hồ sơ cá nhân (5 API)

| Method & Path | Quyền | Mô tả nghiệp vụ | Request / Response chính |
|---|---|---|---|
| `POST /api/auth/login` | `AllowAnonymous` | Đăng nhập bằng Email hoặc MSSV/MSGV | `{ emailOrUsername, password }` → `{ accessToken, user }` |
| `GET /api/me` | `Authenticated` | Lấy thông tin người dùng hiện tại + hồ sơ SV/GV/DN tương ứng | `UserInfo` |
| `POST /api/me/change-password` | `Authenticated` | Đổi mật khẩu tài khoản hiện tại | `{ currentPassword, newPassword }` |
| `PUT /api/me/student-profile` | `Student` | Cập nhật `Skills`, `Bio`, `CvUrl`, `CvShareConsent` của SV | `UpdateStudentProfileRequest` |
| `GET /api/public/periods` | `AllowAnonymous` | Danh sách đợt thực tập công khai (`Status != Draft`) | `PeriodDto[]` |

### 3.2 Nhóm Đợt thực tập & Quản trị Tài khoản (11 API)

| Method & Path | Quyền | Mô tả nghiệp vụ | Ràng buộc / Ghi chú |
|---|---|---|---|
| `GET /api/periods` | `Authenticated` | Danh sách đợt (`non-Admin` không thấy `Draft`) | Lọc theo `PeriodStatus` |
| `GET /api/periods/{id}` | `Authenticated` | Chi tiết đợt thực tập và `PeriodConfig` | `NotFound` nếu không tồn tại |
| `GET /api/periods/{id}/eligibility` | `Student` | Kiểm tra SV hiện tại đủ điều kiện tham gia đợt (`BR-01`..`BR-03`) | Trả `{ eligible, reasons[] }` |
| `POST /api/periods` | `Admin` | Tạo đợt thực tập mới (`Draft`) kèm `PeriodConfig` | Ghi `AuditLog("CreatePeriod")` |
| `PUT /api/periods/{id}` | `Admin` | Cập nhật tên, mốc thời gian và `PeriodConfig` | Chặn nếu `Status == Closed` |
| `POST /api/periods/{id}/open` | `Admin` | Mở đợt (`Draft → Open`) và phát thông báo `PeriodOpened` | Chỉ mở được từ `Draft` |
| `POST /api/periods/{id}/close` | `Admin` | Đóng đợt (`Open → Closed`) | Chặn nếu còn `Pending`/`Active`/`Grading` |
| `GET /api/admin/users` | `Admin` | Lọc danh sách người dùng theo `role`, `status`, từ khóa | Phục vụ quản trị tài khoản |
| `POST /api/admin/users/import-students` | `Admin` | Import hàng loạt SV (`StudentCode`, `ClassName`, `Major`, `Credits`, `HasPassedTtcs`) | Trả `ImportResult` |
| `POST /api/admin/users/import-lecturers` | `Admin` | Import hàng loạt GV (`LecturerCode`, `Department`, `Specialization`, `MaxStudents`) | Trả `ImportResult` |
| `PUT /api/admin/users/{id}/status` | `Admin` | Khóa/mở khóa/ngừng hoạt động tài khoản (`UserStatus`) + `AuditLog` | Không xóa cứng (`BR-16`) |
| `GET /api/admin/lecturers` | `Admin` | Danh sách giảng viên kèm tải hướng dẫn phục vụ quản trị | Dùng chung cho phân công |

> *(Ghi chú đếm API: `GET /api/public/periods` + `4` API Auth/Me + `7` API `/api/periods/*` + `4` API `/api/admin/users/*` + `GET /api/admin/lecturers` = **17** hoặc tính `GET /api/admin/lecturers` phối hợp Nhóm trưởng — tổng **16–17 API** độc lập hoàn toàn với Portal/Files/Forms/AuditLogs của TV4; riêng `/periods/{id}/auto-assign` & `/unregistered` thuộc Nhóm trưởng TV1 và `/publish-scores` thuộc TV5).*

---

## 4. Giao diện Frontend & Cấu hình `PeriodConfig`

### 4.1 Màn hình Frontend thuộc Thành viên 2

| Tuyến đường (`router.tsx`) | Component | Vai trò truy cập | Nhiệm vụ chính |
|---|---|---|---|
| `/dang-nhap`, `/doi-mat-khau`, `/quen-mat-khau`, `/dat-lai-mat-khau`, `/da-dang-xuat` | `LoginPage` & Auth routes | Công khai / Đã ĐN | Đăng nhập JWT (Email/MSSV), điều hướng theo vai trò, đổi mật khẩu |
| `/app/dot-cua-toi` | `StudentPeriodsPage` | `Student` | Xem đợt đang mở, đối chiếu điều kiện tín chỉ & đạt TTCS (`GET /api/periods/{id}/eligibility`) |
| `/app/ho-so-ca-nhan`, `/app/bao-mat-tai-khoan` | `ProfilePage` | Mọi vai trò đăng nhập | Cập nhật kỹ năng, giới thiệu, CV, công tắc `CvShareConsent` và đổi mật khẩu |
| `/app/dot-thuc-tap` | `AdminPeriodsPage` | `Admin` | Tạo/sửa đợt thực tập, cấu hình `PeriodConfig` (tín chỉ, % nhật ký, trọng số điểm `1.0`), mở/đóng đợt |
| `/app/tai-khoan` | `AdminAccountsPage` | `Admin` | Tìm kiếm/khóa/mở tài khoản, Import danh sách SV & GV hàng loạt |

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
| **Nhóm trưởng (TV1 — ✅ Đã sẵn sàng)** | `PeriodService.CheckEligibilityAsync`, `PeriodConfig` (`MaxStudentsPerLecturer`, `MaxReviewStudents`, `MinLogPercent`), `Users`, `Students`, `Lecturers` | `InternshipService` và `TrackingService` gọi trực tiếp `CheckEligibilityAsync` và `PeriodConfig`; giữ nguyên cấu trúc DTO. |
| **TV3 (Doanh nghiệp & Tuyển dụng)** | `Users` (`Role.CompanyMember`), `Periods` (`Status == Open`), `PeriodConfig` (`MaxApplicationsPerStudent`, `OfferExpiryDays`) | TV3 kiểm tra đợt đang mở trước khi đăng tin và đọc cấu hình giới hạn đơn/hạn Offer từ `PeriodConfig`. |
| **TV4 (Portal, Kho Tệp & AuditLogs)** | `FileService` (`cv`), `AuditLogs`, `GET /api/public/periods` trên `HomePage` | CV cá nhân trên `ProfilePage` upload qua `/api/files` của TV4; mọi khóa tài khoản/mở-đóng đợt ghi log cho TV4 hiển thị. |
| **TV5 (Đánh giá, Thông báo & QA)** | `PeriodConfig` (4 trọng số điểm & `PassScore`), `PeriodService.CloseAsync` (kiểm tra hết `Grading`), `Notifier` | TV5 đọc trọng số từ `PeriodConfig` để tính điểm; TV2 gọi `Notifier` khi `OpenPeriod`. |

---

## 6. Tiêu chí chấp nhận & Checklist triển khai cho Thành viên 2

### 6.1 Tiêu chí chấp nhận trọng yếu (Given / When / Then)
1. **Auth & Khóa brute-force:** Cho tài khoản nhập sai mật khẩu vượt ngưỡng, khi đăng nhập tiếp trong `LockoutEndUtc`, API `POST /api/auth/login` từ chối; khi đúng mật khẩu của `UserStatus.Active`, trả token chứa đúng `Role`.
2. **Import & Không xóa cứng (`BR-16`):** Cho file danh sách SV/GV có dòng trùng hoặc lỗi tín chỉ, khi gọi `import-students` / `import-lecturers`, trả `ImportResult` tách rõ số bản ghi thành công/bỏ qua/lỗi mà không crash batch.
3. **Kiểm tra điều kiện đợt (`BR-01`..`BR-03`):** Cho SV có `65` tín chỉ hoặc chưa đạt TTCS ở đợt TTTN, khi gọi `GET /api/periods/{id}/eligibility`, trả `eligible = false` kèm danh sách `reasons` chính xác theo `PeriodConfig`.
4. **Đóng đợt an toàn:** Cho đợt vẫn còn ít nhất 1 hồ sơ `Pending`, `Active` hoặc `Grading`, khi Giáo vụ gọi `POST /api/periods/{id}/close`, API trả `Conflict` (HTTP `409`) và giữ nguyên `Open`.

### 6.2 Checklist công việc triển khai & kiểm thử
- [x] **Auth & Profile:** Đã hoàn thiện Unit Test cho `AuthService` (đăng nhập Email/MSSV, lockout, đổi mật khẩu) và `AccountService` (import SV/GV giữ số `0` đầu, mở khóa tạm brute-force, cập nhật hồ sơ có giới hạn độ dài, `CvShareConsent`, khóa/mở tài khoản).
- [x] **PeriodService & PeriodConfig:** Đã kiểm chứng `PeriodService` (tạo/sửa/mở/đóng đợt, giữ đúng múi giờ UTC, tổng trọng số = `1.0`, chặn đóng đợt còn `Pending`/`NeedsRevision`/`Approved`/`Active`/`Grading`/`Passed-Failed` chưa công bố điểm, `CheckEligibilityAsync` cho `TTCS`/`TTTN`/trùng đăng ký).
- [x] **Frontend & RBAC:** Đã kiểm tra build/lint `AdminPeriodsPage`, `AdminAccountsPage` (bỏ UTF-8 BOM khi import CSV Excel), `StudentPeriodsPage`, `ProfilePage`, và phân quyền RBAC trên API.
- [x] **Báo cáo & E2E SQL Server 2022 TV2:** Đạt **219/219** xUnit và **25/25** E2E SQL Server 2022 thật; đã cập nhật đầy đủ [docs/bao-cao/BaoCao_ThanhVien2.md](../bao-cao/BaoCao_ThanhVien2.md).
