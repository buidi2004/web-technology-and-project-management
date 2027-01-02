# BA CHI TIẾT — THÀNH VIÊN 3

**Người phụ trách** — Minh Chiến (TV4, GitHub `MingJien`), đảm nhiệm phạm vi nghiệp vụ trong BA-TV3.

## Phân hệ Doanh nghiệp, Sàn Tuyển dụng, Ứng tuyển & Offer 72 giờ

> Tài liệu này cụ thể hóa toàn bộ phần việc của **Thành viên 3** từ [BA_He_thong_Quan_ly_Thuc_tap.md](../../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.5), thuộc cơ cấu nhóm **5 thành viên** (`TV1 Nhóm trưởng` đã hoàn thành 100%; `TV2`, `TV3`, `TV4`, `TV5` đang triển khai), đối chiếu trực tiếp với các Entity, Service và Frontend của hệ thống.

---

## 1. Phạm vi sở hữu của Thành viên 3

| Hạng mục | Chi tiết |
|---|---|
| **Vai trò** | Phụ trách trọn vẹn **Phân hệ Doanh nghiệp & Sàn Tuyển dụng**: đăng ký & xác thực pháp lý doanh nghiệp (MST), quản lý thành viên HR/Mentor, đăng/duyệt/đóng & hoàn chỉ tiêu tin tuyển dụng (`BR-22`), luồng sinh viên ứng tuyển tối đa 5 đơn (`BR-05`, `BR-25`), hẹn phỏng vấn, gửi & xác nhận Offer `72 giờ` (`BR-06`, `BR-07`, `BR-08`) tự động sinh hồ sơ thực tập `SystemOffer` |
| **Bảng CSDL sở hữu** | `Companies`, `CompanyMembers`, `JobPosts`, `Applications` (4 bảng lõi + đồng bộ trực tiếp `AcceptedCount`/`Quota` và `OfferExpiresAt`) |
| **Thành phần Backend** | `CompanyService`, `JobPostService`, `ApplicationService`, `AuthService.RegisterCompanyAsync`, `DashboardService.CompanyAsync`, `MaintenanceService.ExpireOffers` / `JobPostService.ExpireAsync`, `UserEntities.cs` (`Company`, `CompanyMember`), `RecruitmentEntities.cs` (`JobPost`, `Application`), `InternshipEnums.cs` (`CompanyVerifyStatus`, `CompanyMemberRole`, `JobPostStatus`, `ApplicationStatus`) |
| **28 API gốc** | `POST /api/auth/register-company`, `/api/companies/*` (8 API: `GET`, `me`, `PUT me`, `me/members`, `POST me/members`, `GET {id}`, `POST {id}/verify`, `POST {id}/lock`), `/api/job-posts/*` (11 API: `GET` công khai, `{id}`, `mine`, `POST`, `PUT {id}`, `clone`, `submit`, `close`, `pending`, `approve`, `reject`), `/api/applications/*` (7 API: `POST`, `mine`, `withdraw`, `accept`, `decline`, `company`, `decision`), `GET /api/dashboard/company` |
| **4 API bổ sung** | Tra cứu và nộp lại hồ sơ, danh sách ngành đang tuyển, lịch sử xử lý đơn |
| **Màn hình Frontend** | **Công khai & Dùng chung:** `/dang-ky-doanh-nghiep` (`CompanyRegisterPage`), `/tra-cuu-doanh-nghiep` (`CompanyReviewPage`), `/tin-thuc-tap` & `/app/tin-thuc-tap` (`JobBoardPage`), `/tin-thuc-tap/:id` & `/app/tin-thuc-tap/:id` (`JobDetailPage`)<br>**Sinh viên:** `/app/don-ung-tuyen` (`MyApplicationsPage`)<br>**Doanh nghiệp:** `/app/doanh-nghiep` (`EmployerProfilePage`), `/app/tin-tuyen-dung`, `/app/tin-tuyen-dung/moi`, `/app/tin-tuyen-dung/:id` (`EmployerPostsPage`, `EmployerPostFormPage`), `/app/ung-vien` (`EmployerCandidatesPage`), `/app/lich-phong-van` (`EmployerInterviewsPage`), `/app/thong-ke-dn` (`EmployerStatsPage`)<br>**Giáo vụ (`Admin`):** `/app/duyet-doanh-nghiep` (`AdminCompaniesPage` — gồm duyệt DN & duyệt tin tuyển dụng) |

