# TV2/M2 2.1 — Năm học, địa điểm và bỏ lưu trữ CV

Thay đổi theo yêu cầu ngày 14/12/2026. Hai Word gốc được giữ nguyên; đây là phần mở rộng được người dùng yêu cầu, không tự ghi lại đặc tả ban đầu.

## Hành vi trên giao diện

- Năm học mặc định là năm 4. Danh sách gồm năm 1–4 và Khác. Khác hiển thị một ô văn bản tối đa 100 ký tự, hoàn toàn không bắt buộc. Chuyển về năm 1–4 sẽ bỏ nội dung ô này. Hồ sơ cũ năm 5–8 hiển thị dưới Khác với ghi chú tương ứng.
- Địa điểm có 34 tỉnh/thành phố, với nhóm lựa chọn gợi ý cho ngành IT đặt trước. Chọn tỉnh rồi mới chọn thành phố/khu vực, có thể chọn toàn tỉnh hoặc thêm nhiều địa điểm. Đổi tỉnh xóa lựa chọn khu vực đang soạn; chỉ các mục đã nhấn Thêm địa điểm được lưu. Có thể bỏ từng mục. Không chọn địa điểm nghĩa là không giới hạn địa điểm.
- Danh sách thứ hai gồm 93 khu vực đô thị được chọn lọc, có ít nhất một khu vực cho mỗi tỉnh. Đây không phải danh sách toàn bộ xã/phường hay danh mục thành phố hành chính hiện hành. Tên khu vực có thể là tên thành phố trước sắp xếp, được ghi rõ trong UI để tránh hiểu sai.
- Nút Bỏ lưu trữ nằm trực tiếp trên CV đã lưu trữ. Có xác nhận trước khi gửi; phục hồi vào nhóm Đang hoạt động, giữ nguyên ID, tệp, ngày tải, lịch sử đơn và tổng dung lượng. Không tự đặt làm CV mặc định. Nếu đã có 3 CV hoạt động thì nút bị khóa và API cũng chặn bằng transaction.

Nguồn đối chiếu 34 tỉnh/thành và phạm vi sau sắp xếp: [Chính phủ — 34 đơn vị cấp tỉnh](https://xaydungchinhsach.chinhphu.vn/chi-tiet-34-don-vi-hanh-chinh-cap-tinh-tu-12-6-2025-119250612141845533.htm), [Chính phủ — mô hình hai cấp hoạt động từ 01/07/2025](https://baochinhphu.vn/trung-uong-dang-quoc-hoi-va-chinh-phu-khong-co-chu-truong-tiep-tuc-sap-nhap-tinh-thanh-pho-102251121175323204.htm). Mã tỉnh/khu vực là mã catalog nội bộ dự án, không tuyên bố là mã hành chính quốc gia. Nhóm gợi ý IT là lựa chọn biên tập của sản phẩm, không phải bảng xếp hạng.

## Contract và lưu trữ

`yearOfStudy=0` biểu thị Khác; `yearOfStudyOther` là chuỗi nullable, tối đa 100 ký tự. API tiếp tục nhận 1–8 để tương thích client cũ. Giá trị 1–4 được UI đưa thành lựa chọn chính.

`preferredLocations` là mảng `{provinceCode, cityCodes}` bổ sung tùy chọn trong input/DTO hồ sơ. Danh sách tỉnh của mảng phải khớp tập `preferredProvinceCodes`; mọi cityCode phải thuộc provinceCode tương ứng. `cityCodes: []` là toàn tỉnh. API loại trùng và sắp xếp ổn định. Client cũ không gửi trường này vẫn giữ chi tiết khu vực của các tỉnh được giữ lại; bỏ tỉnh sẽ bỏ cả chi tiết của tỉnh đó. Gửi `preferredLocations: []` cùng `preferredProvinceCodes: []` để xóa toàn bộ.

`StudentMatch` và các producer ports tiếp tục dùng mã tỉnh; điểm matching theo khu vực không tự được thêm vào M5. Ba catalog cũ giữ cấu trúc `{code,label}`. Catalog mới `GET /api/v1/catalogs/cities` trả `{code,label,provinceCode}`.

Endpoint mới: `POST /api/v1/students/me/cvs/{id}/restore`, body `{expectedVersion}`; thành công 204. Yêu cầu STUDENT/owner và account ACTIVE. Lỗi 404 khi không sở hữu, 409 VERSION_CONFLICT / INVALID_STATE_TRANSITION / CV_LIMIT_REACHED. Lock account → profile theo thứ tự hiện có; kiểm quota, cập nhật archivedAt=null và tăng version một lần trong cùng transaction. CV có tham chiếu đơn vẫn có thể phục hồi; quy tắc cấm xóa CV đã dùng giữ nguyên.

SQL Server thêm hai cột nullable, không xóa hoặc nhập lại dữ liệu: `student_profiles.year_of_study_other nvarchar(100)` và `student_preferred_provinces.city_codes_json nvarchar(2000)`. Script [nâng cấp bổ sung](../contracts/sqlserver/20261214-profile-preferences.sql) có thể chạy lặp. DevHost chỉ áp dụng trong Development standalone; TV1 đưa hai cột tương đương vào migration chung và review trước khi triển khai.

## Phân công các mục menu

Theo Phan_cong_va_ban_giao.docx: Khám phá thực tập và Gợi ý thuộc TV5/M5; Đơn ứng tuyển và xác nhận thuộc TV4/M4. TV3 cung cấp dữ liệu doanh nghiệp/tin qua ports. TV2 cung cấp hồ sơ, CV, CvPicker và khung menu; không triển khai thay ba mục đó.

## Kiểm thử

Backend bổ sung các ca cho Khác rỗng/tùy chỉnh, dữ liệu cũ, giới hạn ghi chú, lưu/xóa/giữ khu vực khi client cũ cập nhật, tỉnh không khớp khu vực, catalog đủ tỉnh; phục hồi CV referenced, bytes/history/default, ownership/role/anonymous/stale/state/quota và race restore/upload/restore. Frontend kiểm phụ thuộc tỉnh/khu vực, loại trùng, bỏ địa điểm và nút phục hồi. Playwright chạy luồng mới ở 360/768/1366px và luồng thật API/SQL Server. Số liệu thực thi xem [TEST-REPORT](TEST-REPORT.md).
