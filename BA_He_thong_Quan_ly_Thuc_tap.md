# TÀI LIỆU PHÂN TÍCH NGHIỆP VỤ (BA)
## Hệ thống Web Quản lý & Đăng ký Thực tập Sinh viên

| Thuộc tính | Nội dung |
|---|---|
| Phiên bản | 1.1 (bổ sung Blockchain, chờ Khoa xác nhận) |
| Ngày lập | 10/12/2026 |
| Loại thực tập | Thực tập công sở (TTCS), Thực tập tốt nghiệp (TTTN) |
| 3 module chính | Sinh viên, Giảng viên, Nhà tuyển dụng |
| Công nghệ bổ sung | Blockchain để xác thực chứng nhận và hồ sơ thực tập |

> Các con số như tín chỉ, thời lượng, tỷ lệ điểm, giới hạn số lượng là **giả định**. Hệ thống phải cho phép cấu hình theo quy chế của từng trường.

## Mục lục
1. Tổng quan dự án
2. Tác nhân và phân quyền
3. Nghiệp vụ tổng thể
4. Module 1: Sinh viên
5. Module 2: Giảng viên
6. Module 3: Nhà tuyển dụng
7. Chức năng nền tảng và Giáo vụ
8. Quy tắc nghiệp vụ
9. Vòng đời trạng thái
10. Mô hình dữ liệu
11. Ma trận thông báo
12. Yêu cầu phi chức năng
13. Ngoại lệ và tình huống đặc biệt
14. Danh sách màn hình
15. Ứng dụng công nghệ Blockchain
16. Lộ trình triển khai
17. Rủi ro và câu hỏi cần xác nhận

---

## 1. Tổng quan dự án

### 1.1 Bối cảnh và vấn đề (As-Is)

| Vấn đề hiện tại | Ảnh hưởng | Giải pháp (To-Be) |
|---|---|---|
| Đăng ký qua giấy, Excel, Google Form | Trùng lặp, thất lạc, tổng hợp lâu | Đăng ký online, kiểm tra điều kiện tự động |
| Sinh viên khó tìm nơi thực tập uy tín | Chọn sai ngành, thực tập hình thức | Sàn tin tuyển dụng từ doanh nghiệp đã xác thực |
| Giảng viên theo dõi qua Zalo, email | Không có lịch sử, khó đánh giá quá trình | Nhật ký tuần và nhận xét tập trung |
| Doanh nghiệp gửi đánh giá bằng giấy | Chậm điểm, dễ giả mạo | Doanh nghiệp chấm trực tiếp trên hệ thống |
| Khoa không có số liệu tổng hợp | Khó báo cáo, kiểm định | Dashboard và xuất báo cáo |
| Giấy xác nhận, điểm có thể bị làm giả hoặc sửa lén | Mất uy tín, khó xác minh | Ghi mã băm lên blockchain, xác minh bằng QR |

### 1.2 Mục tiêu
- 100% sinh viên trong đợt đăng ký trên hệ thống.
- Giảm ít nhất 70% thời gian tổng hợp danh sách và điểm.
- Mỗi sinh viên có hồ sơ thực tập đầy đủ: đăng ký, nhật ký, báo cáo, đánh giá.
- Xây dựng mạng lưới doanh nghiệp đối tác dùng lại qua nhiều đợt.

### 1.3 Phạm vi

**Trong phạm vi:** quản lý đợt thực tập, đăng ký, đăng tin và ứng tuyển, phân công giảng viên, nhật ký, báo cáo, đánh giá, điểm, thông báo, thống kê, chứng nhận thực tập xác thực bằng blockchain.

**Ngoài phạm vi (giai đoạn 1):** trả lương thực tập, ký số hợp đồng, ứng dụng mobile native, tự động đồng bộ điểm sang phần mềm đào tạo, quản lý khóa luận đầy đủ, tiền mã hóa hoặc token giao dịch.

### 1.4 Thuật ngữ

| Viết tắt | Ý nghĩa |
|---|---|
| SV | Sinh viên |
| GVHD | Giảng viên hướng dẫn |
| GVPB | Giảng viên phản biện |
| NTD / DN | Nhà tuyển dụng / Doanh nghiệp, cơ quan tiếp nhận |
| Mentor | Người hướng dẫn tại doanh nghiệp |
| Đợt thực tập | Khoảng thời gian do Khoa mở, có hạn đăng ký và hạn nộp |

---

## 2. Tác nhân và phân quyền

| Tác nhân | Vai trò chính | Nhu cầu |
|---|---|---|
| Sinh viên | Đăng ký, ứng tuyển, ghi nhật ký, nộp báo cáo | Tìm được chỗ phù hợp, biết rõ hạn và trạng thái |
| Giảng viên | Hướng dẫn, theo dõi, chấm điểm, phản biện | Quản lý nhiều SV, phát hiện SV chậm tiến độ |
| Nhà tuyển dụng | Đăng tin, tuyển chọn, đánh giá | Tìm ứng viên nhanh, đánh giá gọn |
| Giáo vụ / Khoa (Admin) | Mở đợt, duyệt, phân công, công bố điểm | Kiểm soát quy trình, báo cáo |
| Bên xác minh (công khai) | Kiểm tra chứng nhận, không cần đăng nhập | Biết chứng nhận thật, giả hay đã thu hồi |

> Ba module nghiệp vụ chính phục vụ SV, GV, NTD. **Giáo vụ là tác nhân bắt buộc** để vận hành, được mô tả ở mục 7.

### Ma trận phân quyền

Ký hiệu: C = tạo, R = xem, U = sửa, A = duyệt, `-` = không có quyền.

| Đối tượng | SV | GV | NTD | Giáo vụ |
|---|---|---|---|---|
| Đợt thực tập | R | R | R | C R U |
| Hồ sơ SV / CV | C R U (của mình) | R (SV phụ trách) | R (SV đã ứng tuyển) | R U |
| Hồ sơ doanh nghiệp | R | R | R U (của mình) | R U A |
| Tin tuyển dụng | R | R | C R U | R A |
| Đơn ứng tuyển | C R (rút đơn) | - | R U | R |
| Đăng ký thực tập | C R U | R | R (SV của DN) | R U A |
| Nhật ký tuần | C R U | R, nhận xét | R, xác nhận | R |
| Báo cáo cuối | C R U | R, chấm | R | R |
| Phiếu đánh giá DN | R (sau công bố) | R | C R U | R |
| Điểm tổng kết | R (sau công bố) | C R U (phần mình) | - | R A |
| Chứng nhận blockchain | R (của mình) | R | R (xác minh) | C R, thu hồi |

