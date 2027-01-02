# BA CHI TIẾT — THÀNH VIÊN 5
## Phân hệ Đánh giá & Chấm điểm Rubric, Trung tâm Thông báo, Thống kê & QA Hệ thống

> Tài liệu này cụ thể hóa toàn bộ phần việc của **Thành viên 5** từ [BA_He_thong_Quan_ly_Thuc_tap.md](../../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.5), thuộc cơ cấu nhóm **5 thành viên** (`TV1 Nhóm trưởng` đã hoàn thành 100%; `TV2`, `TV3`, `TV4`, `TV5` đang triển khai), đối chiếu trực tiếp với các Entity, `ScoringCalculator`, Service và Frontend của hệ thống.

---

## 1. Phạm vi sở hữu của Thành viên 5

| Hạng mục | Chi tiết |
|---|---|
| **Vai trò** | Phụ trách trọn vẹn **Phân hệ Đánh giá Rubric & Chốt/Công bố/Mở khóa điểm**, **Trung tâm Thông báo đa kênh (`Notifier` & `NotificationService`)**, **Dashboard Thống kê tổng hợp (SV, GV, Giáo vụ)** và **Điều phối QA/E2E/Kiểm thử tải toàn hệ thống (`500 CCU`)** |
| **Bảng CSDL sở hữu** | `Evaluations`, `Notifications` (2 bảng lõi + truy vấn tổng hợp read-only từ `Internships`, `InternshipPeriod`, `Reports`, `WeeklyLogs`, `JobPosts`, `Companies`, `StudentProfiles`) |
| **Thành phần Backend** | `EvaluationService`, `ScoringCalculator` (`CalculateRubricScore`, `CalculateFinalScore`), `NotificationService`, `Notifier`, `DashboardService` (`AdminAsync`, `LecturerAsync`, `StudentAsync`), `InternshipEntities.cs` (`Evaluation`), `SystemEntities.cs` (`Notification`), `InternshipEnums.cs` (`EvaluatorRole`, `NotificationChannel`) |
| **API Endpoints (14 API + QA)** | `/api/evaluations/*` (6 API: `template/{role}`, `internship/{id}`, `POST`, `internship/{id}/finalize`, `internship/{id}/publish`, `internship/{id}/unlock`), `POST /api/periods/{id}/publish-scores`, `/api/notifications/*` (4 API: `GET`, `POST read`, `POST {id}/read`, `POST broadcast`), `GET /api/dashboard/student`, `GET /api/dashboard/lecturer`, `GET /api/admin/stats` |
| **Màn hình Frontend** | **Sinh viên:** `/app/ket-qua` (`MyResultsPage`), `/app/thong-bao` (`NotificationsPage`), Dashboard SV<br>**Giảng viên:** `/app/cham-diem` (`LecturerGradingPage`), Dashboard GV<br>**Doanh nghiệp:** `/app/danh-gia` (`EmployerEvaluationsPage`)<br>**Giáo vụ (`Admin`):** `/app/diem` (`AdminGradesPage`), `/app/thong-ke` (`AdminStatsPage`), Dashboard Giáo vụ |

---

## 2. Nghiệp vụ cốt lõi & Quy tắc nghiệp vụ (Business Rules)

### 2.1 Quy tắc nghiệp vụ áp dụng cho Thành viên 5