---

## 2. Nghiệp vụ cốt lõi & Quy tắc nghiệp vụ (Business Rules)

### 2.1 Quy tắc nghiệp vụ áp dụng cho Thành viên 3

| Mã | Quy tắc nghiệp vụ | Cơ chế thiết kế & thực thi |
|---|---|---|
| `BR-04` | Chỉ doanh nghiệp đã xác thực (`CompanyVerifyStatus.Verified`) mới được gửi/duyệt tin tuyển dụng; mọi tin tuyển dụng bắt buộc qua Giáo vụ duyệt (`Open`) mới hiển thị công khai. | `JobPostService.SubmitAsync` kiểm tra `Company.VerifyStatus == Verified`; `JobPostService.ApproveAsync` yêu cầu `Role.Admin` và chuyển `PendingApproval → Open`. |
| `BR-05` & `BR-25` | Sinh viên có tối đa `5` đơn ứng tuyển **đang xử lý** (`MaxApplicationsPerStudent`) tại cùng một thời điểm. Nhóm trạng thái đang xử lý gồm: `Sent`, `UnderReview`, `Interview`, `Offered`. | `ApplicationService.ApplyAsync` đếm số đơn của `StudentId` có `Status` thuộc `{Sent, UnderReview, Interview, Offered}` và chặn nếu `>= PeriodConfig.MaxApplicationsPerStudent`. |
| `BR-06` | Khi sinh viên xác nhận chấp nhận (`AcceptOfferAsync`) **1 đề nghị (`Offered`)**, hệ thống tự động rút (`Withdrawn`) toàn bộ các đơn còn lại đang ở trạng thái xử lý của sinh viên đó. | Thực thi nguyên tử trong `ApplicationService.AcceptOfferAsync` trước khi khởi tạo bản ghi `Internship` (`Source = SystemOffer`, `Status = Pending`). |
| `BR-07` | Đề nghị nhận (`Offered`) hết hạn sau **72 giờ** (`OfferExpiryDays = 3`) kể từ `OfferedAt` nếu sinh viên không phản hồi (`OfferExpiresAt`). | `AcceptOfferAsync` kiểm tra `OfferExpiresAt >= UtcNow`; `ApplicationService.ExpireOffersAsync` (chạy định kỳ qua `MaintenanceService`) chuyển quá hạn sang `Expired`. |
| `BR-08` | Số sinh viên xác nhận nhận suất (`AcceptedCount`) không được vượt chỉ tiêu tin (`Quota`). | `JobPost.RowVersion` dùng optimistic concurrency (`DbUpdateConcurrencyException`) chống 2 sinh viên cùng chốt suất cuối; khi `AcceptedCount >= Quota` tự chuyển `JobPostStatus.QuotaReached`. |
| `BR-22` | Khi hồ sơ `Internship` nguồn `SystemOffer` bị từ chối hoặc hủy ở phân hệ Nhóm trưởng, hệ thống hoàn `AcceptedCount` trên `JobPost` và mở lại `JobPostStatus.Open` nếu tin vẫn còn hạn (`Deadline >= UtcNow`). | Phía **Nhóm trưởng (TV1)** đã gọi hoàn chỉ tiêu trong `InternshipService.RejectAsync`/`CancelAsync`; phía TV3 phải đảm bảo logic `Quota`/`AcceptedCount`/`QuotaReached`/`Open` nhất quán tuyệt đối. |

### 2.2 Vòng đời Tin tuyển dụng & Đơn ứng tuyển / Offer