---

## 3. Nghiệp vụ tổng thể

### 3.1 So sánh hai loại thực tập

| Tiêu chí | Thực tập công sở | Thực tập tốt nghiệp |
|---|---|---|
| Mục đích | Làm quen môi trường, tác phong làm việc | Vận dụng chuyên môn, tạo sản phẩm tốt nghiệp |
| Đối tượng | SV năm 3 | SV năm cuối |
| Điều kiện | Tích lũy ≥ 70 tín chỉ | Tích lũy ≥ 110 tín chỉ, đã đạt TTCS |
| Thời lượng | 6 đến 8 tuần | 10 đến 15 tuần |
| Đề cương | Không bắt buộc | Bắt buộc, GVHD duyệt |
| Sản phẩm | Nhật ký, báo cáo thực tập | Nhật ký, đề cương, báo cáo tốt nghiệp, sản phẩm |
| Công thức điểm | DN 40% + quá trình 20% + báo cáo 40% | DN 30% + GVHD 30% + GVPB/Hội đồng 40% |

### 3.2 Ba cách có nơi thực tập
1. **Ứng tuyển qua hệ thống:** SV nộp đơn vào tin tuyển dụng, DN nhận, SV xác nhận.
2. **Tự liên hệ:** SV khai báo thông tin DN, tải giấy tiếp nhận, Giáo vụ duyệt.
3. **Khoa phân công:** dành cho SV chưa có chỗ khi hết hạn.

### 3.3 Các giai đoạn của một đợt

| GĐ | Tên | Người thực hiện | Đầu ra |
|---|---|---|---|
| 1 | Mở đợt, import SV đủ điều kiện | Giáo vụ | Đợt ở trạng thái mở |
| 2 | Đăng tin | NTD, Giáo vụ duyệt | Danh sách tin |
| 3 | Ứng tuyển / tự khai báo | SV, NTD | Nơi thực tập |
| 4 | Duyệt đăng ký, phân công GVHD | Giáo vụ | Danh sách chính thức |
| 5 | Thực tập và theo dõi | SV, GV, Mentor | Nhật ký, nhận xét |
| 6 | Nộp báo cáo, đánh giá | SV, NTD, GV | Điểm thành phần |
| 7 | Công bố điểm, đóng đợt | Giáo vụ | Bảng điểm, báo cáo thống kê |

### 3.4 Sơ đồ tuần tự toàn quy trình

```mermaid
sequenceDiagram
    actor KH as Giáo vụ
    actor SV as Sinh viên
    actor DN as Nhà tuyển dụng
    actor GV as Giảng viên
    participant HT as Hệ thống

    KH->>HT: Tạo và mở đợt thực tập
    DN->>HT: Đăng tin tuyển thực tập
    KH->>HT: Duyệt tin
    SV->>HT: Nộp đơn ứng tuyển kèm CV
    HT-->>DN: Thông báo ứng viên mới
    DN->>HT: Mời phỏng vấn và gửi đề nghị nhận
    SV->>HT: Xác nhận đề nghị
    HT->>HT: Tạo đăng ký thực tập
    KH->>HT: Duyệt đăng ký và phân công GVHD
    loop Mỗi tuần
        SV->>HT: Nộp nhật ký
        DN->>HT: Mentor xác nhận
        GV->>HT: Nhận xét
    end
    SV->>HT: Nộp báo cáo cuối
    DN->>HT: Gửi phiếu đánh giá
    GV->>HT: Chấm điểm
    KH->>HT: Chốt và công bố điểm
    HT-->>SV: Thông báo kết quả
```

---

## 4. MODULE 1: SINH VIÊN

### 4.1 Danh sách chức năng

Ưu tiên theo MoSCoW: M = bắt buộc, S = nên có, C = có thể có.

| Mã | Chức năng | Mô tả | Ưu tiên |
|---|---|---|---|
| SV-01 | Đăng nhập | Bằng MSSV hoặc email trường | M |
| SV-02 | Hồ sơ và CV | Thông tin cá nhân, kỹ năng, tải CV | M |
| SV-03 | Xem đợt thực tập | Điều kiện, mốc thời gian | M |
| SV-04 | Tìm tin thực tập | Lọc theo ngành, địa điểm, hình thức | M |
| SV-05 | Ứng tuyển | Nộp, theo dõi, rút đơn | M |
| SV-06 | Xác nhận đề nghị | Đồng ý hoặc từ chối nhận việc | M |
| SV-07 | Khai báo nơi tự liên hệ | Thông tin DN và giấy tiếp nhận | M |
| SV-08 | Theo dõi đăng ký | Trạng thái, lý do từ chối, GVHD | M |
| SV-09 | Đề cương (TTTN) | Nộp và chỉnh sửa theo góp ý | M |
| SV-10 | Nhật ký tuần | Công việc, kết quả, khó khăn, minh chứng | M |
| SV-11 | Nộp báo cáo | Tải file, quản lý phiên bản | M |
| SV-12 | Xem điểm và nhận xét | Sau khi công bố | M |
| SV-13 | Xin đổi hoặc hủy nơi thực tập | Kèm lý do | S |
| SV-14 | Đánh giá doanh nghiệp | Phản hồi sau thực tập | C |
| SV-15 | Chứng nhận số | Tải PDF có QR, chia sẻ link xác minh | M |

### 4.2 Use case chi tiết

#### UC-SV-01: Đăng ký thực tập
- **Tác nhân:** Sinh viên
- **Tiền điều kiện:** đã đăng nhập, đợt đang mở đăng ký.
- **Hậu điều kiện:** đăng ký ở trạng thái "Chờ duyệt".

