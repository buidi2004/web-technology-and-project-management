# BÁO CÁO TRIỂN KHAI & KẾ HOẠCH QA — THÀNH VIÊN 5 (NAM)
## Phân hệ Đánh giá & Chấm điểm Rubric, Trung tâm Thông báo, Thống kê & QA Hệ thống (500 CCU)

> **Dự án:** Hệ thống Quản lý Thực tập — Trường Đại học Đồng Tháp (DThU)  
> **Phạm vi đối chiếu:** [BA_ThanhVien5.md](../ba/BA_ThanhVien5.md) · [BA_He_thong_Quan_ly_Thuc_tap.md](../../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.5)  
> **Cấu trúc chuẩn:** Tách sạch từ `develop`, dùng đúng solution [Internship.slnx](../../backend/Internship.slnx) và quy trình CI [ci.yml](../../.github/workflows/ci.yml) (đã loại bỏ hoàn toàn cấu trúc cũ `tv5/` và `Ctxh.slnx`).

---

## 1. Tổng hợp phạm vi đã triển khai theo BA_ThanhVien5.md

```mermaid
flowchart LR
    UI["Frontend (6 màn hình TV5 + Dashboard 4 vai trò)"] --> API["14 API Endpoints (Endpoints.cs)"]
    API --> SVC["EvaluationService · ScoringCalculator · NotificationService · DashboardService"]
    SVC --> DB[("SQL Server 2022 + EF Core 10")]
    SVC --> BC["Liên thông BR-19 với BlockchainService (TV1)"]
```

> **Mô tả kiến trúc (Text fallback):** 6 màn hình Frontend (`MyResultsPage`, `NotificationsPage`, `LecturerGradingPage`, `EmployerEvaluationsPage`, `AdminGradesPage`, `AdminStatsPage`) cùng các bảng điều khiển tổng quan (`DashboardPage`) gọi đồng bộ 14 API thuộc phạm vi TV5 trên `Endpoints.cs`, xử lý qua `EvaluationService`, `ScoringCalculator`, `NotificationService`, `Notifier` và `DashboardService`, đồng thời liên thông chặt với `BlockchainService` (`BR-19`) của Nhóm trưởng (TV1).

