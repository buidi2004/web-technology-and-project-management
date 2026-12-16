---
title: Quy trình vận hành hệ thống, cấp thu hồi Blockchain và giám sát RAG Chatbot dành cho Giáo vụ
category: Quy chế
visibilityRoles: Admin
summary: Tài liệu nội bộ dành cho Giáo vụ Khoa và Quản trị viên: mở đợt thực tập, thẩm định MST, cấp/thu hồi chứng nhận Blockchain Polygon Amoy (BR-18/BR-19) và giám sát chất lượng RAG Chatbot.
updatedBy: Quản trị hệ thống & Giáo vụ Khoa
---
# 1. Mở đợt thực tập, cấu hình điều kiện và điều phối hồ sơ
- Giáo vụ tạo đợt mới (TTCS hoặc TTTN), thiết lập mốc thời gian: *Mở đăng ký*, *Hạn nộp ứng tuyển*, *Thời gian thực tập chính thức*, *Hạn khóa điểm* và cấu hình số tín chỉ tối thiểu (`>= 70` cho TTCS, `>= 110` và đạt TTCS cho TTTN).
- Theo dõi hàng chờ **Duyệt tài khoản Doanh nghiệp (MST)**, **Duyệt doanh nghiệp tự liên hệ** và **Phân công GVHD** cho các sinh viên đủ điều kiện chưa có nơi thực tập sau vòng ứng tuyển mở.

# 2. Cấp phát, thu hồi chứng nhận Blockchain (BR-18, BR-19) và quản lý ví ISSUER_ROLE
- Khi sinh viên có điểm tổng kết **Đạt** và trạng thái khóa điểm hoàn tất, Giáo vụ thực hiện cấp chứng nhận số: hệ thống tạo mã băm **SHA-256** của hồ sơ JSON chuẩn hóa và ghi giao dịch lên Smart Contract `InternshipRegistry` trên **Polygon Amoy (ChainId 80002)** bằng ví có quyền `ISSUER_ROLE`.
- **Nguyên tắc BR-18**: Không ghi bất kỳ thông tin cá nhân định danh (PII như họ tên, MSSV, CCCD) lên blockchain; chỉ ghi `recordIdHash`, `documentHash` và trạng thái hiệu lực.
- **Thu hồi & cấp lại (BR-19)**: Khi có quyết định phúc khảo làm thay đổi điểm hoặc phát hiện sai sót dữ liệu, Giáo vụ dùng tính năng **Thu hồi chứng nhận cũ (`Revoked`)** trên chuỗi và phát hành chứng nhận mới liên kết `supersedesRecordId`.

# 3. Quản trị kho tri thức RAG Chatbot và kiểm tra chất lượng (Benchmark)
- Kho tri thức sử dụng kiến trúc **Hybrid RAG** (Vector Search 768 chiều trên Qdrant + từ khóa Okapi BM25 + ngữ cảnh nghiệp vụ thời gian thực).
- Khi bổ sung hoặc cập nhật văn bản quy chế mới tại trang **Kho tri thức AI**, Giáo vụ bấm **Đồng bộ lại Qdrant** và chạy **Kiểm tra thông minh (Benchmark)** định kỳ để đảm bảo độ chính xác >= 95%, kiểm soát bộ lọc phân quyền theo vai trò (RBAC) và độ trễ phản hồi.