```mermaid
stateDiagram-v2
    state "Nháp (Draft)" as Draft
    state "Chờ duyệt (PendingApproval)" as Pending
    state "Đang tuyển (Open)" as Open
    state "Đủ chỉ tiêu (QuotaReached)" as Quota
    state "Hết hạn (Expired)" as Expired
    state "Đã đóng (Closed)" as Closed
    state "Bị từ chối (Rejected)" as Rejected

    [*] --> Draft
    Draft --> Pending: "DN gửi duyệt (khi Verified)"
    Pending --> Open: "Giáo vụ duyệt (BR-04)"
    Pending --> Rejected: "Giáo vụ từ chối (kèm lý do)"
    Rejected --> Draft: "DN chỉnh sửa"
    Open --> Pending: "DN sửa nội dung tin đang tuyển"
    Open --> Quota: "AcceptedCount đạt Quota (BR-08)"
    Quota --> Open: "Hoàn chỉ tiêu (BR-22) khi còn hạn"
    Open --> Expired: "Quá Deadline (MaintenanceService)"
    Open --> Closed: "DN chủ động đóng tin"
```

> **Tóm tắt vòng đời Tin tuyển dụng (Text fallback):** Tin tạo mới ở trạng thái `Draft` (hoặc nhân bản từ `POST /api/job-posts/{id}/clone`). Doanh nghiệp đã xác thực gửi duyệt (`PendingApproval`), Giáo vụ duyệt thành `Open` để hiển thị trên sàn việc làm hoặc từ chối (`Rejected` kèm `RejectionReason`). Khi đủ chỉ tiêu (`AcceptedCount == Quota`), tin tự chuyển `QuotaReached`; nếu có suất được hoàn lại theo `BR-22` và chưa quá `Deadline`, tin mở lại `Open`.

```mermaid
stateDiagram-v2
    state "Đã nộp (Sent)" as Sent
    state "Đang xem xét (UnderReview)" as Review
    state "Phỏng vấn (Interview)" as Interview
    state "Đề nghị nhận (Offered - 72h)" as Offered
    state "SV xác nhận (Accepted)" as Accepted
    state "Từ chối (Rejected)" as Rejected
    state "Đã rút (Withdrawn)" as Withdrawn
    state "Hết hạn (Expired)" as Expired

    [*] --> Sent: "SV ứng tuyển (tối đa 5 đơn BR-05)"
    Sent --> Review: "DN tiếp nhận hồ sơ"
    Review --> Interview: "DN mời phỏng vấn (InterviewAt/Location)"
    Review --> Offered: "DN gửi Offer (tạo hạn 72h BR-07)"
    Interview --> Offered: "DN gửi Offer sau phỏng vấn"
    Review --> Rejected: "DN từ chối"
    Interview --> Rejected: "DN từ chối"
    Offered --> Accepted: "SV xác nhận -> sinh Internship (BR-06)"
    Offered --> Withdrawn: "SV từ chối hoặc bị rút theo BR-06"
    Offered --> Expired: "Quá 72 giờ không phản hồi"
    Sent --> Withdrawn: "SV tự rút hoặc rút theo BR-06"
    Review --> Withdrawn: "SV tự rút hoặc rút theo BR-06"
    Interview --> Withdrawn: "SV tự rút hoặc rút theo BR-06"
    Accepted --> [*]
```

> **Tóm tắt vòng đời Đơn ứng tuyển & Offer (Text fallback):** Sinh viên nộp đơn tối đa 5 đơn đang xử lý (`Sent`, `UnderReview`, `Interview`, `Offered`). Doanh nghiệp xử lý qua `UnderReview` → `Interview` → `Offered` (đồng thời gán `OfferExpiresAt = OfferedAt + 3 ngày`). Khi sinh viên xác nhận (`Accepted`), trong cùng giao dịch hệ thống kiểm tra `RemainingQuota > 0`, tăng `AcceptedCount` (bảo vệ bằng `RowVersion`), tự động rút tất cả đơn đang xử lý khác (`BR-06`) và tạo ngay bản ghi `Internship` (`Source = SystemOffer`, `Status = Pending`).

---

## 3. Đặc tả API Endpoints thuộc phạm vi Thành viên 3 (28 API gốc và 4 API bổ sung)

