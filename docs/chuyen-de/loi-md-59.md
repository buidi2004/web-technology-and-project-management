# Báo cáo rà soát lỗi BE ↔ FE (chỉ đọc — không sửa code)

> Ngày rà soát: 2026-01-02
> Phạm vi: `backend/src/Internship.Api/Endpoints/Endpoints.cs` ↔ `frontend/src/lib/api.ts`, `frontend/src/data/store.tsx`, `frontend/src/data/recruitment.ts`, các trang `frontend/src/features/**`.
> Mục tiêu: tìm các trường hợp BE có dữ liệu/chức năng nhưng FE không hiển thị, hiển thị thiếu/sai, hoặc lỗi không được báo cho người dùng.

---

## A. BE có endpoint/tính năng nhưng FE không có UI

| # | Backend | Frontend | Hậu quả |
|---|---|---|---|
| A1 | `GET /api/admin/email-outbox/failed`, `POST /api/admin/email-outbox/{id}/retry` (`Endpoints.cs:92-93`) | `api.failedEmailDeliveries`, `api.retryFailedEmailDelivery` có trong `lib/api.ts:759-764` nhưng **không UI nào gọi** | Admin không biết email nào gửi thất bại và không thể retry → lỗi gửi mail bị "mù" |
| A2 | `GET /api/dashboard/company` (`Endpoints.cs:339+`; `DashboardService.CompanyAsync` trả `posts, openPosts, byStatus, pendingOffers, applications, accepted, acceptRate, activeInterns`) | `api.dashboard('company')` tồn tại nhưng không dùng; `EmployerDashboard` tự tính từ store (`DashboardPage.tsx:445+`) | Các chỉ số chuẩn BE (tỷ lệ chấp nhận, đơn theo trạng thái, đang chờ offer) không hiển thị |
| A3 | `GET /api/companies/{id}` (`Endpoints.cs:135`) | Không có method trong `api.ts` | Không xem được chi tiết DN theo id (chỉ dựa vào list) |
| A4 | `GET /api/admin/kb/documents/{id}` (`Endpoints.cs:281`) | Không dùng (chỉ lấy list `kbDocuments()`) | Không có màn hình chi tiết tài liệu KB theo API chuẩn |
| A5 | `GET /api/extractions/stats`, `POST /api/extractions/{id}/final` (`Endpoints.cs:308,316`) | Không có trong client | Thống kê OCR/trích xuất của BE không bao giờ hiển thị cho admin |
| A6 | `GET /api/internships/{id}` (`Endpoints.cs:185`) | `api.internship(id)` (`api.ts:552`) định nghĩa nhưng **không trang nào gọi**; chi tiết lấy từ list `pageSize=200` | Hồ sơ thứ 201 trở đi không bao giờ hiện trên bất kỳ màn hình nào |

---

## B. BE trả field nhưng FE cắt mất / hiển thị sai

1. **`mapApplication` bỏ nhiều field** (`store.tsx:333`): BE trả `studentName, studentCode, major, credits, skills, interviewNote, rejectionReason` nhưng `Application` của FE không có các field này; `interviewNote` + `rejectionReason` bị gộp chung vào `note` → FE không phân biệt được "ghi chú phỏng vấn" và "lý do từ chối". Employer vẫn thấy tên SV nhờ đoạn tự dựng lại `students` từ raw trong `loadSessionData`, nhưng model/type FE không giữ dữ liệu gốc.

2. **`mapInternship` bỏ field** (`store.tsx:376`): `periodName`, `type`, `lecturerName`, `reviewerName`, `totalWeeks`, `createdAt`, `studentClassName`; `reviewNote` bị map thành `rejectReason` → mọi ghi chú duyệt đều hiển thị như "lý do từ chối".

3. **`mapReport` bỏ** `fileSizeBytes`, `fileSha256`, `isLocked` (`store.tsx:464`) → không hiển thị kích thước/hash để đối chiếu, không biết phiếu bị khóa độc lập với status.