**Luồng chính**
1. SV chọn đợt và loại thực tập.
2. Hệ thống kiểm tra điều kiện (tín chỉ, môn tiên quyết).
3. SV chọn nguồn nơi thực tập: đề nghị đã xác nhận hoặc tự liên hệ.
4. SV điền vị trí, mentor, thời gian, đính kèm giấy tiếp nhận.
5. SV gửi đăng ký.
6. Hệ thống lưu và thông báo cho Giáo vụ.

**Luồng thay thế**
- 3a. SV chưa có nơi thực tập: chọn "Đề nghị Khoa phân công".
- 5a. SV chọn "Lưu nháp" để hoàn thiện sau.

**Ngoại lệ**
- 2a. Không đủ điều kiện: hiển thị lý do cụ thể và chặn gửi.
- 5b. Hết hạn hoặc đã có đăng ký hiệu lực: từ chối.

```mermaid
flowchart TD
    A["Chọn đợt và loại thực tập"] --> B{"Đủ điều kiện?"}
    B -- Không --> C["Hiển thị lý do"]
    B -- Có --> D{"Đã có nơi thực tập?"}
    D -- "Đề nghị trên hệ thống" --> E["Tự điền thông tin DN"]
    D -- "Tự liên hệ" --> F["Nhập DN và tải giấy tiếp nhận"]
    D -- Chưa --> G["Đề nghị Khoa phân công"]
    E --> H["Gửi đăng ký"]
    F --> H
    G --> H
    H --> I{"Giáo vụ duyệt?"}
    I -- "Bổ sung" --> F
    I -- "Từ chối" --> J["Đăng ký lại nếu còn hạn"]
    I -- "Đồng ý" --> K["Phân công GVHD"]
```

#### UC-SV-02: Ứng tuyển tin thực tập
- **Tiền điều kiện:** hồ sơ có CV, tin còn hạn và còn chỉ tiêu.
- **Luồng chính:** xem tin → bấm "Ứng tuyển" → chọn CV, viết thư giới thiệu → xác nhận → NTD nhận thông báo.
- **Ngoại lệ:** đã ứng tuyển tin này; vượt giới hạn 5 đơn đang xử lý; tin vừa đóng.

#### UC-SV-03: Nộp nhật ký tuần
- **Tiền điều kiện:** đăng ký ở trạng thái "Đang thực tập".
- **Luồng chính:** chọn tuần → nhập công việc, kết quả, khó khăn, kế hoạch → đính kèm minh chứng → nộp.
- **Luồng thay thế:** GV yêu cầu bổ sung thì SV sửa và nộp lại.
- **Ngoại lệ:** nộp sau hạn vẫn nhận nhưng gắn nhãn "Trễ".

#### UC-SV-04: Nộp báo cáo cuối
- **Tiền điều kiện:** đã nộp ≥ 80% nhật ký, đang trong hạn nộp. Với TTTN, đề cương đã được duyệt.
- **Luồng chính:** tải file PDF → hệ thống kiểm tra định dạng, dung lượng → lưu phiên bản → thông báo GVHD.
- **Hậu điều kiện:** khi hết hạn, phiên bản cuối cùng bị khóa để chấm.

### 4.3 User story và tiêu chí chấp nhận

| Mã | User story | Tiêu chí chấp nhận (Given / When / Then) |
|---|---|---|
| US-SV-01 | Là SV, tôi muốn biết mình có đủ điều kiện không | Cho SV thiếu tín chỉ, khi chọn đợt, thì thấy số tín chỉ còn thiếu và không gửi được |
| US-SV-02 | Là SV, tôi muốn theo dõi đơn ứng tuyển | Cho đơn đã nộp, khi NTD đổi trạng thái, thì SV nhận thông báo và thấy trạng thái mới |
| US-SV-03 | Là SV, tôi muốn xác nhận một đề nghị | Cho SV có nhiều đề nghị, khi xác nhận một, thì các đơn khác tự động rút |
| US-SV-04 | Là SV, tôi muốn được nhắc hạn | Cho còn 24 giờ đến hạn nhật ký, khi chưa nộp, thì nhận email và thông báo |

### 4.4 Ràng buộc dữ liệu form đăng ký

| Trường | Bắt buộc | Quy tắc |
|---|---|---|
| Loại thực tập | Có | TTCS hoặc TTTN |
| Tên doanh nghiệp, mã số thuế | Có (tự liên hệ) | MST 10 hoặc 13 chữ số, cho phép mã đơn vị khác với cơ quan nhà nước |
| Địa chỉ thực tập | Có | Tối đa 255 ký tự |
| Mentor: họ tên, email, SĐT | Có | Email đúng định dạng, khác email SV |
| Ngày bắt đầu, kết thúc | Có | Nằm trong khung đợt, đủ thời lượng tối thiểu |
| Giấy tiếp nhận | Có (tự liên hệ) | PDF/JPG/PNG, ≤ 5 MB |

---

## 5. MODULE 2: GIẢNG VIÊN

### 5.1 Danh sách chức năng

| Mã | Chức năng | Mô tả | Ưu tiên |
|---|---|---|---|
| GV-01 | Dashboard | Số SV, nhật ký chờ xem, hạn chấm | M |
| GV-02 | Danh sách SV hướng dẫn | Lọc theo đợt, loại, tiến độ | M |
| GV-03 | Hồ sơ thực tập của SV | Nơi thực tập, mentor, lịch sử | M |
| GV-04 | Duyệt đề cương | Duyệt hoặc yêu cầu sửa | M |
| GV-05 | Nhận xét nhật ký | Đánh dấu đã xem, góp ý | M |
| GV-06 | Cảnh báo chậm tiến độ | SV thiếu từ 2 nhật ký | S |
| GV-07 | Lịch hẹn, biên bản gặp | Tạo lịch, ghi nội dung | C |
| GV-08 | Chấm quá trình và báo cáo | Theo rubric | M |
| GV-09 | Phản biện (TTTN) | Chấm báo cáo được phân công | S |
| GV-10 | Gửi thông báo nhóm | Gửi đến SV mình hướng dẫn | S |
| GV-11 | Xuất bảng điểm | Excel, PDF | M |
| GV-12 | Xác thực phiếu chấm | Xem mã giao dịch của phiếu đã nộp | S |

### 5.2 Use case chi tiết