### 3.1 Nhóm Doanh nghiệp & Xác thực đối tác (9 API gốc và 2 API bổ sung)

| Method & Path | Quyền | Mô tả nghiệp vụ | Ràng buộc / Ghi chú |
|---|---|---|---|
| `POST /api/auth/register-company` | `AllowAnonymous` | Đăng ký doanh nghiệp + tài khoản đại diện đầu tiên | Kiểm tra trùng `TaxCode`/Email; `VerifyStatus = Pending` |
| `POST /api/auth/company-review` | Chủ tài khoản đăng ký, xác thực email và mật khẩu | Xem trạng thái và lý do từ chối tại doanh nghiệp của mình | Không cấp JWT |
| `POST /api/auth/resubmit-company` | Chủ tài khoản đăng ký, xác thực lại | Nộp giấy tờ mới cho hồ sơ bị từ chối | `Rejected → Pending`, giữ MST, chờ Giáo vụ duyệt lại |
| `GET /api/companies` | `Admin` | Danh sách toàn bộ doanh nghiệp (lọc theo `VerifyStatus`, từ khóa) | Phục vụ duyệt MST & quản lý đối tác |
| `GET /api/companies/me` | `CompanyMember` | Xem hồ sơ doanh nghiệp của tài khoản đang đăng nhập | Trả `CompanyDto` |
| `PUT /api/companies/me` | `CompanyMember` | Cập nhật mô tả, website, địa chỉ, logo, giấy phép (`ProofDocumentUrl`) | Không tự đổi được `VerifyStatus` |
| `GET /api/companies/me/members` | `CompanyMember` | Danh sách nhân sự `Hr` / `Mentor` / `Admin` thuộc doanh nghiệp | Lọc đúng theo `CompanyId` |
| `POST /api/companies/me/members` | `CompanyMember` | Mời/thêm tài khoản HR hoặc Mentor cho doanh nghiệp | Gán `CompanyMemberRole` (`Hr`/`Mentor`/`Admin`) |
| `GET /api/companies/{id}` | `Authenticated` | Xem chi tiết thông tin doanh nghiệp theo ID | Dùng trên trang chi tiết tin tuyển dụng |
| `POST /api/companies/{id}/verify` | `Admin` | Xác thực hoặc từ chối hồ sơ pháp lý doanh nghiệp (`Verified`/`Rejected`) | Ghi `VerifiedByUserId`, `VerifiedAt`, `AuditLog` |
| `POST /api/companies/{id}/lock` | `Admin` | Khóa doanh nghiệp vi phạm (`Locked` kèm lý do) | Chặn đăng/gửi tin mới & xử lý ứng viên |

### 3.2 Nhóm Tin tuyển dụng (11 API gốc và 1 API bổ sung)

| Method & Path | Quyền | Mô tả nghiệp vụ | Ràng buộc / Ghi chú |
|---|---|---|---|
| `GET /api/job-posts/majors` | `AllowAnonymous` | Lấy ngành từ toàn bộ tin đủ điều kiện hiển thị | Dùng cho bộ lọc |
| `GET /api/job-posts` | `AllowAnonymous` | Tìm kiếm & phân trang tin tuyển dụng công khai (`Open`) | Lọc `q`, `major`, `workMode`, `internshipType`, `periodId`, `companyId`. Phân trang bằng `page`, `pageSize` và sắp xếp bằng `sort` (`deadline`, `quota`, `title`) |
| `GET /api/job-posts/{id}` | `AllowAnonymous` | Xem chi tiết tin tuyển dụng kèm thông tin doanh nghiệp | Không lộ tin `Draft`/`Pending` của DN khác cho khách |
| `GET /api/job-posts/mine` | `CompanyMember` | Danh sách tin tuyển dụng của doanh nghiệp hiện tại | Lọc theo `JobPostStatus` |
| `POST /api/job-posts` | `CompanyMember` | Tạo tin tuyển dụng mới (`Draft`) | Gắn `CompanyId` từ tài khoản hiện tại |
| `PUT /api/job-posts/{id}` | `CompanyMember` | Cập nhật tin; nếu tin đang `Open` và sửa nội dung chính thì quay lại `PendingApproval` | Kiểm tra sở hữu `CompanyId` |
| `POST /api/job-posts/{id}/clone` | `CompanyMember` | Nhân bản tin tuyển dụng cũ sang `Draft` cho đợt mới | Reset `AcceptedCount = 0` |
| `POST /api/job-posts/{id}/submit` | `CompanyMember` | Gửi tin lên Giáo vụ duyệt (`Draft/Rejected → PendingApproval`) | Bắt buộc DN đã `Verified` (`BR-04`) |
| `POST /api/job-posts/{id}/close` | `CompanyMember` | Chủ động đóng tin tuyển dụng (`Closed`) | Không nhận thêm đơn mới |
| `GET /api/job-posts/pending` | `Admin` | Danh sách tin đang chờ Giáo vụ phê duyệt | Sắp xếp theo thời gian gửi |
| `POST /api/job-posts/{id}/approve` | `Admin` | Duyệt tin tuyển dụng (`PendingApproval → Open`) | Ghi `ApprovedByUserId`, `ApprovedAt` |
| `POST /api/job-posts/{id}/reject` | `Admin` | Từ chối tin tuyển dụng (`Rejected` kèm `RejectionReason`) | Thông báo DN chỉnh sửa lại |