| Thành phần | Tệp triển khai | Nghiệp vụ & Quy tắc đã hoàn thiện |
|---|---|---|
| **Domain Scoring** | [ScoringCalculator.cs](../../backend/src/Internship.Domain/Services/ScoringCalculator.cs) | `CalculateRubricScore` giữ 2 chữ số thập phân (`BR-27`), chặn trọng số âm/lệch 100% hoặc điểm ngoài `[0, 10]`; `CalculateFinalScore` làm tròn `FinalScore` 1 chữ số thập phân `half-up` (`MidpointRounding.AwayFromZero`) trước khi so với `PassScore`, kiểm tra điểm liệt `0` cho mọi thành phần bắt buộc có `Weight > 0` (`BR-14`). |
| **Evaluation Service** | [EvaluationService.cs](../../backend/src/Internship.Application/Services/EvaluationService.cs) | 4 bộ template Rubric chuẩn (`Company`, `LecturerProcess`, `LecturerReport`, `Reviewer`); lưu nháp/nộp khóa phiếu kèm `SignedFileAttachmentId`; `BR-28` cho phép Giáo vụ (`Admin`) nhập điểm thay doanh nghiệp có ghi vết `AdminOverrideEvaluation` (không tự gán điểm `0`); ẩn điểm với SV trước khi công bố (`BR-16`); `FinalizeAsync` chặn chốt khi còn phiếu nháp sau mở khóa; `PublishOneAsync`, `PublishPeriodAsync` (gửi sự kiện `EvaluationPublished`); `UnlockAsync` bắt buộc lý do (`BR-15`) và chặn mở khóa khi còn chứng nhận Blockchain hiệu lực (`BR-19`). |
| **Notification & Dashboard** | [MiscServices.cs](../../backend/src/Internship.Application/Services/MiscServices.cs) · [Common.cs](../../backend/src/Internship.Application/Services/Common.cs) | `NotificationService`: cô lập tuyệt đối theo `me.UserId`, hỗ trợ 2 nhánh `ExecuteUpdateAsync` (SQL Server) / InMemory fallback cho Unit Test, `BroadcastToMyStudentsAsync` cho cả `Lecturer` (chỉ SV mình hướng dẫn) và `Admin` (toàn trường hoặc theo `periodId`, ghi `AuditLog`). `DashboardService`: chống chia cho `0`, bổ sung tỷ lệ đạt, tiến độ chốt/công bố, số hồ sơ thiếu phiếu DN (`BR-28`), số SV phản biện (`reviewStudents`) và che `FinalScore` trước công bố (`BR-16`). |
| **API Endpoints (14 API)** | [Endpoints.cs](../../backend/src/Internship.Api/Endpoints/Endpoints.cs) | Mở đúng phân quyền `POST /api/evaluations` (`CompanyMember`, `Lecturer`, `Admin`) và `POST /api/notifications/broadcast` (`Lecturer`, `Admin`) khớp đặc tả `BA_ThanhVien5.md`. |
| **Frontend (6 màn hình + Dashboard)** | [rubric.ts](../../frontend/src/lib/rubric.ts) · [use-rubric-template.ts](../../frontend/src/lib/use-rubric-template.ts) · [api.ts](../../frontend/src/lib/api.ts) · [types.ts](../../frontend/src/data/types.ts) · [store.tsx](../../frontend/src/data/store.tsx) · [EmployerPages.tsx](../../frontend/src/features/employer/EmployerPages.tsx) · [LecturerPages.tsx](../../frontend/src/features/lecturer/LecturerPages.tsx) · [StudentPages.tsx](../../frontend/src/features/student/StudentPages.tsx) · [AdminPages.tsx](../../frontend/src/features/admin/AdminPages.tsx) · [NotificationsPage.tsx](../../frontend/src/features/shared/NotificationsPage.tsx) · [DashboardPage.tsx](../../frontend/src/features/dashboard/DashboardPage.tsx) | Đồng bộ `14/14` API FE ↔ BE: tải động template Rubric qua `GET /api/evaluations/template/{role}` (fallback `rubric.ts`); tách đủ 3 chế độ chấm GV (`Quá trình TTCS`, `Báo cáo GVHD`, `Phản biện GVPB`); nối upload phiếu đánh giá có ký tên (`evaluation`); bổ sung chốt điểm, công bố cả đợt, lọc thiếu phiếu DN & nhập thay `BR-28` trên `AdminGradesPage`; nối `GET /api/dashboard/student`, `GET /api/dashboard/lecturer`, `GET /api/admin/stats?periodId=...`; siết `BR-16` trên `MyResultsPage`; điều hướng thông báo theo `type`/`referenceId` và sửa lỗi lọc thông báo `AdminDashboard`. |

---

## 2. Danh mục Kiểm thử Tự động (Unit Test, E2E & Load Test 500 CCU)

### 2.1 Bộ Unit Test Backend (xUnit — .NET 10)

| Bộ kiểm thử | Tệp nguồn | Số ca | Phạm vi kiểm chứng |
|---|---|---:|---|
| **Domain — ScoringCalculator** | [ScoringCalculatorEvaluationTests.cs](../../backend/tests/Internship.Domain.UnitTests/ScoringCalculatorEvaluationTests.cs) | 11 | Trọng số `%` và `1.0`, giữ 2 chữ số thập phân rubric (`BR-27`), làm tròn biên `half-up` (`4.95 → 5.0`, `4.94 → 4.9`, `8.45 → 8.5`), công thức `TTCS` (`40/20/40`) & `TTTN` (`30/30/40`), điểm liệt `0` (`BR-14`), chặn trọng số âm/điểm ngoài `[0, 10]`. |
| **Application — EvaluationService** | [EvaluationServiceTests.cs](../../backend/tests/Internship.Application.UnitTests/Evaluation/EvaluationServiceTests.cs) | 12 | 4 template Rubric tổng `100%`, nháp → nộp khóa + tệp ký tên `evaluation`, cửa sổ chấm 7 ngày & chống IDOR DN khác, ngoại lệ SV không nộp báo cáo, `AdminOverrideEvaluation` (`BR-28`), ẩn điểm trước công bố (`BR-16`), `FinalizeAsync` chặn phiếu nháp sau mở khóa, `PublishPeriodAsync` (`EvaluationPublished`), `UnlockAsync` (`BR-15` + `BR-19` với `BlockchainService`). |
| **Application — NotificationService** | [NotificationServiceTests.cs](../../backend/tests/Internship.Application.UnitTests/Evaluation/NotificationServiceTests.cs) | 4 | Lọc cá nhân/chưa đọc, chống user B đánh dấu đọc thông báo user A (IDOR), `BroadcastToMyStudentsAsync` của GVHD (đúng SV hướng dẫn) và Admin (theo đợt + `AuditLog`), chặn `Student` (`403`), ma trận 6 sự kiện chung (`PeriodOpened`, `OfferSent`, `Assigned`, `LogSubmitted`, `EvaluationPublished`, `CertificateIssued`). |
| **Application — DashboardService** | [DashboardServiceTests.cs](../../backend/tests/Internship.Application.UnitTests/Evaluation/DashboardServiceTests.cs) | 3 | `AdminAsync` theo đợt & trường hợp `0` sinh viên không chia cho `0`, `LecturerAsync` đủ `students`/`reviewStudents`/`toGrade`/`toReview`/`lagging`, `StudentAsync` che `FinalScore` trước công bố (`BR-16`) và hiển thị sau công bố kèm `unreadNotifications`/`reportsCount`. |

