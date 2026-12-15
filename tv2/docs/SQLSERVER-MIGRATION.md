# SQL Server migration và bảo toàn bản MySQL

Gói 2.0 chuyển công nghệ theo yêu cầu người dùng ngày 13/12/2026, giữ wire contract M2. Hai Word và ZIP MySQL 1.1 không chỉnh sửa. Không tự chuyển hoặc xóa dữ liệu MySQL đã có.

## Thay đổi kỹ thuật đã thực hiện

| Trước | Hiện tại |
| --- | --- |
| MySql.EntityFrameworkCore / UseMySQL | Microsoft.EntityFrameworkCore.SqlServer / UseSqlServer |
| CHAR(36) | uniqueidentifier, GUID app cấp ValueGeneratedNever |
| DATETIME(6) | datetime2(6), gắn UTC khi đọc |
| Converter DateOnly cho Oracle | SQL Server date/DateOnly native |
| SELECT FOR UPDATE | SELECT WITH (UPDLOCK,HOLDLOCK) trong transaction chung |
| MySQL FK 1451 | SQL Server FK 547 -> CV_IN_USE |
| MySQL lock codes | SQL Server 1205/1222/-2 -> RETRY_LATER |
| BIGINT version | Giữ BIGINT version số và expectedVersion |

Database local M2 tại 127.0.0.1,33433, volume m2_sqlserver; storage mới .local/cvs-sqlserver. Bản cũ giữ volume m2_mysql và .local/cvs. Không để cleanup SQL Server quét storage MySQL cũ. .env giữ credential cũ riêng, thêm M2_SQL_SA_PASSWORD ngẫu nhiên; không có trong source ZIP.

## Khi nhóm cần chuyển dữ liệu có sẵn

TV1/TV2 lập mapping ID/auth/profile/CV với schema chung. Sao lưu DB và thư mục private trước; export metadata có GUID/UTC/version, copy bytes theo fileKey sang storage đích và đối chiếu SHA256/size. Import theo thứ tự auth -> profile (default null) -> skills/preferences/CV -> default FK -> references applications; duy trì ID, numeric version và archive state. Mã SV vẫn lấy từ identity owner, không cho client sửa. Kiểm orphan/missing bytes, default không trỏ CV archived/wrong-owner, quota và application references. Chạy test quyền/đồng thời sau import rồi mới chuyển cấu hình host.

Tài liệu này là quy trình cho owner DB, không phải script migrate toàn repository. DevHost EnsureCreated chỉ tạo database M2 độc lập. TV1 tạo/review migration chain chung và rollback; không chạy EnsureCreated lên database nhóm. Nếu SQL Server DB đã tồn tại trước với schema khác, dùng DB mới hoặc migration đã review, không xóa/đổi bảng để ép harness chạy.

## Bổ sung 2.1

Trước khi chạy mã 2.1 trên DB đã có, thêm hai cột nullable theo [script SQL](../contracts/sqlserver/20261214-profile-preferences.sql); DevHost standalone Development tự áp dụng script idempotent. Không dùng EnsureCreated để thay migration của host chung. Input/DTO thêm yearOfStudyOther/preferredLocations tùy chọn, yearOfStudy=0 cho Khác, catalog cities và endpoint POST /students/me/cvs/{id}/restore. Ports matching vẫn theo tỉnh. Xem [quy tắc và tương thích client cũ](PROFILE-CV-UPDATE-2.1.md).

## Bổ sung 2.2

Áp dụng [hai cột metadata nullable](../contracts/sqlserver/20261215-cv-metadata.sql) trên DB đã có trước khi chạy mã mới; DevHost Development standalone tự áp dụng script idempotent. API owner-list dùng OwnerCvDto (CvRef + displayName/privateNote), endpoint PUT /students/me/cvs/{id}/metadata yêu cầu đủ các trường nullable và expectedVersion. CvRef/ICvReadPort không thêm metadata; CvPicker lọc onLoaded về CvRef. Host dùng RequireStudent hoặc StudentOwnerProvider với ID từ auth store, gọi clearProfileDraft(userId) khi logout/xóa dữ liệu cục bộ. Xem [chi tiết 2.2](PROFILE-TOOLS-2.2.md).