### 3.3 Nhóm Ứng tuyển, Offer 72h & Bảng điều khiển Doanh nghiệp (8 API gốc và 1 API bổ sung)

| Method & Path | Quyền | Mô tả nghiệp vụ | Ràng buộc / Ghi chú |
|---|---|---|---|
| `POST /api/applications` | `Student` | Nộp đơn ứng tuyển vào tin `Open` kèm `CvUrl`, `CoverLetter` | Kiểm tra `BR-05` (`< 5` đơn xử lý), không trùng tin chưa rút/hủy |
| `GET /api/applications/{id}/history` | Chủ đơn hoặc HR/quản trị doanh nghiệp sở hữu tin | Xem lịch sử thao tác mới | Phần bổ sung từ Baseline 3.1, dùng nhật ký sẵn có. Các API hiện hành giữ nguyên |
| `GET /api/applications/mine` | `Student` | Xem danh sách đơn đã nộp, lịch phỏng vấn & Offer (còn hạn 72h) | Hiển thị đếm ngược `OfferExpiresAt` |
| `POST /api/applications/{id}/withdraw` | `Student` | SV tự rút đơn đang xử lý (`Withdrawn`) | Chặn nếu đã `Accepted` |
| `POST /api/applications/{id}/accept` | `Student` | Chấp nhận Offer trong hạn 72h → rút các đơn khác (`BR-06`) + trừ chỉ tiêu (`BR-08`) + tạo `Internship` (`SystemOffer`) | Trả về `InternshipId`; chống race condition bằng `RowVersion` |
| `POST /api/applications/{id}/decline` | `Student` | Từ chối Offer (`Offered → Withdrawn`) | Ghi lý do từ chối và thông báo cho DN |
| `GET /api/applications/company` | `CompanyMember` | Xem danh sách ứng viên ứng tuyển vào tin của doanh nghiệp | Lọc `jobPostId`, `status`, `major`, `skill` |
| `POST /api/applications/{id}/decision` | `CompanyMember` | Chuyển trạng thái (`UnderReview`, `Interview` kèm lịch/địa điểm, `Offered` 72h, `Rejected`) | Phát thông báo sang TV5 (`Notifier`) |
| `GET /api/dashboard/company` | `CompanyMember` | Thống kê tuyển dụng & thực tập sinh cho bảng điều khiển DN | Số tin mở, ứng viên theo trạng thái, Offer chờ phản hồi |

---

## 4. Giao diện Frontend & Phân quyền RBAC

