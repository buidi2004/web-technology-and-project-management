# RTM tổng hợp — TV2 chuẩn bị

Phạm vi nghiệm thu gói này: M2 và khung ghép, đã hoàn thành. Các dòng F01/F03/F04/F05/F06 được giữ làm bối cảnh và đầu mối cho nhóm; NOT RUN ở các module đó không phải tồn đọng của TV2 trong phạm vi người dùng chốt.

Repository tham khảo main đã đọc tại 92fbbb2; source hiện có nhánh TV2 và commit bàn giao, xem GITHUB-HANDOVER.md; PR/review độc lập vẫn chờ nhóm. Dấu “chờ owner” không phải PASS. Công nghệ hiện hành là SQL Server/.NET 10 theo TECHNOLOGY-UPDATE; kết quả thực thi lấy từ TEST-REPORT và evidence, không suy ra từ việc có code.

| Yêu cầu | Owner | Issue/task đề xuất | Code / contract | Test | Actual / PR/SHA |
| --- | --- | --- | --- | --- | --- |
| F01 auth/allowlist/JWT/revoke | TV1 | M1.1–M1.4 | Chờ M1 | TC01/16, QA01–03 | NOT RUN; chờ owner |
| F02 profile/skills/prefs/identity | TV2 | M2.1 | StudentsService.SaveProfileAsync, StudentProfileValidator, Catalogs.Normalize, ProfilePage | Create_read_update, Invalid_profile, Student_code_in_payload, Null_required_profile_field, Concurrent_profile_creation | Xem báo cáo và nhánh TV2; PR/review chờ nhóm |
| F02 stale atomic collections | TV2 | M2.4 | version token + transaction | Stale_profile_preserves_collections, Concurrent_profile_updates | QA04; xem báo cáo |
| F02 PDF validation và5MiB | TV2 | M2.2/M2.4 | PrivateCvStorage.StageAsync, upload endpoint, FileUpload | Invalid_PDF, Above_5MiB, UI validation | TC05, QA06; xem báo cáo |
| F02 3active/50MiB tổng | TV2 | M2.2/M2.4 | UploadAsync lock account/profile | Two_uploads_at_active_limit, Total_quota_includes_archived | QA05; xem báo cáo |
| F02 list/default/immutable | TV2 | M2.2 | ListAsync, DefaultAsync, CvRef | Changing_default_does_not_change_referenced_cv | TC07; M4 thật chờ ghép |
| F02 file ownership/private | TV2 (+TV4 policy đơn) | M2.2/M2.4 | Owned/OpenContent/download endpoint | Anonymous, Wrong_role, Locked, Ownership_hidden, private bytes | TC16, QA14; M4 policy chờ owner |
| F02 archive/delete lịch sử | TV2 | M2.2/M2.4 | ArchiveAsync/DeleteAsync/cleanup worker | Archive_referenced, Delete_unused_default, Stale_cv_operations | QA06/14; xem báo cáo |
| F02 producer ports/fixtures | TV2 | M2.3 | IStudentReadPort/ICvReadPort, fake/JSON/PDF | Ports_missing, lock requires transaction, contract verify | Consumer TV4/TV5 review chưa có |
| F02 CvPicker | TV2 | M2.1/M2.3 | CvPicker controlled exports | 6 Vitest component tests, gồm preview trong modal lồng | Log vitest.json; ApplyDialog thật chờ TV4 |
| F03 employer/revision/posts | TV3 +TV5UI | M3.1–M3.4 | Chờ M3/5 | TC02–04/13/17, QA07–09 | NOT RUN; chờ owner |
| F04 applications/history | TV4 | M4.1–M4.4 | Chờ M4 | TC06/08–10, QA09–15 | NOT RUN; chờ owner |
| F05 discovery/matching/report | TV5 | M5.1–M5.4 | StudentMatch/catalog mẫu cung cấp bởi M2 | TC14/18, QA16–17 | NOT RUN; chờ owner |
| F06 confirm/decline/cancel | TV4 +TV5report | M4.3/M5.3 | Chờ M4/5 | TC11–12/18, QA10–13/17 | NOT RUN; chờ owner |
| Shared UI responsive/keyboard | TV2 +TV5QA | M2-U01/U02 | AppShell/ui.tsx/styles/RequireStudent | Playwright 36 ca ở360/768/1366, Vitest modal/client/guard | UI fixture log và PNG; integration chờ ghép |
| PDF preview riêng tư | TV2 | M2-U03 | CvPreviewDialog/getCvFile, picker và kho CV | Unit abort/revoke/retry/nested, binary auth/MIME; Playwright và live active/archived | vitest.json, playwright.json, ui-preview/live-m2-preview PNG |
| Điều hướng khi chưa lưu | TV2 | M2-U04 | UnsavedChangesGuard, data router | Cancel/discard/save/Back/beforeunload cleanup; Playwright 3 viewport | vitest.json, playwright.json |
| Trạng thái sử dụng CV | TV2 | M2-C08 | GetUsageAsync/CvUsageDto, CvCard | 6 API cases owner/role/anonymous/readonly; UI delete/retry; DELETE race có kiểm lại | m2-api.trx, vitest.json, playwright.json |
| Checklist có thể bấm | TV2 | M2-U05 | ProfilePage.jumpTo | Focus name/bio/skills/preferences, chuyển CV qua dirty guard trên 3 viewport | playwright.json |
| Shared installation/migration/release | TV1 +TV2 | QA18–20 | Scripts, DevHost guard, build flag guard | test-module, fresh clone, live M2, full E2E | Không thay bằng fixture PASS; xem report |