### 2.2 Kế hoạch Kiểm thử E2E Liên thông 5 Thành viên

```mermaid
flowchart LR
    T2["TV2: Mở đợt & Import SV/GV"] --> T3["TV3: Xác thực DN & Offer 72h"]
    T3 --> T4["TV4: Portal, Kho Tệp & AuditLogs"]
    T4 --> T1A["TV1: Duyệt ĐK, Phân công, Nhật ký, Báo cáo"]
    T1A --> T5["TV5: Chấm Rubric, Chốt, Công bố & Khóa điểm"]
    T5 --> T1B["TV1: Cấp & Xác minh QR Blockchain + RAG Chatbot"]
```

> **Mô tả luồng E2E liên thông (Text fallback):** Luồng kiểm thử liên thông đi qua toàn bộ 5 phân hệ từ TV2 (tạo/mở đợt, kiểm tra tín chỉ) → TV3 (doanh nghiệp xác thực, đăng tin, gửi Offer 72h) → TV4 (lưu tệp đính kèm, nhật ký hệ thống) → TV1 (duyệt đăng ký, phân công GVHD/GVPB, duyệt nhật ký >= 80% & báo cáo cuối) → TV5 (chấm rubric, chốt `BR-14`/`BR-27`, công bố `EvaluationPublished`, mở khóa `BR-15`/`BR-19`) → TV1 (cấp & xác minh chứng nhận Blockchain trên Polygon Amoy).

- Kịch bản tự động chuyên biệt cho TV5: [acceptance_tv5.py](../../backend/tests/e2e/acceptance_tv5.py) (`TV5-E2E-01` .. `TV5-E2E-10`, bao gồm ma trận Negative RBAC và fixture SV001/SV002). Ca BR-19 cần `TV5_UNLOCK_INTERNSHIP_ID` trỏ tới hồ sơ riêng đã có chứng nhận hiệu lực; thiếu fixture được tính là FAIL.
- Kịch bản liên thông InMemory toàn hệ thống đã tích hợp sẵn trong solution: [InternshipEndToEndWorkflowTests.cs](../../backend/tests/Internship.Application.UnitTests/Internship/InternshipEndToEndWorkflowTests.cs).

### 2.3 Kịch bản Kiểm thử Tải Cao điểm 500 CCU

| Hạng mục | Thông số thiết kế |
|---|---|
| **Kịch bản chính** | Ngày mở đợt đăng ký & công bố điểm thực tập — **500 CCU** (tăng tải từ `25 → 150 → 500 VU`, duy trì `60s`, hạ tải `20s`). |
| **Phân bổ lưu lượng** | `45%` Sinh viên tra cứu điểm & thông báo (`/dashboard/student`, `/notifications`) · `25%` Cổng thông tin & sàn tin (`/public/portal`, `/job-posts`) · `18%` Giảng viên chấm điểm (`/dashboard/lecturer`, `/evaluations/template/LecturerReport`) · `12%` Giáo vụ xem thống kê (`/admin/stats`). |
| **Ngưỡng SLA mục tiêu** | Tỷ lệ lỗi `< 1%`, HTTP `5xx` `< 0,5%`, `P95 < 500 ms`, `P99 < 1.200 ms`, không deadlock/lock timeout SQL Server. |
| **Tệp kịch bản** | Kịch bản k6: [load_test_500ccu.js](../../backend/tests/load/load_test_500ccu.js) · Kịch bản Python thuần (không cần k6): [load_test_500ccu.py](../../backend/tests/load/load_test_500ccu.py). |