| Tuyến đường (`router.tsx`) | Component | Vai trò truy cập | Chức năng chính |
|---|---|---|---|
| `/tra-cuu-doanh-nghiep` | `CompanyReviewPage` | Chủ tài khoản đăng ký | Tra cứu, xem lý do và thay giấy tờ khi bị từ chối |
| `/dang-ky-doanh-nghiep` | `CompanyRegisterPage` | Công khai | Form đăng ký đối tác (MST, giấy phép, người đại diện, tài khoản đầu tiên) |
| `/tin-thuc-tap`, `/app/tin-thuc-tap`, `/tin-thuc-tap/:id` | `JobBoardPage`, `JobDetailPage` | Công khai & Tất cả vai trò | Tìm kiếm tin theo chuyên ngành, hình thức (`Onsite`/`Hybrid`/`Remote`), đợt, nút ứng tuyển ngay cho SV |
| `/app/don-ung-tuyen` | `MyApplicationsPage` | `Student` | Theo dõi trạng thái đơn (`Sent`..`Offered`), xem lịch phỏng vấn, bấm `Chấp nhận Offer` / `Từ chối` / `Rút đơn` |
| `/app/doanh-nghiep` | `EmployerProfilePage` | `CompanyMember` | Cập nhật hồ sơ pháp lý DN & quản lý thành viên `HR`/`Mentor` |
| `/app/tin-tuyen-dung`, `.../moi`, `.../:id` | `EmployerPostsPage`, `EmployerPostFormPage` | `CompanyMember` | Tạo/sửa/nhân bản/gửi duyệt/đóng tin tuyển dụng; theo dõi `AcceptedCount / Quota` |
| `/app/ung-vien`, `/app/lich-phong-van`, `/app/thong-ke-dn` | `EmployerCandidatesPage`, `EmployerInterviewsPage`, `EmployerStatsPage` | `CompanyMember` | Lọc ứng viên, gửi lịch phỏng vấn, phát Offer 72h & xem biểu đồ tuyển dụng DN |
| `/app/duyet-doanh-nghiep` | `AdminCompaniesPage` | `Admin` | Xác thực/khóa doanh nghiệp (MST, giấy phép) và duyệt/từ chối tin tuyển dụng |

---

## 5. Khớp nối dữ liệu & API với Nhóm trưởng (TV1) và các thành viên khác

| Thành viên phối hợp | Điểm khớp nối chuẩn | Ràng buộc đồng bộ |
|---|---|---|
| **Nhóm trưởng (TV1 — ✅ Đã sẵn sàng)** | `ApplicationService.AcceptOfferAsync` ↔ `Internships` (`Source = SystemOffer`, `Status = Pending`, `ApplicationId`) & `JobPost` (`BR-22`) | Transaction tạo `Internship` đã liên thông chặt với `InternshipService`: khi Giáo vụ từ chối/hủy hồ sơ `SystemOffer`, `ReleaseJobQuotaIfOfferAsync` ở phía Nhóm trưởng tự trừ `AcceptedCount` và mở lại `JobPostStatus.Open`. Nếu TV3 thay đổi trạng thái `JobPost`/`Application`, bắt buộc chạy lại test `BR-22` và `InternshipEndToEndWorkflowTests`. |
| **TV2 (Nền tảng, Auth & Đợt)** | `Users` (`Role.CompanyMember`), `Periods` (`Open` & `PeriodConfig`) | DN chỉ tạo/mở tin cho đợt hợp lệ đang mở (`PeriodStatus.Open`). |
| **TV4 (Portal, Kho Tệp & AuditLogs)** | `FileService` (`/api/files`), `AuditLogs`, `dthu_jobs_seed.json`, `HomePage` | Giấy phép ĐKKD (`company`) và CV ứng tuyển (`cv`) dùng chung `/api/files`; thao tác duyệt/khóa DN ghi `AuditLog`; tin mở hiển thị trên Portal. |
| **TV5 (Đánh giá, Thông báo & QA)** | `Notifier` (các sự kiện `ApplicationSubmitted`, `InterviewScheduled`, `OfferSent`, `OfferAccepted`, `CompanyVerified`, `JobPostDecision`) | Dùng chung event/channel của `NotificationService`; TV3 cung cấp dữ liệu tuyển dụng cho `AdminStats` và tham gia test đồng thời (concurrent `AcceptOfferAsync` kiểm chứng `BR-08`). |