#### UC-GV-01: Duyệt đề cương
- **Tiền điều kiện:** GV được phân công hướng dẫn, SV đã nộp đề cương.
- **Luồng chính:** mở đề cương → xem nội dung → chọn "Duyệt" → SV nhận thông báo.
- **Luồng thay thế:** chọn "Yêu cầu sửa", bắt buộc nhập góp ý, SV nộp phiên bản mới.

#### UC-GV-02: Theo dõi và nhận xét nhật ký
- **Luồng chính:** mở danh sách nhật ký chờ xem → đọc, xem minh chứng và xác nhận của mentor → nhập nhận xét → đánh dấu "Đạt".
- **Luồng thay thế:** đánh dấu "Cần bổ sung".
- **Ngoại lệ:** SV không nộp liên tiếp 2 tuần thì hệ thống cảnh báo GV và Giáo vụ.

#### UC-GV-03: Chấm điểm
- **Tiền điều kiện:** hết hạn nộp báo cáo, đang trong thời gian chấm.
- **Luồng chính:** mở báo cáo → chấm từng tiêu chí → hệ thống tính điểm → lưu nháp → bấm "Nộp điểm".
- **Hậu điều kiện:** điểm bị khóa, muốn sửa phải được Giáo vụ mở khóa và ghi lý do.
- **Ngoại lệ:** SV không nộp báo cáo thì điểm báo cáo bằng 0, kèm ghi chú.

### 5.3 Rubric gợi ý (thang 10)

| Tiêu chí báo cáo | Trọng số |
|---|---|
| Hiểu biết về đơn vị và công việc | 20% |
| Nội dung chuyên môn, giải quyết vấn đề | 40% |
| Hình thức trình bày, đúng mẫu | 20% |
| Bài học rút ra, đề xuất | 20% |

### 5.4 User story

| Mã | User story | Tiêu chí chấp nhận |
|---|---|---|
| US-GV-01 | Là GV, tôi muốn thấy ngay SV chậm tiến độ | Khi SV thiếu ≥ 2 nhật ký, dashboard hiện cảnh báo |
| US-GV-02 | Là GV, tôi muốn chấm theo rubric | Khi nhập đủ tiêu chí, tổng điểm tự tính, làm tròn 1 chữ số |
| US-GV-03 | Là GV, tôi chỉ muốn thấy SV của mình | Khi truy cập hồ sơ SV khác, hệ thống trả lỗi không có quyền |

---

## 6. MODULE 3: NHÀ TUYỂN DỤNG

### 6.1 Danh sách chức năng

| Mã | Chức năng | Mô tả | Ưu tiên |
|---|---|---|---|
| NTD-01 | Đăng ký tài khoản DN | Thông tin pháp lý, người đại diện | M |
| NTD-02 | Hồ sơ doanh nghiệp | Logo, lĩnh vực, địa chỉ, giới thiệu | M |
| NTD-03 | Quản lý người dùng DN | HR và Mentor | S |
| NTD-04 | Đăng và quản lý tin | Vị trí, yêu cầu, chỉ tiêu, hạn | M |
| NTD-05 | Quản lý ứng viên | Xem CV, lọc, đổi trạng thái | M |
| NTD-06 | Hẹn phỏng vấn | Thời gian, địa điểm hoặc link | S |
| NTD-07 | Gửi đề nghị nhận | Có hạn phản hồi | M |
| NTD-08 | Quản lý thực tập sinh | Danh sách đang thực tập | M |
| NTD-09 | Xác nhận nhật ký | Mentor xác nhận chuyên cần, công việc | S |
| NTD-10 | Phiếu đánh giá cuối kỳ | Chấm điểm và nhận xét | M |
| NTD-11 | Thống kê | Số tin, số đơn, tỷ lệ nhận | C |
| NTD-12 | Xác minh chứng nhận | Kiểm tra chứng nhận của ứng viên | M |

### 6.2 Use case chi tiết

#### UC-NTD-01: Đăng ký và xác thực doanh nghiệp
1. NTD nhập mã số thuế, tên, địa chỉ, người liên hệ, email, giấy tờ chứng minh.
2. Hệ thống gửi email xác minh.
3. Giáo vụ kiểm tra và duyệt.
4. Tài khoản được kích hoạt.

**Ngoại lệ:** mã số thuế đã tồn tại thì đề nghị liên hệ quản trị doanh nghiệp đó. Bị từ chối thì gửi lý do.

#### UC-NTD-02: Đăng tin tuyển thực tập
- **Tiền điều kiện:** doanh nghiệp đã xác thực.
- **Trường tin:** tiêu đề, loại thực tập phù hợp, ngành, mô tả, yêu cầu, chỉ tiêu, địa điểm, hình thức (tại chỗ/hybrid/online), phụ cấp, hạn nộp.
- **Luồng chính:** tạo tin → gửi duyệt → Giáo vụ duyệt → tin hiển thị.
- **Luồng thay thế:** lưu nháp, nhân bản tin cũ. Sửa nội dung chính của tin đang hiển thị thì phải duyệt lại.

#### UC-NTD-03: Xử lý ứng viên
- **Luồng chính:** xem đơn → "Đang xem xét" → mời phỏng vấn → gửi đề nghị → SV xác nhận → hệ thống trừ chỉ tiêu.
- **Ngoại lệ:** số SV đã xác nhận bằng chỉ tiêu thì tin tự đóng. SV không phản hồi sau 3 ngày thì đề nghị hết hạn.

#### UC-NTD-04: Đánh giá thực tập sinh
- **Tiền điều kiện:** thực tập sắp hoặc đã kết thúc (mở trước ngày kết thúc 7 ngày).
- **Luồng chính:** chọn SV → chấm theo phiếu → nhận xét → xác nhận gửi.
- **Ngoại lệ:** quá hạn thì Giáo vụ nhắc, hoặc cho phép tải phiếu có chữ ký và đóng dấu.

### 6.3 Phiếu đánh giá gợi ý (thang 10)

| Tiêu chí | Trọng số |
|---|---|
| Chuyên cần, kỷ luật | 20% |
| Thái độ, tinh thần học hỏi | 20% |
| Kiến thức, kỹ năng chuyên môn | 30% |
| Kết quả công việc | 20% |
| Giao tiếp, làm việc nhóm | 10% |

### 6.4 User story