| Mã | Quy tắc nghiệp vụ | Cơ chế thiết kế & thực thi |
|---|---|---|
| `BR-14` | Điểm đạt khi `FinalScore >= PeriodConfig.PassScore` (mặc định `5.0`) **và không thành phần bắt buộc nào bằng `0`** (mọi thành phần có trọng số `> 0` trong công thức đợt đều bắt buộc). | `ScoringCalculator.CalculateFinalScore` kiểm tra tất cả thành phần có `Weight > 0`: nếu thiếu → chặn chốt điểm; nếu có thành phần `<= 0` → `Passed = false` kèm `FailReason`. |
| `BR-15` | Điểm đã công bố chỉ được phép chỉnh sửa khi **Giáo vụ mở khóa** (`UnlockAsync`), bắt buộc nhập lý do (`UnlockReason`) và lưu vết giá trị cũ/mới trong `AuditLogs`. | `EvaluationService.UnlockAsync` kiểm tra `Role.Admin`, mở khóa `Evaluation.IsLocked = false` và `Internship.IsScoreLocked = false`, ghi `UnlockedByUserId`, `UnlockedAt`, `AuditLog`. |
| `BR-16` | Không xóa cứng bản ghi `Evaluation` hay điểm đã công bố; mọi thay đổi trạng thái lưu vết đầy đủ. | Chỉ chuyển `IsDraft` → đã nộp → `IsLocked`, hoặc `Passed`/`Failed` qua công bố điểm. |
| `BR-19` | **Liên thông Blockchain với Nhóm trưởng (TV1):** Nếu hồ sơ đã cấp chứng nhận Blockchain bị mở khóa và sửa điểm/kết quả, hệ thống phải thu hồi bản ghi Blockchain cũ (`RevokeAsync`) để cấp bản thay thế (`ReplacedById`). | `EvaluationService.UnlockAsync` gọi thu hồi bản ghi `Confirmed`/`Sent`/`Queued` gắn với `InternshipId` trước khi mở khóa điểm; `IsScorePublished && IsScoreLocked && Passed` mở điều kiện cấp chứng nhận (`BR-17`). |
| `BR-27` | Điểm thành phần và rubric giữ 2 chữ số thập phân ở khâu tổng hợp; chỉ làm tròn điểm tổng kết (`FinalScore`) **1 chữ số thập phân (`half-up`)** (`MidpointRounding.AwayFromZero`) rồi mới so với `PassScore`. | `ScoringCalculator.RoundOneDecimal` áp dụng ở bước cuối trước khi so sánh `< config.PassScore`. |
| `BR-28` | Trường hợp doanh nghiệp không nộp phiếu đánh giá sau hạn (`GradingDeadline`), Giáo vụ xử lý nhập điểm thay hoặc khóa hồ sơ theo quy chế, **không tự động gán điểm 0**. | Không có job tự ghi `0` cho `EvaluatorRole.Company`; hiển thị danh sách thiếu phiếu tại `/app/diem` để Giáo vụ xử lý có `AuditLog`. |

### 2.2 Vòng đời Chấm điểm Rubric, Công bố & Khóa điểm

```mermaid
stateDiagram-v2
    state "Nháp Rubric (IsDraft = true)" as Draft
    state "Đã nộp phiếu (IsDraft = false)" as Submitted
    state "Đã tổng kết (Passed / Failed)" as Finalized
    state "Đã công bố & Khóa (Published + Locked)" as Locked
    state "Mở khóa sửa điểm (BR-15 / BR-19)" as Unlocked

    [*] --> Draft: "DN / GVHD / GVPB lưu tạm điểm tiêu chí"
    Draft --> Submitted: "Nộp phiếu chính thức (CalculateRubricScore)"
    Submitted --> Finalized: "Giáo vụ FinalizeAsync (BR-14, BR-27)"
    Finalized --> Locked: "PublishOneAsync / PublishPeriodAsync (BR-17 mở cấp QR)"
    Locked --> Unlocked: "Admin UnlockAsync + Lý do (BR-15, thu hồi QR cũ BR-19)"
    Unlocked --> Submitted: "Cập nhật điểm tiêu chí & nộp lại"
```

> **Tóm tắt quy trình chấm điểm (Text fallback):** Giảng viên (`LecturerProcess`, `LecturerReport`, `Reviewer`) và Doanh nghiệp (`Company`) chấm theo rubric cấu hình sẵn (`Tổng trọng số = 100%` hoặc `1.0`), có thể lưu nháp (`IsDraft = true`) trước khi nộp. Giáo vụ kiểm tra đủ các thành phần bắt buộc (`Weight > 0`) và gọi `FinalizeAsync` để tính `FinalScore` (`BR-14`, `BR-27`), chốt `Passed`/`Failed`. Khi công bố (`PublishOneAsync` hoặc `PublishPeriodAsync`), điểm hiển thị cho sinh viên (`IsScorePublished = true`) và tự động khóa (`IsScoreLocked = true`), kích hoạt điều kiện cấp chứng nhận Blockchain của **Nhóm trưởng (TV1)**. Nếu cần phúc khảo/sửa điểm đã công bố, Giáo vụ thực hiện `UnlockAsync` kèm lý do để thu hồi chứng nhận cũ (`BR-19`) và ghi `AuditLog`.