## Mẫu mỗi owner bổ sung khi tích hợp

Nâng cấp công nghệ 2.0: SQL Server mapping/locking được xác minh bằng toàn bộ SQL Server TRX; FluentValidation bằng các ca invalid/null không ghi DB; Scalar/OpenAPI bằng xUnit và browser render/local asset thật; Radix/Tailwind bằng Vitest focus/busy/nested và Playwright ba viewport; coverlet bằng coverage.cobertura.xml hiện hành, bao gồm async state machines. Hai Word có SHA256 integrity record. Xem TECHNOLOGY-UPDATE, SQLSERVER-MIGRATION và TEST-REPORT.

AC cụ thể -> issue thật -> owner/reviewer -> PR URL -> commit SHA -> TC và setup -> expected HTTP+DB/UI -> actual/result -> đường dẫn evidence -> defect/blocker -> ngày chạy. TV2 tổng hợp, TV5 đối chiếu QA. Không điền lại actual/effort hoặc PR hồi cứu giả.

## RTM mở rộng 2.1

| Yêu cầu | Code | Kiểm chứng |
| --- | --- | --- |
| M2-P06 Năm học Khác | ProfilePage, StudentProfileValidator, year_of_study_other | Other_year*, Legacy_years*, Playwright other year (3 viewport + live) |
| M2-P07 Địa điểm phân cấp | LocationPreferences, Catalogs, city_codes_json | City_preferences*, Invalid_city*, Catalogs_offer*, Vitest LocationPreferences, Playwright |
| M2-C09 Bỏ lưu trữ | RestoreAsync, restore endpoint, CvCard/CvsPage | Restore_*, Concurrent_restore*, Vitest CvCard, Playwright fixture/live |

## RTM mở rộng 2.2

| Yêu cầu | Code | Kiểm chứng |
| --- | --- | --- |
| M2-P08 Nháp riêng theo tài khoản | profileDraftStorage/useProfileDraft/StudentOwnerContext/RequireStudent | 9 unit storage/hook + M1 account context; Playwright reload/restore/discard/clear-on-save/account switch ở 3 viewport |
| M2-C10 Metadata CV riêng | UpdateMetadataAsync/CvMetadataValidator/OwnerCvDto/CvMetadataDialog/CvCard/CvPicker | 12 API SQL Server cases; dialog/card/picker tests, callback strips private fields; browser + live |
| M2-U06 Xem trước hồ sơ | ProfilePreviewDialog/ProfilePage | Preview unit + browser 3 viewport, label/unsaved/no-private-note/keyboard/overflow |