| Mã | User story | Tiêu chí chấp nhận |
|---|---|---|
| US-NTD-01 | Là HR, tôi muốn lọc ứng viên theo ngành, kỹ năng | Kết quả chỉ gồm ứng viên của tin thuộc DN mình |
| US-NTD-02 | Là HR, tôi muốn tin tự đóng khi đủ người | Khi số xác nhận bằng chỉ tiêu, tin chuyển "Đủ chỉ tiêu" |
| US-NTD-03 | Là mentor, tôi muốn đánh giá nhanh | Phiếu hoàn thành trên một trang, lưu nháp được |

---

## 7. Chức năng nền tảng và Giáo vụ

| Mã | Chức năng | Mô tả |
|---|---|---|
| AD-01 | Quản lý tài khoản, vai trò | Import SV, GV từ Excel |
| AD-02 | Quản lý đợt thực tập | Mốc thời gian, điều kiện, công thức điểm |
| AD-03 | Xác thực doanh nghiệp, duyệt tin | Duyệt, từ chối, khóa |
| AD-04 | Duyệt đăng ký | Đơn lẻ hoặc hàng loạt |
| AD-05 | Phân công GVHD, GVPB | Thủ công hoặc tự chia đều theo chuyên ngành |
| AD-06 | Xử lý yêu cầu đổi, hủy | Lưu lịch sử |
| AD-07 | Chốt và công bố điểm | Khóa, mở khóa có lý do |
| AD-08 | Báo cáo thống kê | Tỷ lệ có chỗ, phân bố DN, phổ điểm |
| AD-09 | Biểu mẫu | Giấy giới thiệu, mẫu báo cáo, phiếu đánh giá |
| AD-10 | Nhật ký hệ thống | Ai làm gì, lúc nào |
| AD-11 | Chứng nhận blockchain | Cấp, thu hồi, cấp lại, gửi lại giao dịch lỗi |
| AD-12 | Quản lý quyền phát hành | Cấp, thu hồi quyền của ví đơn vị |

---

## 8. Quy tắc nghiệp vụ

| Mã | Quy tắc |
|---|---|
| BR-01 | Mỗi SV chỉ có 1 đăng ký hiệu lực cho mỗi loại thực tập trong 1 đợt |
| BR-02 | Phải đạt điều kiện của đợt mới được đăng ký, ngoại lệ do Giáo vụ cấp và ghi lý do |
| BR-03 | TTTN yêu cầu đã đạt TTCS (có thể tắt theo chương trình đào tạo) |
| BR-04 | Chỉ DN đã xác thực được đăng tin, tin phải được duyệt |
| BR-05 | SV có tối đa 5 đơn ứng tuyển đang xử lý |
| BR-06 | SV chỉ xác nhận 1 đề nghị, các đơn còn lại tự rút |
| BR-07 | Đề nghị nhận hết hạn sau 3 ngày nếu không phản hồi |
| BR-08 | Số SV xác nhận không vượt chỉ tiêu tin |
| BR-09 | Mỗi GVHD tối đa 15 SV mỗi đợt |
| BR-10 | GVPB phải khác GVHD |
| BR-11 | Hạn nhật ký là 23:59 Chủ nhật hằng tuần |
| BR-12 | Phải nộp ≥ 80% nhật ký mới được nộp báo cáo cuối |
| BR-13 | Chỉ được đổi nơi thực tập trong 2 tuần đầu, cần GVHD và Giáo vụ duyệt |
| BR-14 | Điểm đạt khi tổng ≥ 5.0 và không thành phần bắt buộc nào bằng 0 |
| BR-15 | Điểm đã công bố chỉ sửa khi mở khóa, lưu giá trị cũ và mới |
| BR-16 | Không xóa cứng dữ liệu đăng ký, điểm. Chỉ chuyển trạng thái |
| BR-17 | Chỉ cấp chứng nhận khi SV đạt và điểm đã công bố, khóa |
| BR-18 | Không đưa dữ liệu cá nhân hoặc file lên chuỗi, chỉ ghi mã định danh ngẫu nhiên và mã băm |
| BR-19 | Sửa dữ liệu đã ghi chuỗi phải thu hồi bản cũ, cấp bản mới và liên kết hai bản |
| BR-20 | Lỗi blockchain không chặn công bố điểm, giao dịch được xếp hàng và gửi lại |
| BR-21 | Khóa riêng lưu trong KMS/HSM, không lưu trong mã nguồn hay CSDL |

---

## 9. Vòng đời trạng thái

### 9.1 Đăng ký thực tập

```mermaid
stateDiagram-v2
    state "Nháp" as Draft
    state "Chờ duyệt" as Pending
    state "Cần bổ sung" as Revise
    state "Đã duyệt" as Approved
    state "Đang thực tập" as Active
    state "Chờ đánh giá" as Grading
    state "Hoàn thành" as Passed
    state "Không đạt" as Failed
    state "Từ chối" as Rejected
    state "Đã hủy" as Cancelled

    [*] --> Draft
    Draft --> Pending: SV gửi
    Pending --> Revise: Yêu cầu bổ sung
    Revise --> Pending: SV gửi lại
    Pending --> Approved: Giáo vụ duyệt
    Pending --> Rejected: Giáo vụ từ chối
    Approved --> Active: Đến ngày bắt đầu và đã có GVHD
    Approved --> Cancelled: Hủy hợp lệ
    Active --> Cancelled: Dừng thực tập
    Active --> Grading: Hết hạn nộp báo cáo
    Grading --> Passed: Đạt
    Grading --> Failed: Không đạt
    Passed --> [*]
    Failed --> [*]
```

### 9.2 Đơn ứng tuyển

```mermaid
stateDiagram-v2
    state "Đã nộp" as Sent
    state "Đang xem xét" as Review
    state "Phỏng vấn" as Interview
    state "Đề nghị nhận" as Offer
    state "SV xác nhận" as Accepted
    state "Bị từ chối" as Rejected
    state "Đã rút" as Withdrawn
    state "Hết hạn" as Expired

    [*] --> Sent
    Sent --> Review
    Review --> Interview
    Review --> Offer
    Interview --> Offer
    Review --> Rejected
    Interview --> Rejected
    Offer --> Accepted
    Offer --> Withdrawn: SV từ chối
    Offer --> Expired: Quá 3 ngày
    Sent --> Withdrawn
    Review --> Withdrawn
    Interview --> Withdrawn
    Accepted --> [*]
```