```mermaid
flowchart LR
    ACT["Tác nhân hệ thống (TV1, TV2, TV3, TV4, TV5)"] --> NOTIF["Notifier / NotificationService"]
    NOTIF --> DBN[("Bảng Notifications")]
    DBN --> WEB["Badge & Trung tâm Thông báo (/app/thong-bao)"]
    NOTIF --> MAIL["Kênh Email (NotificationChannel.Email / Both)"]
```

> **Tóm tắt luồng thông báo (Text fallback):** Toàn bộ 5 thành viên dùng chung `Notifier` / `NotificationService` để phát sinh bản ghi `Notifications` (lọc theo `UserId`, đếm `Unread`) và gửi kênh Email/Web tùy `NotificationChannel`, hỗ trợ đánh dấu đã đọc đơn lẻ/hàng loạt và gửi thông báo nhóm từ GVHD tới sinh viên mình phụ trách (`BroadcastToMyStudentsAsync`).

**Triển khai Email:** Thông báo chọn kênh `Email` hoặc `Both` được ghi vào `NotificationEmailOutbox` cùng giao dịch với thông báo, sau đó `NotificationEmailWorker` gửi qua Gmail SMTP. Cấu hình bằng biến môi trường `Gmail__Address`, `Gmail__AppPassword` (Google App Password, không dùng mật khẩu tài khoản) và tùy chọn `Gmail__FromName`; không lưu thông tin xác thực trong repo. Worker thử tối đa 5 lần, cách nhau ít nhất 2 phút; Giáo vụ có thể xem email lỗi tại `GET /api/admin/email-outbox/failed` và gửi lại bằng `POST /api/admin/email-outbox/{id}/retry`.

---

## 3. Đặc tả API Endpoints thuộc phạm vi Thành viên 5 (14 API)

### 3.1 Nhóm Đánh giá & Công bố điểm (7 API)

| Method & Path | Quyền | Mô tả nghiệp vụ | Ràng buộc / Ghi chú |
|---|---|---|---|
| `GET /api/evaluations/template/{role}` | `Authenticated` | Lấy bộ tiêu chí rubric chuẩn theo `EvaluatorRole` (`Company`, `LecturerProcess`, `LecturerReport`, `Reviewer`) | Trả danh sách tiêu chí + trọng số (`Tổng = 100%`) |
| `GET /api/evaluations/internship/{id}` | `Authenticated` *(RBAC bản ghi)* | Xem các phiếu đánh giá của 1 hồ sơ thực tập | `BR-16`: ẩn điểm chi tiết với SV nếu `!IsScorePublished`; chặn `Student`/`Company` xem hồ sơ không thuộc mình |
| `POST /api/evaluations` | `CompanyMember` / `Lecturer` / `Admin` | Lưu nháp hoặc nộp phiếu đánh giá rubric (`Criteria[]`, `Score`, `Comment`, `SignedFileUrl`, `IsDraft`) | Chặn nếu đã `IsLocked` hoặc không đúng vai trò phụ trách hồ sơ |
| `POST /api/evaluations/internship/{id}/finalize` | `Admin` | Tổng hợp điểm thành phần theo `PeriodConfig`, tính `FinalScore` (`BR-14`, `BR-27`) và gán `Passed`/`Failed` | Báo lỗi chi tiết thành phần còn thiếu |
| `POST /api/evaluations/internship/{id}/publish` | `Admin` | Công bố & khóa điểm cho 1 hồ sơ (`IsScorePublished = true`, `IsScoreLocked = true`) | Gửi thông báo `EvaluationPublished` cho SV |
| `POST /api/evaluations/internship/{id}/unlock` | `Admin` | Mở khóa điểm đã công bố kèm `UnlockReason` (`BR-15`) | Thu hồi bản ghi Blockchain cũ nếu có (`BR-19`), ghi `AuditLog` |
| `POST /api/periods/{id}/publish-scores` | `Admin` | Công bố & khóa điểm hàng loạt cho toàn bộ hồ sơ đã chốt kết quả trong đợt | Trả về số lượng hồ sơ đã công bố |