4. **`mapCertificate` bỏ** `fileUrl`, `revokedAt` (`store.tsx:523`); `revokeReason` map sang `reason` → ngày thu hồi chứng nhận không hiển thị (issuer có hiện `revokedAt`, certificate thì không).

5. **`mapEvaluation` bỏ `isDraft`** (`store.tsx:487`; BE `EvaluationDto` có `IsDraft`). Phiếu lưu nháp (`Submit=false`) không phân biệt được với phiếu đã nộp trong store/UI → badge "Đã khóa / Chưa nộp" và danh sách phiếu có thể coi nháp là đã có phiếu.

6. **Cấu hình đợt (`PeriodConfig`) không hiển thị/không cấu hình được trên FE**: BE có `maxApplicationsPerStudent`, `offerExpiryDays`, `changeCompanyWindowWeeks`, `evaluationOpenBeforeEndDays`, `passScore` (đang được BE dùng để chặn nghiệp vụ ở `ApplicationService.cs:83,226`, `EvaluationService.cs:71`, `InternshipService.cs:536`, `PeriodService.cs:124,128`) nhưng FE **không có field nào** trong `mapPeriod`/form đợt (`types.ts:78-95`, `store.tsx:263`, `AdminPages.tsx:69+`).

7. **Công thức tính điểm khác BE**: `finalScoreOf` (`store.tsx:549`) hardcode trọng số TTCS 0.4/0.2/0.4 và TTTN 0.3/0.3/0.4, bỏ qua `period.weights` mà BE dùng; `gradeLabel` (`StudentPages.tsx:51`) hardcode ngưỡng 9/8/6.5/5 trong khi BE có `PassScore` cấu hình được. Hiện `finalScoreOf` chỉ được export chứ chưa dùng UI nên là rủi ro tiềm ẩn; ngưỡng xếp loại hiển thị cũng lệch với `scoreDistribution` của BE (`<5, 5-6.9, 7-8.4, 8.5-10`).

8. **`AdminStatsDto.topCompanies`** BE trả về nhưng FE chỉ khai báo trong type (`types.ts:321`), không render ở đâu (`AdminStatsPage` không dùng).

9. **Dữ liệu bịa/fallback khi BE thiếu field** (`recruitment.ts:38-62`):
   - `size: c.companySize || 'Doanh nghiệp đối tác ĐH Đồng Tháp'` — BE `CompanyDto` không có `companySize` → luôn hiện chuỗi giả.
   - `taxCode: 'Đang cập nhật'`, `address: 'Việt Nam'`, `field: 'Đa ngành nghề'`, `description` tự sinh.
   - `contactName` gán bằng `representativeName`.
   - `mapApplication` tự bịa `offerExpiresAt = updatedAt + 72h` khi BE không trả (`store.tsx:363-366`) → có thể hiển thị hạn offer sai.

10. **Public portal stats** (`store.tsx:685-695`): mặc định `onTrackRatePercent ?? 100`, `verifiedCompanies ?? length`… nếu BE thiếu field thì hiển thị số ước lượng chứ không phải số thật.

11. **Đăng ký doanh nghiệp**: BE `RegisterCompanyRequest` (`AuthService.cs:13-16`) có `Position` optional, FE form không có và store không gửi; FE gửi thêm `size`/`email` mà BE bỏ qua (`store.tsx:1511-1533`, `PublicPages.tsx:497`).

12. **Notification `referenceId`**: đã map (`store.tsx:585-605`, `858-875`) và chỉ hiển thị dạng `#xxxx` ở `NotificationsPage.tsx:166` — không dùng để deep-link tới đối tượng liên quan (chỉ điều hướng theo `type`/`title`).

13. **VerifyResult**: BE `BlockchainService.VerifyResult` có `RevokedAt`, `RevokeReason`; FE map trong `store.tsx:1960+` nhưng trang public verify (`PublicPages.tsx`) không hiển thị thời điểm/lý do thu hồi (chỉ hiện trạng thái `revoked`).

---