### 9.3 Tin tuyển dụng
`Nháp → Chờ duyệt → Đang tuyển → Đủ chỉ tiêu / Hết hạn → Đã đóng` (nhánh phụ: `Chờ duyệt → Bị từ chối → Nháp`).

---

## 10. Mô hình dữ liệu

```mermaid
erDiagram
    USERS ||--o| STUDENTS : "là"
    USERS ||--o| LECTURERS : "là"
    USERS ||--o| COMPANY_MEMBERS : "là"
    COMPANIES ||--|{ COMPANY_MEMBERS : "có"
    COMPANIES ||--o{ JOB_POSTS : "đăng"
    PERIODS ||--o{ JOB_POSTS : "thuộc"
    PERIODS ||--o{ INTERNSHIPS : "gồm"
    STUDENTS ||--o{ APPLICATIONS : "nộp"
    JOB_POSTS ||--o{ APPLICATIONS : "nhận"
    STUDENTS ||--o{ INTERNSHIPS : "đăng ký"
    COMPANIES |o--o{ INTERNSHIPS : "tiếp nhận"
    LECTURERS |o--o{ INTERNSHIPS : "hướng dẫn"
    INTERNSHIPS ||--o{ WEEKLY_LOGS : "có"
    INTERNSHIPS ||--o{ REPORTS : "nộp"
    INTERNSHIPS ||--o{ EVALUATIONS : "được chấm"
    INTERNSHIPS ||--o{ BLOCKCHAIN_RECORDS : "xác thực"

    USERS {
        uuid id PK
        string email UK
        string password_hash
        string role
        string status
    }
    STUDENTS {
        uuid user_id PK
        string student_code UK
        string class_name
        string major
        int credits
    }
    LECTURERS {
        uuid user_id PK
        string lecturer_code UK
        string department
        int max_students
    }
    COMPANIES {
        uuid id PK
        string tax_code UK
        string name
        string address
        string verify_status
    }
    COMPANY_MEMBERS {
        uuid user_id PK
        uuid company_id FK
        string position
    }
    PERIODS {
        uuid id PK
        string name
        string type
        date register_start
        date register_end
        date start_date
        date end_date
        string config_json
    }
    JOB_POSTS {
        uuid id PK
        uuid company_id FK
        uuid period_id FK
        string title
        int quota
        date deadline
        string status
    }
    APPLICATIONS {
        uuid id PK
        uuid job_post_id FK
        uuid student_id FK
        string cv_url
        string status
    }
    INTERNSHIPS {
        uuid id PK
        uuid period_id FK
        uuid student_id FK
        uuid company_id FK
        uuid lecturer_id FK
        uuid reviewer_id FK
        uuid mentor_id FK
        string source
        string status
        decimal final_score
    }
    WEEKLY_LOGS {
        uuid id PK
        uuid internship_id FK
        int week_no
        string content
        datetime submitted_at
        boolean mentor_confirmed
        string lecturer_comment
    }
    REPORTS {
        uuid id PK
        uuid internship_id FK
        string type
        string file_url
        int version
        string status
    }
    EVALUATIONS {
        uuid id PK
        uuid internship_id FK
        uuid evaluator_id FK
        string evaluator_role
        string criteria_json
        decimal score
        boolean locked
    }
    BLOCKCHAIN_RECORDS {
        uuid id PK
        uuid internship_id FK
        string record_type
        string record_id UK
        string file_url
        string data_hash
        string tx_hash
        int chain_id
        string status
        uuid replaced_by FK
        datetime confirmed_at
    }
```

Bảng hỗ trợ: `notifications`, `attachments`, `change_requests`, `audit_logs`.

---

## 11. Ma trận thông báo

| Sự kiện | Người nhận | Kênh |
|---|---|---|
| Mở đợt thực tập | SV, GV, DN | Web, email |
| Có đơn ứng tuyển mới | NTD | Web, email |
| Đổi trạng thái đơn, có đề nghị | SV | Web, email |
| Đăng ký được duyệt / từ chối | SV | Web, email |
| Phân công hướng dẫn | SV, GV | Web, email |
| Sắp đến hạn nhật ký, báo cáo | SV | Web, email |
| SV chậm tiến độ | GV, Giáo vụ | Web |
| Đến hạn đánh giá | Mentor, GV | Email |
| Công bố điểm | SV | Web, email |
| Cấp hoặc thu hồi chứng nhận | SV | Web, email |
| Ghi blockchain thất bại | Giáo vụ | Web |

---

## 12. Yêu cầu phi chức năng

| Nhóm | Yêu cầu |
|---|---|
| Hiệu năng | Trang phản hồi < 3 giây, chịu được 500 người dùng đồng thời trong ngày mở đăng ký |
| Bảo mật | HTTPS, băm mật khẩu (bcrypt/argon2), phân quyền theo vai trò và theo bản ghi, khóa khi đăng nhập sai nhiều lần |
| Dữ liệu cá nhân | Tuân thủ Luật Bảo vệ dữ liệu cá nhân (hiệu lực 01/01/2026), SV đồng ý trước khi chia sẻ CV cho DN |
| File | Chỉ nhận PDF/DOCX/JPG/PNG, quét mã độc, giới hạn CV 5 MB, báo cáo 20 MB |
| Khả dụng | Uptime ≥ 99%, sao lưu hằng ngày |
| Giao diện | Responsive trên điện thoại, tiếng Việt |
| Kiểm toán | Lưu lịch sử duyệt và sửa điểm |
| Blockchain | Ghi bất đồng bộ, không làm chậm giao diện, theo dõi số dư phí gas |

---

## 13. Ngoại lệ và tình huống đặc biệt