### 3.2 Nhóm Thông báo & Bảng điều khiển Thống kê (7 API)

| Method & Path | Quyền | Mô tả nghiệp vụ | Ràng buộc / Ghi chú |
|---|---|---|---|
| `GET /api/notifications` | `Authenticated` | Lấy danh sách thông báo cá nhân (`unreadOnly`, `take`) + tổng số chưa đọc (`Unread`) | Lọc tuyệt đối theo `me.UserId` |
| `POST /api/notifications/read` | `Authenticated` | Đánh dấu đã đọc toàn bộ thông báo của người dùng hiện tại | Cập nhật `IsRead = true`, `ReadAt` |
| `POST /api/notifications/{id}/read` | `Authenticated` | Đánh dấu đã đọc 1 thông báo cụ thể | Kiểm tra `Notification.UserId == me.UserId` |
| `POST /api/notifications/broadcast` | `Lecturer` / `Admin` | Gửi thông báo hàng loạt tới sinh viên đang hướng dẫn (hoặc theo phạm vi quyền) | `BroadcastToMyStudentsAsync` |
| `GET /api/dashboard/student` | `Student` | Thống kê tổng hợp cho SV: hồ sơ hiện tại, tiến độ nhật ký, đề cương/báo cáo, điểm & thông báo | Đọc tổng hợp `Internships`, `WeeklyLogs`, `Reports`, `Notifications` |
| `GET /api/dashboard/lecturer` | `Lecturer` | Thống kê GVHD/GVPB: số SV hướng dẫn/phản biện, nhật ký/đề cương chờ duyệt, SV chậm tiến độ | Dùng chung cảnh báo `BR-24` từ `TrackingService` |
| `GET /api/admin/stats` | `Admin` | Thống kê toàn trường/khoa theo `periodId`: SV đăng ký, DN xác thực, tin tuyển dụng, tỷ lệ đạt, tiến độ chấm điểm | Dữ liệu cho biểu đồ & báo cáo tại `/app/thong-ke` |

---

## 4. Giao diện Frontend & Nhiệm vụ QA Toàn hệ thống

### 4.1 Màn hình Frontend thuộc Thành viên 5

| Tuyến đường (`router.tsx`) | Component | Vai trò truy cập | Chức năng chính |
|---|---|---|---|
| `/app/ket-qua` | `MyResultsPage` | `Student` | Xem điểm thành phần (DN, quá trình, báo cáo, phản biện), `FinalScore`, kết quả `Đạt`/`Không đạt` (chỉ hiển thị sau công bố `BR-16`) |
| `/app/thong-bao` | `NotificationsPage` | Mọi vai trò đăng nhập | Xem lịch sử thông báo, lọc chưa đọc, bấm điều hướng tới hồ sơ liên quan (`ReferenceId`), đánh dấu đã đọc |
| `/app/cham-diem` | `LecturerGradingPage` | `Lecturer` | Chấm điểm rubric cho SV hướng dẫn (`LecturerProcess`, `LecturerReport`) và SV phản biện (`Reviewer`), gửi broadcast nhắc nhở SV |
| `/app/danh-gia` | `EmployerEvaluationsPage` | `CompanyMember` | Doanh nghiệp/Mentor chấm rubric thực tập sinh và tải lên phiếu đánh giá có ký tên (`SignedFileUrl`) |
| `/app/diem` | `AdminGradesPage` | `Admin` | Theo dõi thiếu phiếu (`BR-28`), chốt điểm (`Finalize`), công bố đơn lẻ/hàng loạt theo đợt và mở khóa phúc khảo (`BR-15`) |
| `/app/thong-ke` | `AdminStatsPage` | `Admin` | Biểu đồ tiến độ theo đợt, tỷ lệ Đạt/Chưa đạt, số liệu DN/tin tuyển dụng và xuất báo cáo thống kê |