## C. Lỗi/trạng thái thất bại không được báo cho người dùng

1. **`loadSessionData` nuốt toàn bộ lỗi tải** (`store.tsx:715-1057`): mọi request nền đều `.catch(() => [])` / `.catch(() => ({items:[]}))` (internships, notifications, certificates, change-requests, periods, jobs, issuers, lagging, pending logs, applications, company, admin data, admin users, news, gallery, KB). Nếu API 500/403/timeout, người dùng chỉ thấy **danh sách trống như "chưa có dữ liệu"**, không có toast/banner. Khối `catch` thông báo ở `login` (`store.tsx:1163-1165`) và session-restore gần như không bao giờ chạy tới. `refreshData()` cũng không bao giờ báo lỗi.

2. **`hydratePublic` catch rỗng** (`store.tsx:701-703`): lỗi tải tin/đợt/portal ở trang public bị ignore hoàn toàn.

3. **Giới hạn ẩn khi hydrate chi tiết** (`store.tsx:772`): chỉ tải logs/reports/evaluations/meetings cho `mappedInternships.slice(0, 40)`; danh sách internships lấy `pageSize=200`. Với admin/giảng viên có >40 hồ sơ, các hồ sơ sau **mất nhật ký, báo cáo, điểm, lịch hẹn** trên UI mà không có thông báo; >200 hồ sơ thì mất hẳn khỏi danh sách.

4. **`api.companyMembers()` lỗi bị nuốt ở 3 chỗ** trong `EmployerPages.tsx` (dòng ~366, 580, 974: `.catch(() => undefined)`): danh sách thành viên/mentor trống → không gán được mentor mà không biết vì sao (dropdown chỉ có "Chưa phân công").

5. **`AdminKnowledgePage` lỗi tải thống kê KB/analytics bị nuốt** (`AdminKnowledgePage.tsx:86-108`): panel thống kê đứng yên với số 0/trống, không báo lỗi.

6. **`useRubricTemplate` fallback im lặng** (`lib/use-rubric-template.ts`): khi `GET /api/evaluations/template/{role}` lỗi, UI dùng bộ tiêu chí tĩnh local (trọng số/tiêu chí có thể khác BE) mà không cảnh báo; điểm người dùng chấm có thể lệch chuẩn BE.

7. **Notification không có báo lỗi khi auto-refresh** (`store.tsx:591-613`): effect polling `api.notifications(...)` catch rỗng — nếu lỗi, chuông thông báo im lặng giữ cache cũ.

8. **`api.extractCompanyProof` trong dialog OCR** (`AdminPages.tsx:864-868`) không có try/catch → lỗi reject thành unhandled promise, không toast.

9. **Bulk actions qua `runMutation` KHÔNG phải lỗi im lặng**: phần lớn hành động đi qua `runMutation` (`store.tsx:1198-1210`) đã `notify(..., 'destructive')` trước khi rethrow, nên các `.catch(() => undefined)` ở nút bấm (ví dụ `togglePeriod`, `decideCompany`, `decidePost`, `assignLecturer`, `autoAssignPeriod`, `recordEvaluationHash`, `withdrawApplication`, `updateStudent`, `submitPost`/`close`) **vẫn có toast lỗi**. Chỉ các chỗ gọi `api.*` trực tiếp không bọc try/catch (mục 4, 5, 8 ở trên) mới thực sự nuốt lỗi.

---

## D. Ghi chú nhỏ khác

- `mapPeriod` tạo `code` từ 8 ký tự đầu của GUID; BE `PeriodDto` không có `code` riêng — chỉ là hiển thị.
- `AdminAuditPage` map `actorEmail` → hiển thị tên giảng viên từ `state.lecturers`; nếu list lecturers chưa tải có thể hiển thị fallback.
- Một số fallback trong `mapLog`/`mapReport` dùng `new Date().toISOString()` khi BE thiếu `submittedAt/createdAt` → hiển thị giờ hiện tại thay vì báo thiếu dữ liệu.