---

## 3. Hướng dẫn chạy kiểm thử & Xác minh CI

Thực thi trên máy đã cài **.NET 10 SDK**, **Node.js 22**, **Docker (SQL Server 2022)** và **Python 3** (hoặc tự động qua GitHub Actions [ci.yml](../../.github/workflows/ci.yml)):

```bash
# 1. Build & chạy toàn bộ Unit Test Backend (Domain + Application, bao gồm toàn bộ test TV5)
dotnet restore backend/Internship.slnx
dotnet build   backend/Internship.slnx --configuration Release --no-restore
dotnet test    backend/Internship.slnx --configuration Release --no-build --verbosity minimal

# 2. Kiểm tra Lint (oxlint) & Typecheck + Build Frontend
cd frontend
npm ci
npx oxlint src
npm run build
cd ..

# 3. Khởi động SQL Server & Backend API để chạy E2E TV5 và Load Test 500 CCU
docker compose up -d sqlserver
dotnet run --project backend/src/Internship.Api --launch-profile http

# 4. Chạy bộ nghiệm thu E2E TV5 (10 nhóm ca kiểm thử + Negative RBAC)
TV5_UNLOCK_INTERNSHIP_ID=YOUR_TEST_INTERNSHIP_GUID BASE=http://127.0.0.1:5000/api python3 backend/tests/e2e/acceptance_tv5.py

# 5. Chạy kiểm thử tải 500 CCU (chọn k6 hoặc Python thuần)
k6 run -e BASE_URL=http://127.0.0.1:5000/api backend/tests/load/load_test_500ccu.js
# hoặc:
BASE=http://127.0.0.1:5000/api CCU=500 REQUESTS_PER_USER=4 python3 backend/tests/load/load_test_500ccu.py
```

---

## 4. Checklist bàn giao Thành viên 5 (đối chiếu mục 6.2 BA_ThanhVien5.md)

- [x] **ScoringCalculator & EvaluationService:** Hoàn thiện logic `BR-14`, `BR-15`, `BR-16`, `BR-19`, `BR-27`, `BR-28` và bổ sung đầy đủ Unit Test biên làm tròn, điểm liệt `0`, `TTCS`/`TTTN`, `UnlockAsync` và `PublishPeriodAsync`.
- [x] **NotificationService & Notifier:** Hoàn thiện `MarkReadAsync` tương thích cả SQL Server (`ExecuteUpdateAsync`) & InMemory, mở `BroadcastToMyStudentsAsync` cho `Lecturer`/`Admin` kèm Unit Test chống IDOR và ma trận 6 sự kiện dùng chung.
- [x] **DashboardService & Frontend (6 màn hình):** Đồng bộ bộ tiêu chí Rubric FE ↔ BE, tách đủ 3 chế độ chấm GV, nối upload tệp phiếu đánh giá ký tên, hoàn thiện `AdminGradesPage` (chốt điểm, công bố cả đợt, xử lý thiếu phiếu DN `BR-28`, mở khóa `BR-15`), nối `GET /api/admin/stats` trên `AdminStatsPage`, siết `BR-16` trên `MyResultsPage` và sửa lỗi lọc thông báo `AdminDashboard`.
- [x] **Kế hoạch QA & Kiểm thử tải (500 CCU):** Bàn giao kịch bản E2E [acceptance_tv5.py](../../backend/tests/e2e/acceptance_tv5.py), kịch bản tải 500 CCU ([load_test_500ccu.js](../../backend/tests/load/load_test_500ccu.js) & [load_test_500ccu.py](../../backend/tests/load/load_test_500ccu.py)) và báo cáo này (`docs/bao-cao/BaoCao_ThanhVien5.md`).

## 5. Bổ sung sửa lỗi TV5 trên nhánh làm việc

