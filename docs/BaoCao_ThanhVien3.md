# Báo cáo hoàn thiện phần việc Thành viên 3

## Nội dung đã sửa

- Offer yêu cầu vị trí, Mentor thuộc doanh nghiệp và ngày thực tập nằm trong phạm vi đợt; sinh viên xem các điều khoản trước khi xác nhận. Khi chấp nhận, các điều khoản này được chuyển vào hồ sơ `Internship`.
- Hạn Offer hết hiệu lực ngay tại thời điểm hết hạn. Dữ liệu Offer đang chờ từ schema cũ được điền theo thông tin tin tuyển dụng/đợt hiện có để không làm mất luồng đang chạy.
- Giới hạn đơn ứng tuyển được kiểm tra trong transaction, khóa theo hồ sơ sinh viên trên SQL Server. Có thể nộp lại cùng tin sau khi đơn trước đã rút, bị từ chối hoặc hết hạn; index duy nhất cũ được chuyển thành index thường khi khởi động DB cũ.
- Giữ chỉ tiêu sử dụng cập nhật có điều kiện nguyên tử trong cùng transaction với việc tạo Internship và cập nhật trạng thái đơn.
- Tin tuyển dụng chỉ được tạo/sửa cho đợt đang mở và loại tin phải khớp loại đợt. Không duyệt tin nếu doanh nghiệp bị khóa; khóa doanh nghiệp đóng các tin nháp, chờ duyệt, đang tuyển và đủ chỉ tiêu, đồng thời chặn xem/xử lý ứng viên và chấp nhận Offer.
- Đồng bộ mã trạng thái API/frontend và các event thông báo với hợp đồng TV5; cập nhật BA tổng thể và BA TV3.

## Kiểm thử

- Backend unit/workflow tests: **134 passed, 0 failed**.
- Build API: **thành công, 0 warning**.
- Frontend production build: **thành công**.
- Oxlint các file frontend thay đổi: **exit code 0**; còn cảnh báo React ở các đoạn hiện hữu trong hai file màn hình/store.
- Thêm kiểm thử giới hạn 5 đơn, ứng tuyển lại sau trạng thái kết thúc, điều khoản Offer, hết hạn đúng thời điểm, điều kiện đợt/loại tin khi tạo tin và ứng tuyển, cùng khóa doanh nghiệp.

## Cần xác minh thêm khi có SQL Server

Chưa chạy API smoke test hoặc kiểm thử cạnh tranh thực tế trên SQL Server: cổng `localhost:1433` hiện không có dịch vụ và Docker CLI không có trên máy. Cần chạy hai yêu cầu ứng tuyển đồng thời của cùng sinh viên và hai yêu cầu nhận suất cuối để xác nhận hành vi khóa hàng/giao dịch trên SQL Server thật.