| Tình huống | Cách xử lý |
|---|---|
| DN ngừng tiếp nhận giữa chừng | DN hoặc SV báo, Giáo vụ chuyển nơi thực tập, giữ nhật ký cũ |
| GVHD nghỉ hoặc đổi | Phân công lại, lịch sử nhận xét được giữ |
| SV bảo lưu, dừng thực tập | Chuyển "Đã hủy" kèm lý do |
| Mentor không có tài khoản | Gửi link mời, hoặc cho tải phiếu đóng dấu |
| Hết hạn mà SV chưa đăng ký | Đưa vào danh sách cần Khoa xử lý |
| Hai người cùng xác nhận suất cuối | Kiểm tra chỉ tiêu trong transaction, người sau nhận thông báo hết chỗ |

---

## 14. Danh sách màn hình

| Khu vực | Màn hình |
|---|---|
| Công khai | Trang chủ, danh sách tin, chi tiết tin, đăng nhập, đăng ký DN, quên mật khẩu, xác minh chứng nhận |
| Sinh viên | Dashboard, hồ sơ/CV, đơn ứng tuyển, đăng ký thực tập, nhật ký, báo cáo, kết quả |
| Giảng viên | Dashboard, SV hướng dẫn, chi tiết SV, đề cương, nhật ký chờ xem, chấm điểm |
| Nhà tuyển dụng | Dashboard, hồ sơ DN, quản lý tin, ứng viên, thực tập sinh, đánh giá |
| Giáo vụ | Đợt thực tập, tài khoản, duyệt DN/tin/đăng ký, phân công, điểm, thống kê |

---

## 15. Ứng dụng công nghệ Blockchain

### 15.1 Mục đích và nguyên tắc
Blockchain được dùng để **chứng minh dữ liệu không bị sửa sau khi ghi** và cho bên thứ ba xác minh. Nó không thay thế cơ sở dữ liệu, và không tự chứng minh dữ liệu nhập vào là đúng. Quy trình duyệt của Khoa vẫn bắt buộc.

| Lưu ngoài chuỗi (CSDL, kho file) | Lưu trên chuỗi |
|---|---|
| Hồ sơ SV, CV, nhật ký, báo cáo | Mã định danh bản ghi (ngẫu nhiên) |
| Điểm, nhận xét, phiếu đánh giá | Mã băm SHA-256 của file |
| File PDF chứng nhận | Thời điểm cấp, thời điểm thu hồi |

Người dùng **không cần ví tiền mã hóa**. Hệ thống ký giao dịch bằng ví của đơn vị đào tạo.

### 15.2 Chọn nền tảng

| Phương án | Ưu điểm | Nhược điểm | Phù hợp |
|---|---|---|---|
| EVM công khai (Polygon PoS) | Ai cũng xác minh được, dễ làm | Tốn phí gas, dữ liệu công khai vĩnh viễn | **Đề xuất** cho một trường |
| Hyperledger Besu (liên minh) | Kiểm soát nút, vẫn dùng Solidity | Phải vận hành nhiều nút | Nhiều trường cùng tham gia |
| Hyperledger Fabric | Phân quyền chi tiết | Phức tạp, bên ngoài khó xác minh trực tiếp | Mạng nội bộ nhiều tổ chức |

Đồ án và demo nên dùng **testnet** (Polygon Amoy), không tốn tiền thật.

### 15.3 Chức năng

| Mã | Chức năng | Ưu tiên |
|---|---|---|
| BC-01 | Cấp chứng nhận thực tập (đơn lẻ, hàng loạt) | M |
| BC-02 | Trang xác minh công khai qua QR hoặc tải file | M |
| BC-03 | Thu hồi và cấp lại | M |
| BC-04 | Ghi mã băm báo cáo cuối và phiếu đánh giá của DN, GV | S |
| BC-05 | Gom nhiều mã băm bằng Merkle root để giảm phí | C |
| BC-06 | Chuẩn W3C Verifiable Credentials | C |

### 15.4 Kiến trúc

```mermaid
flowchart LR
    UI["Web: SV, GV, NTD, Giáo vụ"] --> API["Backend API"]
    API --> DB[("CSDL và kho file")]
    API --> Q["Hàng đợi giao dịch"]
    Q --> W["Blockchain Worker"]
    W --> KMS["KMS hoặc HSM giữ khóa"]
    W --> SC["Smart Contract InternshipRegistry"]
    V["Trang xác minh công khai"] --> SC
    V --> API
```

### 15.5 Use case

#### UC-BC-01: Cấp chứng nhận
- **Tác nhân:** Giáo vụ.
- **Tiền điều kiện:** thỏa BR-17.
- **Luồng chính:** chọn SV đạt → hệ thống sinh mã định danh và PDF có QR (kèm chuỗi ngẫu nhiên trong file) → băm file → gửi giao dịch `issue` → chờ xác nhận → thông báo SV.
- **Ngoại lệ:** giao dịch lỗi thì trạng thái "Lỗi", được gửi lại. Trước khi gửi lại phải kiểm tra bản ghi đã tồn tại trên chuỗi chưa.

#### UC-BC-02: Xác minh chứng nhận
- **Tác nhân:** Bên xác minh.
- **Luồng chính:** quét QR → tải lên file PDF → trình duyệt tự băm → gọi `verify` → hiển thị kết quả.

| Kết quả | Điều kiện |
|---|---|
| Hợp lệ | Có bản ghi, mã băm khớp, chưa thu hồi |
| Đã thu hồi | Mã băm khớp nhưng đã bị thu hồi |
| Không khớp | Có bản ghi nhưng file khác bản gốc |
| Không tìm thấy | Không có mã định danh trên chuỗi |

Trang xác minh phải dùng đúng địa chỉ contract chính thức do trường công bố.

#### UC-BC-03: Thu hồi và cấp lại
- **Tác nhân:** Giáo vụ.
- **Luồng chính:** chọn chứng nhận → nhập lý do (lưu ngoài chuỗi) → cấp bản mới nếu cần → gọi `revoke` bản cũ kèm mã bản thay thế.

### 15.6 Sơ đồ tuần tự cấp và xác minh

```mermaid
sequenceDiagram
    actor KH as Giáo vụ
    participant HT as Backend
    participant BC as Smart Contract
    actor SV as Sinh viên
    actor XM as Bên xác minh

    KH->>HT: Cấp chứng nhận
    HT->>HT: Tạo PDF có QR và băm SHA-256
    HT->>BC: issue(recordId, dataHash)
    BC-->>HT: Giao dịch được xác nhận
    HT-->>SV: Gửi chứng nhận
    SV->>XM: Chia sẻ file PDF
    XM->>XM: Quét QR và băm file trên trình duyệt
    XM->>BC: verify(recordId, dataHash)
    BC-->>XM: Trạng thái xác thực
```