- Điểm rubric/thành phần và `Evaluation.Score` lưu đủ 2 chữ số thập phân; nâng schema SQL Server cũ khi khởi tạo database kiểu `EnsureCreated`.
- Tải tệp chỉ cho uploader, Admin hoặc người có quyền trên hồ sơ được liên kết; tệp phiếu đánh giá phải thuộc người chấm và không được gắn vào nhiều phiếu.
- Email `Email`/`Both` được ghi vào outbox và gửi qua Gmail SMTP; Admin có API xem/gửi lại email hết lượt thử. Cấu hình `Gmail__Address` và `Gmail__AppPassword`; chưa gửi thử tới Gmail thật.
- `AdminStatsPage` hiển thị lỗi khi API thống kê thất bại; E2E đánh FAIL khi thiếu fixture SV001/SV002 hoặc fixture riêng `TV5_UNLOCK_INTERNSHIP_ID`.
- Xác minh trong phiên này: backend unit test `168/168` đạt; API build và frontend production build đạt; `oxlint src` chạy đạt nhưng còn cảnh báo sẵn trong workspace.
- Chưa xác minh: E2E/k6 chưa chạy do thiếu Python/k6; chưa dùng SQL Server thật để kiểm tra nâng schema; Gmail SMTP chưa thử với thông tin xác thực thật.

## 6. Kết quả chạy kiểm thử E2E thật, tải & Unit Test (cập nhật 26/12/2026)

### 6.1 So sánh trước và sau khi nâng cấp [acceptance_tv5.py](../../backend/tests/e2e/acceptance_tv5.py)

- **Môi trường thật:** ASP.NET Core (.NET 10, `http://127.0.0.1:5055/api`, `Blockchain__UseSimulation=true`) + SQL Server 2022 (`internship-sqlserver`, DB `Internship`) + Python `3.9.6`.
- **Baseline (trước khi nâng cấp):** `11/12 PASS`, `1 FAIL` (`TV5-E2E-06`: thiếu `TV5_UNLOCK_INTERNSHIP_ID`); `TV5-E2E-07` gửi `gv=200/{'sent': 0}` nên chưa chứng minh GVHD gửi thông báo tới SV thật; chưa kiểm tra luồng ghi rubric, `BR-14`, `BR-27`, `BR-28`, `AuditLogs` và tải tệp anti-IDOR.
- **Sau khi nâng cấp chuyên sâu:** **`15/15 PASS` trong `5.72s`** (thoát mã `0`).

| Mã ca | Kết quả | Bằng chứng số liệu thực tế |
|---|---|---|
| `TV5-E2E-01` | PASS | 4 template (`Company`, `LecturerProcess`, `LecturerReport`, `Reviewer`) tổng trọng số `100`, không âm; role sai → `400`. |
| `TV5-E2E-02` | PASS | Upload PDF `evaluation` → `200`; chủ tệp `200` (magic `%PDF-`), Admin `200`, `SV002` `403`, Khách `401`. |
| `TV5-E2E-03` | PASS | Đọc nền SQL Server thật (`periods >= 2`, `internships >= 3`). |
| `TV5-E2E-FIXTURE-01/02` | PASS | Seed fixture `SV001` (`acf428e0-...`) và `SV002` (`f32b3cd5-...`). |
| `TV5-E2E-04` | PASS | `SV001` xem 3 phiếu sau công bố (`200`), chặn IDOR `SV002` (`403`), FPT chỉ thấy phiếu `Company` (`200`). |
| `TV5-E2E-05` | PASS | `SV002` chưa công bố → `200`, `count=0` (`BR-16`). |
| `TV5-E2E-06` | PASS | Cấp cert thật (`200`) → thiếu lý do `unlock` (`400`, `BR-15`) → chặn khi còn cert hiệu lực (`409`, `BR-19`) → thu hồi (`200`) → mở khóa (`204`) → chặn `finalize` khi còn phiếu nháp (`409`) → nộp lại → `finalize` (`5.6`, `Passed`) → `publish` (`204`). |
| `TV5-E2E-07` | PASS | Rỗng → `400`; `gv003` gửi → `sent=1` (`SV002` nhận, `SV001` không nhận); Admin theo đợt → `sent=1`; `SV`/`DN` → `403`. |
| `TV5-E2E-08` | PASS | Lọc `unreadOnly=true` chính xác; `SV001` đánh dấu đọc chéo `SV002` bị chặn (`idor_safe=True`); đánh dấu đọc đơn lẻ giảm `unread` đúng 1. |
| `TV5-E2E-09` | PASS | `SV001` `finalScore=8.9`, `SV002` `finalScore=null`; `gv003` `students=1`, `gv006` `reviewStudents=1`; đợt cách ly `passed=1, failed=1, passRate=50%`. |
| `TV5-E2E-10` | PASS | Negative RBAC 4 vai trò + Khách: **`17/17 PASS`**. |
| `TV5-E2E-11` | PASS | Vòng đời ghi rubric trên hồ sơ cách ly: thiếu tiêu chí `400`, điểm `>10` `400`, lưu nháp `200`, nộp khóa kèm PDF `200 (4.9)`, sửa khi khóa `409`, GV sai `403`, tái dùng PDF `409`, `AdminOverrideEvaluation` (`BR-28`) `200`. |
| `TV5-E2E-12` | PASS | `BR-27`: `Company=4.90`, `Report=5.00`, `Reviewer=4.95` → **`4.95` làm tròn `half-up` thành `5.0` (`Passed`)**; `BR-16` ẩn điểm sau `Finalize` trước `Publish`; `publish-scores` trả `published=2` & gửi `EvaluationPublished`; `BR-14`: `Reviewer=0` dù trung bình `6.0` vẫn **`Failed` (`"Điểm phản biện bằng 0"`)**. |
| `TV5-E2E-13` | PASS | `GET /api/admin/email-outbox/failed` → `200` (`failedCount=0`); đủ `6/6` loại `AuditLogs` TV5 (`SubmitEvaluation`, `AdminOverrideEvaluation`, `FinalizeScore`, `PublishScores`, `UnlockScore`, `BroadcastNotification`). |

