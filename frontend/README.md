# Thực tập số · Frontend

Giao diện hệ thống **Quản lý & Đăng ký Thực tập Sinh viên** của Trường Đại học Đồng Tháp, xây dựng bằng React + TypeScript + Vite trên bộ UI kit `dthu-ui`.

## Chạy dự án

```bash
cd frontend
npm install
npm run dev      # http://localhost:5173
npm run build    # kiểm tra type + build production
npm run lint
```

## Tài khoản demo

Mật khẩu chung: `123456`. Trang đăng nhập có sẵn nút đăng nhập nhanh cho từng vai trò.

| Vai trò | Tài khoản | Nhân sự |
| --- | --- | --- |
| Sinh viên | `SV001` | Nguyễn Thu Hà · K18 CNTT |
| Giảng viên | `GV001` | TS. Phạm Văn Bình · GVHD |
| Nhà tuyển dụng | `NTD001` | Đỗ Thị Mai · Công ty Sao Việt |
| Giáo vụ | `ADMIN` | Nguyễn Thị Kim Ngân · Phòng Đào tạo |

## Kiến trúc

```
src/
  app/            App shell + bảng route (public, /app theo vai trò)
  data/           Kiểu dữ liệu, dữ liệu mẫu, store + localStorage
  features/
    public/       Trang chủ, tin thực tập công khai, xác minh chứng nhận, đăng ký DN
    jobs/         Danh sách & chi tiết tin, luồng ứng tuyển
    student/      Đơn ứng tuyển, đăng ký thực tập, nhật ký, báo cáo, kết quả, chứng nhận
    lecturer/     Sinh viên hướng dẫn, duyệt đề cương, nhật ký, chấm điểm
    employer/     Tin tuyển dụng, ứng viên, thực tập sinh, đánh giá, hồ sơ DN
    admin/        Đợt thực tập, duyệt hồ sơ, doanh nghiệp & tin, phân công, điểm, chứng nhận, thống kê, tài khoản
    dashboard/    Tổng quan theo từng vai trò
  layout/         Khung công khai và khung ứng dụng (điều hướng theo vai trò)
  components/     Thành phần dùng chung + bộ UI kit
```

## Dữ liệu demo

Chưa có backend cho nghiệp vụ thực tập nên dữ liệu mẫu được nạp từ `src/data/seed.ts` và lưu vào `localStorage` (`tttn.demo.state.v2`). Mọi thao tác (ứng tuyển, duyệt hồ sơ, nộp nhật ký, chấm điểm, công bố điểm, cấp/thu hồi chứng nhận…) đều chạy thật trên dữ liệu đó, kèm thông báo và phân quyền theo vai trò.

Giáo vụ có thể đặt lại toàn bộ dữ liệu demo tại **Tài khoản & vai trò → Công cụ demo**.

## Nghiệp vụ đã mô phỏng

- **Công khai**: trang chủ, tin thực tập (lọc theo loại/doanh nghiệp), chi tiết tin, đăng ký doanh nghiệp, xác minh chứng nhận (hợp lệ / thu hồi / sai mã băm / không tìm thấy).
- **Sinh viên**: ứng tuyển kèm CV + thư giới thiệu, phản hồi đề nghị thực tập, đăng ký thực tập (doanh nghiệp có sẵn hoặc tự liên hệ), nhật ký tuần, đề cương & báo cáo cuối kỳ (nhiều phiên bản), kết quả, chứng nhận số + QR.
- **Giảng viên**: danh sách sinh viên phụ trách, duyệt đề cương, nhận xét nhật ký, chấm điểm theo rubric có trọng số.
- **Doanh nghiệp**: đăng/sửa tin và gửi duyệt, xử lý ứng viên, xác nhận nhật ký, đánh giá thực tập sinh, hồ sơ doanh nghiệp.
- **Giáo vụ**: mở/đóng đợt thực tập, duyệt đăng ký và phân công GVHD, xác thực doanh nghiệp, duyệt tin, công bố điểm, mở khóa điểm, cấp/thu hồi/gửi lại chứng nhận blockchain, thống kê & xuất CSV, quản lý tài khoản.

## Ghi chú

- Điểm tổng kết tính theo trọng số: TTCS = 40% doanh nghiệp + 60% giảng viên; TTTN = 30% doanh nghiệp + 30% giảng viên + 40% phản biện (nếu có).
- Chứng nhận dùng mã định danh dạng `TTCS-2025-SV001-7F3A`, mã băm SHA-256 và giao dịch blockchain được mô phỏng (Polygon Amoy testnet).
- Không hard-code màu: toàn bộ giao diện dùng token của theme (hỗ trợ sáng/tối).