### 15.7 Vòng đời bản ghi blockchain

```mermaid
stateDiagram-v2
    state "Chờ ghi" as Queued
    state "Đã gửi" as Sent
    state "Đã xác nhận" as Confirmed
    state "Lỗi" as Failed
    state "Đã thu hồi" as Revoked

    [*] --> Queued
    Queued --> Sent
    Sent --> Confirmed
    Sent --> Failed
    Failed --> Queued: Gửi lại
    Confirmed --> Revoked: Giáo vụ thu hồi
```

### 15.8 Smart contract mẫu (Solidity 0.8.x, OpenZeppelin 5.x)

```solidity
// SPDX-License-Identifier: MIT
pragma solidity ^0.8.24;

import "@openzeppelin/contracts/access/AccessControl.sol";

contract InternshipRegistry is AccessControl {
    bytes32 public constant ISSUER_ROLE = keccak256("ISSUER_ROLE");

    struct Record {
        bytes32 dataHash;   // SHA-256 của file gốc
        uint64 issuedAt;
        uint64 revokedAt;   // 0 = còn hiệu lực
    }

    mapping(bytes32 => Record) private records;

    event Issued(bytes32 indexed recordId, bytes32 dataHash);
    event Revoked(bytes32 indexed recordId, bytes32 replacedBy);

    constructor(address admin) {
        _grantRole(DEFAULT_ADMIN_ROLE, admin);
    }

    function issue(bytes32 recordId, bytes32 dataHash) external onlyRole(ISSUER_ROLE) {
        require(records[recordId].issuedAt == 0, "Record exists");
        require(dataHash != bytes32(0), "Empty hash");
        records[recordId] = Record(dataHash, uint64(block.timestamp), 0);
        emit Issued(recordId, dataHash);
    }

    function revoke(bytes32 recordId, bytes32 replacedBy) external onlyRole(ISSUER_ROLE) {
        Record storage r = records[recordId];
        require(r.issuedAt != 0 && r.revokedAt == 0, "Not active");
        r.revokedAt = uint64(block.timestamp);
        emit Revoked(recordId, replacedBy);
    }

    function verify(bytes32 recordId, bytes32 dataHash)
        external
        view
        returns (bool exists, bool matched, bool revoked, uint64 issuedAt)
    {
        Record memory r = records[recordId];
        exists = r.issuedAt != 0;
        matched = exists && r.dataHash == dataHash;
        revoked = r.revokedAt != 0;
        issuedAt = r.issuedAt;
    }
}
```

Sau khi triển khai, ví quản trị phải gọi `grantRole(ISSUER_ROLE, địa_chỉ_ví_phát_hành)`. Mã mẫu cần được kiểm thử và rà soát bảo mật trước khi dùng thật.

**Công cụ:** Hardhat hoặc Foundry (kiểm thử, triển khai), ethers.js (kết nối từ backend và trang xác minh).

### 15.9 Tiêu chí chấp nhận

| Cho | Khi | Thì |
|---|---|---|
| Chứng nhận đã xác nhận | Tải đúng file gốc | Hiển thị "Hợp lệ" |
| File bị sửa một ký tự | Xác minh | Hiển thị "Không khớp" |
| Ví không có quyền phát hành | Gọi `issue` | Giao dịch bị từ chối |
| Chứng nhận đã thu hồi | Xác minh | Hiển thị "Đã thu hồi" |

---

## 16. Lộ trình triển khai

| Giai đoạn | Nội dung | Thời gian ước tính |
|---|---|---|
| 0 | Chốt nghiệp vụ, wireframe, thiết kế CSDL | 2 tuần |
| 1 (MVP) | Tài khoản, đợt thực tập, đăng ký, duyệt, phân công | 4 tuần |
| 2 | Tin tuyển dụng, ứng tuyển, đề nghị | 3 tuần |
| 3 | Đề cương, nhật ký, báo cáo, đánh giá, điểm | 4 tuần |
| 4 | Thông báo, thống kê, kiểm thử, triển khai | 3 tuần |
| 5 | Blockchain: smart contract, cấp và xác minh chứng nhận | 3 tuần |

**Công nghệ đề xuất:** React hoặc Next.js (frontend), NestJS / Spring Boot / .NET (backend), PostgreSQL hoặc MySQL, lưu file kiểu S3, đăng nhập JWT hoặc SSO của trường, Solidity + Polygon cho blockchain.

---

## 17. Rủi ro và câu hỏi cần xác nhận

### 17.1 Rủi ro

| Rủi ro | Giảm thiểu |
|---|---|
| DN ngại tạo tài khoản | Đăng ký đơn giản, link đánh giá cho mentor |
| Quy chế thay đổi theo khóa | Cấu hình điều kiện và công thức điểm theo đợt |
| Tải cao ngày cuối đăng ký | Kiểm thử tải, nhắc hạn sớm |
| Giấy tiếp nhận giả | Gửi email xác minh cho mentor |
| Lộ khóa phát hành | Dùng KMS/HSM, thu hồi quyền ví, rà soát các bản ghi do ví đó cấp |
| Ghi sai dữ liệu lên chuỗi | Duyệt trước khi cấp, dùng thu hồi và cấp lại |
| Phí gas biến động, mạng gián đoạn | Hàng đợi gửi lại, ngân sách phí, gom Merkle |

### 17.2 Câu hỏi cần Khoa xác nhận
1. Điều kiện chính xác của TTCS và TTTN?
2. Công thức điểm và thang điểm đang áp dụng?
3. TTTN có phản biện hoặc hội đồng bảo vệ không?
4. SV tự liên hệ nơi thực tập có cần giấy giới thiệu của Khoa trước không?
5. Hệ thống dùng cho một khoa hay toàn trường?
6. Có cần đăng nhập bằng tài khoản trường (SSO) không?
7. Trường có công nhận chứng nhận xác thực bằng blockchain không, ai quản lý khóa phát hành?
8. Ngân sách cho phí giao dịch, và chỉ demo trên testnet hay triển khai thật?