### 4.2 Công thức trọng số mặc định & Chuẩn hóa điểm (`ScoringCalculator`)

| Loại thực tập | Doanh nghiệp (`CompanyWeight`) | Quá trình GVHD (`ProcessWeight`) | Báo cáo GVHD (`ReportWeight`) | Phản biện (`ReviewerWeight`) | Mức đạt (`PassScore`) |
|---|---:|---:|---:|---:|---:|
| **TTCS** (`InternshipType.Ttcs`) | `40%` (`0.4`) | `20%` (`0.2`) | `40%` (`0.4`) | `0%` (`0.0`) | `5.0` (không thành phần bắt buộc nào `= 0`) |
| **TTTN** (`InternshipType.Tttn`) | `30%` (`0.3`) | `0%` (`0.0`) | `30%` (`0.3`) | `40%` (`0.4`) | `5.0` (không thành phần bắt buộc nào `= 0`) |

### 4.3 Nhiệm vụ Điều phối QA & Kiểm thử toàn hệ thống
- Lập Test Plan E2E liên thông 5 thành viên: `TV2 (Mở đợt & Import SV/GV) → TV3 (Xác thực DN & Offer 72h) → TV4 (Portal, Kho Tệp & AuditLogs) → Nhóm trưởng TV1 (Duyệt ĐK, Phân công, Nhật ký, Báo cáo) → TV5 (Chấm, Chốt, Công bố & Khóa điểm) → Nhóm trưởng TV1 (Cấp & Xác minh QR Blockchain trên Polygon Amoy + RAG Chatbot)`.
- Triển khai kiểm thử tải kịch bản cao điểm ngày mở đăng ký & công bố điểm (**500 CCU** — độ trễ P95 API trọng yếu, kiểm tra lock/concurrency DB).
- Kiểm thử bảo mật chéo 4 vai trò (`Admin`, `Lecturer`, `CompanyMember`, `Student`) + Khách công khai (không rò rỉ điểm trước `Publish`, IDOR thông báo/phiếu chấm).

---

## 5. Khớp nối dữ liệu & API với Nhóm trưởng (TV1) và các thành viên khác

| Thành viên phối hợp | Điểm khớp nối chuẩn | Ràng buộc đồng bộ |
|---|---|---|
| **Nhóm trưởng (TV1 — ✅ Đã sẵn sàng)** | `Internships` (`Grading` → `Passed`/`Failed`, `IsScorePublished`, `IsScoreLocked`), `BlockchainService.RevokeAsync` (`BR-19`) | Khi `EvaluationService.UnlockAsync` mở khóa điểm hồ sơ đã cấp chứng nhận, bắt buộc gọi thu hồi bản ghi Blockchain cũ (`BR-19`); chỉ `Passed + IsScorePublished + IsScoreLocked` mới mở nút cấp QR (`BR-17`). |
| **TV2 (Nền tảng, Auth & Đợt)** | `PeriodConfig` (4 trọng số & `PassScore`), `PeriodService.CloseAsync` | `ScoringCalculator` đọc trọng số trực tiếp từ `PeriodConfig`; chỉ sau khi TV5 hoàn tất chấm/công bố hết hồ sơ trong đợt thì TV2 mới đóng đợt (`Closed`) được. |
| **TV3 (Doanh nghiệp & Tuyển dụng)** | `CompanyMember` (chấm điểm DN tại `/app/danh-gia`), `JobPosts`/`Applications` (số liệu cho `AdminStats`) | TV5 dùng `Notifier` gửi thông báo cho luồng Offer/Phỏng vấn của TV3 và tổng hợp số liệu tuyển dụng lên `/app/thong-ke`. |
| **TV4 (Portal, Kho Tệp & AuditLogs)** | `FileService` (`evaluation`), `AuditLogs` (`UnlockEvaluation` `BR-15`) | Phiếu đánh giá có ký tên tải qua `/api/files`; mọi lịch sử mở khóa điểm ghi vào `AuditLogs` hiển thị trên `/app/nhat-ky-he-thong`. |

