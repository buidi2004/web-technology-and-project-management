# Checklist nhận gói TV2/M2 2.0

Phạm vi: M2 thực tế và khung ghép; các kết quả cuối xem TEST-REPORT. Không yêu cầu TV2 phát triển module thật của các TV khác.

| Nhóm nhận | Đầu ra TV2 | Điểm cần cắm |
| --- | --- | --- |
| TV1/backend | .NET/EF 10, SQL Server mapping, DI, IStudentsDbContext, locking và ErrorDto | AppDbContext/transaction/migration chung, đồng bộ package 10.0.16 |
| TV1/auth | IUserReadPort, RequireStudent, configureApi, safeReturnUrl | JWT/account ACTIVE/tokenVersion, mapping role và user identity thật |
| TV4 | Student/CV ports, usage, picker, preview, fake/fixtures | reference adapter, quyền CV theo đơn, transaction apply/archive và event refresh picker |
| TV5 | StudentMatch, catalogs, routes, DTHU-compatible UI token bridge | matching/catalog chung, host data router/UI kit |

- Không copy đè central files hoặc nhân đôi entity/DTO/context.
- Giữ account -> profile -> CV lock ordering, NO ACTION FK và numeric expectedVersion.
- Giữ quota, immutable PDF, protected storage và metadata-aware cleanup.
- Dùng một Tailwind reset, một UI kit/token provider và data router.
- Review main /api + ProblemDetails + roles so với M2 /api/v1 + ErrorDto + STUDENT trước ghép.
- Không đưa DevHost/DevAuth/dev_* và fake ports vào release.
- Word gốc và ZIP MySQL cũ được bảo toàn; công nghệ mới có TECHNOLOGY-UPDATE.
- ZIP hiện hành có SHA256 manifest; fresh install/build và coverage/audit có evidence.
- Nhóm thực hiện review/PR/SHA và E2E tích hợp thật sau bàn giao; không suy ra PASS từ test M2 độc lập.
# Kiểm tra bổ sung cho M2 2.1

- [ ] TV1 đưa hai cột nullable trong contracts/sqlserver/20261214-profile-preferences.sql vào migration chung, kiểm dữ liệu cũ và chạy lại migration không mất dữ liệu.
- [ ] Consumer hồ sơ nhận yearOfStudy=0 (Khác), yearOfStudyOther nullable và preferredLocations bổ sung; client cũ vẫn có thể bỏ các trường mới.
- [ ] Catalog dùng đủ 34 tỉnh và catalog cities có quan hệ provinceCode; nhóm không coi khu vực đô thị quen thuộc là đơn vị hành chính hiện hành.
- [ ] TV4 kiểm CV vừa bỏ lưu trữ lại có thể được chọn qua ICvReadPort; history/reference không bị đổi, quota tối đa 3 active và expectedVersion được giữ.
- [ ] TV5 tiếp tục matching theo preferredProvinceCodes; matching đến khu vực là thay đổi riêng cần thống nhất.


## Kiểm tra bổ sung cho M2 2.2

- [ ] TV1 đưa display_name/private_note vào migration chung; kiểm dữ liệu CV cũ giữ nguyên.
- [ ] Owner-list consumer chuyển schema sang OwnerCvDto; shared CvRef và ICvReadPort vẫn sáu trường.
- [ ] M1 bọc StudentOwnerProvider/RequireStudent theo auth userId, remount khi đổi tài khoản; gọi clearProfileDraft(userId) khi logout/xóa local data.
- [ ] TV4 kiểm CvPicker.onLoaded chỉ trả CvRef, onChange chỉ trả cvId; không đưa tên/ghi chú riêng vào application snapshot.
- [ ] Kiểm khôi phục nháp có version mới trên host thật; preview không tự gửi API hoặc công khai hồ sơ.