---

## 6. Tiêu chí chấp nhận & Checklist triển khai cho Thành viên 3

> [Báo cáo kiểm thử của Minh Chiến](../bao-cao/BaoCao_ThanhVien3.md) ghi nhận kết quả tự động trên SQL Server 2022 và Chromium. Phần liên thông với TV1 chạy bằng dịch vụ chung của nhóm. Việc nhóm trưởng nghiệm thu trực tiếp và quyết định gộp PR vẫn thuộc bước rà soát của nhóm.

### 6.1 Tiêu chí chấp nhận trọng yếu (Given / When / Then)
1. **Xác thực DN & Duyệt tin (`BR-04`):** Cho DN ở trạng thái `Pending` hoặc `Locked`, khi gửi tin lên duyệt (`submit`), hệ thống từ chối; khi DN đã `Verified` và Giáo vụ duyệt (`approve`), tin mới xuất hiện tại `GET /api/job-posts`.
2. **Giới hạn 5 đơn xử lý (`BR-05`, `BR-25`):** Cho SV đã có đúng `5` đơn ở các trạng thái `{Sent, UnderReview, Interview, Offered}`, khi nộp đơn thứ 6, API trả lỗi nghiệp vụ; nếu SV rút 1 đơn thì được nộp lại.
3. **Offer 72h & Tự rút đơn khác (`BR-06`, `BR-07`):** Cho SV có 3 đơn đang xử lý trong đó có 1 đơn `Offered` còn hạn, khi gọi `POST /api/applications/{id}/accept`, đơn này chuyển `Accepted`, 2 đơn còn lại tự chuyển `Withdrawn` và tạo đúng 1 bản ghi `Internship` (`SystemOffer`, `Pending`). Nếu `OfferExpiresAt < UtcNow`, API chặn `accept`.
4. **Chống vượt chỉ tiêu đồng thời (`BR-08`):** Cho tin có `Quota = 1, AcceptedCount = 0`, khi 2 SV cùng gọi `accept` song song, chỉ tối đa 1 người thành công (`AcceptedCount = 1`, `Status = QuotaReached`), người còn lại nhận thông báo hết suất (`RowVersion` concurrency).
5. **Hoàn chỉ tiêu (`BR-22`):** Cho tin đang `QuotaReached` còn hạn `Deadline`, khi hồ sơ `SystemOffer` tương ứng bị hủy/từ chối bên Nhóm trưởng, `AcceptedCount` giảm về `Quota - 1` và `JobPost.Status` trở lại `Open`.

### 6.2 Checklist công việc triển khai & kiểm thử
- [x] **CompanyService & JobPostService:** Viết Unit Test đầy đủ cho luồng đăng ký MST, xác thực/khóa DN, CRUD/clone/submit/approve/reject/close/expire tin tuyển dụng và kiểm tra `Verified` (`BR-04`).
- [x] **ApplicationService & Offer 72h:** Viết Unit Test & Integration Test kiểm chứng `BR-05`, `BR-06`, `BR-07`, concurrency `BR-08` (`RowVersion`), `ExpireOffersAsync` và liên thông `AcceptOfferAsync` → `Internship` + `BR-22`.
- [x] **Frontend & RBAC:** Kiểm thử toàn bộ 8 nhóm màn hình (`CompanyRegisterPage`, `JobBoardPage`, `JobDetailPage`, `MyApplicationsPage`, `EmployerProfilePage`, `EmployerPostsPage`, `EmployerCandidatesPage`, `EmployerInterviewsPage`, `EmployerStatsPage`, `AdminCompaniesPage`) trên desktop & mobile, không lỗi console.
- [x] **E2E liên thông & Báo cáo TV3:** Diễn tập luồng `Đăng ký DN → Duyệt DN & Tin → SV Ứng tuyển → Offer 72h → Chấp nhận tạo Internship → Hủy hồ sơ kiểm tra hoàn chỉ tiêu BR-22` cùng Nhóm trưởng và lập `docs/bao-cao/BaoCao_ThanhVien3.md`.