---

## 6. Tiêu chí chấp nhận & Checklist triển khai cho Thành viên 5

### 6.1 Tiêu chí chấp nhận trọng yếu (Given / When / Then)
1. **Tính điểm Rubric & Điểm tổng kết (`BR-14`, `BR-27`):** Cho phiếu rubric có tổng trọng số khác `100%` (hoặc `1.0`) hoặc có điểm ngoài `[0, 10]`, `CalculateRubricScore` từ chối; cho hồ sơ TTTN có điểm các phần hợp lệ nhưng 1 thành phần bắt buộc bằng `0` (dù trung bình `>= 5.0`), `CalculateFinalScore` trả `Passed = false`.
2. **Bảo mật điểm trước công bố (`BR-16`):** Cho hồ sơ đã chốt `Finalize` nhưng `IsScorePublished == false`, khi SV gọi `GET /api/evaluations/internship/{id}` hoặc mở `/app/ket-qua`, hệ thống không trả điểm số.
3. **Mở khóa điểm & Thu hồi Blockchain (`BR-15`, `BR-19`):** Cho hồ sơ `Passed` đã cấp chứng nhận Blockchain (`Confirmed`), khi Giáo vụ gọi `POST /api/evaluations/internship/{id}/unlock` kèm `UnlockReason`, `IsScoreLocked` về `false`, ghi `AuditLog` và bản ghi Blockchain tương ứng tự động chuyển `Revoked`.
4. **DN chậm nộp phiếu (`BR-28`):** Quá `GradingDeadline` mà DN chưa nộp phiếu, hệ thống không tự gán điểm `0`; danh sách thiếu phiếu hiển thị trên `/app/diem` để Giáo vụ xử lý theo quy chế.
5. **Trung tâm Thông báo & Broadcast:** Khi GVHD gửi `POST /api/notifications/broadcast`, chỉ sinh viên thuộc quyền hướng dẫn của GVHD đó nhận được thông báo mới; thông báo của người dùng A không thể bị đánh dấu đã đọc bởi người dùng B.

### 6.2 Checklist công việc triển khai & kiểm thử
- [ ] **ScoringCalculator & EvaluationService:** Hoàn thiện Unit Test cho toàn bộ biên làm tròn `BR-27` (`half-up`), quy tắc liệt `0` điểm (`BR-14`), `TTCS`/`TTTN`, `UnlockAsync` + `BR-19` với `BlockchainService`, và `PublishPeriodAsync`.
- [ ] **NotificationService & Notifier:** Viết Unit Test kiểm tra phân quyền đọc/đánh dấu đã đọc, `BroadcastToMyStudentsAsync` và ma trận sự kiện dùng chung cho toàn nhóm (`PeriodOpened`, `OfferSent`, `Assigned`, `LogSubmitted`, `EvaluationPublished`, `CertificateIssued`).
- [ ] **DashboardService & Frontend (6 màn hình):** Kiểm thử số liệu khớp DB trên `MyResultsPage`, `LecturerGradingPage`, `EmployerEvaluationsPage`, `AdminGradesPage`, `AdminStatsPage`, `NotificationsPage`; đảm bảo không lỗi console và phân quyền chặt chẽ.
- [ ] **Kế hoạch QA & Kiểm thử tải (500 CCU):** Hoàn thiện bộ Test Plan E2E liên thông 5 thành viên (`TV2 → TV3 → TV4 → Nhóm trưởng TV1 → TV5 → Nhóm trưởng TV1`), chạy load test kịch bản công bố điểm / tra cứu, và xuất báo cáo `docs/bao-cao/BaoCao_ThanhVien5.md`.