### 6.2 Tổng hợp kiểm thử tự động khác

| Hạng mục | Kết quả đo thực tế |
|---|---|
| **Backend Unit Tests (`dotnet test backend/Internship.slnx`)** | **`219/219 PASS`** (`20` Domain + `199` Application; `0` Failed, `0` Skipped). |
| **Build API (`Internship.Api.csproj`)** | Thành công (`0` Warning, `0` Error). |
| **Load Test trước tối ưu (`load_test_500ccu.py`, `CCU=100`, `req/user=4`)** | `400/400` HTTP `200` (**`0%` lỗi**), `181.7 RPS`, `duration = 2.20s`, `avg = 377.18 ms`, `P50 = 93.31 ms`, **`P95 = 1612.21 ms`**, `P99 = 2002.64 ms`. |
| **Load Test sau tối ưu `DashboardService` (`CCU=100`, `req/user=4`)** | `400/400` HTTP `200` (**`0%` lỗi**), **`373.0 RPS` (+105%)**, **`duration = 1.07s` (-51%)**, **`avg = 192.45 ms` (-49%)**, **`P50 = 55.76 ms` (-40%)**, **`P95 = 600.40 ms` (-63%)**, **`P99 = 866.68 ms` (-57%)**. |

### 6.3 Tối ưu truy vấn `DashboardService` (`MiscServices.cs`)

- **`AdminAsync`:** Giảm từ **16 truy vấn SQL tuần tự xuống 8** bằng cách gộp phổ điểm + `finalizedCount` + `publishedCount` + `missingCompanyEvaluations` vào 1 `GroupBy(_ => 1)`, dùng lại `GroupBy(Status)` cho `passedCount`/`failedCount`/`pendingInternships`, và gộp đếm `Companies`/`JobPosts` theo `GroupBy(Status)`.
- **`LecturerAsync`:** Giảm 4 truy vấn `Internships` (`students`, `reviewStudents`, `toGrade`, `toReview`) xuống **1 truy vấn** `AsNoTracking()` chiếu 4 cột gọn nhẹ.
- **`StudentAsync`:** Gộp đếm `activeApplications`/`pendingOffers` thành **1 truy vấn**, gộp `reportsCount`/`finalReportSubmitted` thành **1 truy vấn**, thêm `AsNoTracking()` cho đếm thông báo chưa đọc.

### 6.4 Lưu ý còn lại chưa xác minh

- Chạy `GET /api/certificates` với `Blockchain:UseSimulation=false` và `Blockchain:PrivateKey` trống sẽ trả HTTP `500` (`Thiếu cấu hình Blockchain:PrivateKey cho blockchain thật`). Khi triển khai thật cần cấu hình khóa ví hoặc giữ chế độ mô phỏng cho dev/staging.
- `Gmail SMTP` chưa cấu hình (`Gmail__Address`, `Gmail__AppPassword`) nên email vẫn nằm ở trạng thái chờ gửi trong outbox.
- Load test mới đo thực tế ở mức `CCU=100` trên bản build `Debug` cục bộ; cần đo lại `500 CCU` trên bản `Release` (và tối ưu `P95`).
