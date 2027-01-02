# TÀI LIỆU PHÂN TÍCH NGHIỆP VỤ (BA)
## Hệ thống Web Quản lý & Đăng ký Thực tập Sinh viên

| Thuộc tính | Nội dung |
|---|---|
| Phiên bản | 1.6 (Nhóm 5 thành viên: TV1 Nhóm trưởng Bùi Dĩ hoàn thành 100% và đã live VPS/Netlify; cập nhật OCR Modal GPU, RAG Chatbot Gemini + Qdrant, Blockchain Hardhat EVM `31337` ngày 02/01/2027) |
| Ngày lập | 10/12/2026 (cập nhật v1.5 ngày 16/12/2026) |
| Loại thực tập | Thực tập công sở (TTCS), Thực tập tốt nghiệp (TTTN) |
| 3 module chính | Sinh viên, Giảng viên, Nhà tuyển dụng |
| Công nghệ bổ sung | Blockchain (xác thực chứng nhận) và RAG Chatbot (hỏi đáp quy chế, hồ sơ) |

> Các thông số nghiệp vụ (tín chỉ, thời lượng, tỷ lệ điểm, giới hạn số lượng) đã được **chốt chuẩn theo cấu hình mặc định của hệ thống** và vẫn cho phép Giáo vụ cấu hình linh hoạt theo từng đợt thực tập.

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
16. Trợ lý ảo RAG Chatbot
17. Lộ trình triển khai (16 tuần song song)
18. Quy chuẩn nghiệp vụ và cấu hình chốt cho đồ án
19. Phân công nhóm 5 thành viên (TV1 Nhóm trưởng đã hoàn thành & chia đều cho 4 thành viên còn lại)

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

**Trong phạm vi:** quản lý đợt thực tập, đăng ký, đăng tin và ứng tuyển, phân công giảng viên, đề cương, nhật ký, báo cáo, đánh giá, điểm, thông báo, thống kê, chứng nhận thực tập xác thực bằng blockchain và trợ lý ảo RAG Chatbot hỗ trợ hỏi đáp theo phân quyền.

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
| Giáo vụ / Khoa (Admin) | Mở đợt, duyệt, phân công, công bố điểm, quản trị tri thức | Kiểm soát quy trình, báo cáo |
| Khách / Bên xác minh (công khai) | Xem tin tuyển dụng công khai, hỏi Chatbot công khai, xác minh chứng nhận | Tìm hiểu thông tin và kiểm tra chứng nhận thật/giả/đã thu hồi |

> Ba module nghiệp vụ chính phục vụ SV, GV, NTD. **Giáo vụ là tác nhân bắt buộc** để vận hành, được mô tả ở mục 7.

### Ma trận phân quyền

Ký hiệu: C = tạo, R = xem, U = sửa, A = duyệt, `-` = không có quyền.

| Đối tượng | Khách | SV | GV | NTD | Giáo vụ |
|---|---|---|---|---|---|
| Đợt thực tập | R (công khai) | R | R | R | C R U |
| Hồ sơ SV / CV | - | C R U (của mình, quản lý consent) | R (SV phụ trách) | R (SV đã ứng tuyển/đồng ý) | R U |
| Hồ sơ doanh nghiệp | R | R | R | R U (của mình) | R U A |
| Tin tuyển dụng công khai | R | R | R | C R U | R A |
| Đơn ứng tuyển | - | C R (rút đơn) | - | R U | R |
| Đề nghị nhận, phỏng vấn | - | R, xác nhận | - | C R U | R |
| Đăng ký thực tập | - | C R U | R | R (SV của DN) | R U A |
| Yêu cầu đổi / hủy nơi thực tập | - | C R | R, duyệt (GVHD) | R | R A |
| Đề cương (TTTN) | - | C R U (của mình) | R A (GVHD) | - | R |
| Nhật ký tuần | - | C R U | R, nhận xét | R, xác nhận (Mentor) | R |
| Báo cáo cuối (nộp) | - | C R U | R | R | R |
| Báo cáo cuối (chấm) | - | R (sau công bố) | GVHD chấm; GVPB chấm (TTTN) | - | R |
| Phiếu đánh giá DN | - | R (sau công bố) | R | C R U (Mentor) | R |
| Điểm tổng kết (xem / chấm) | - | R (sau công bố) | C R U (phần mình) | - | R A |
| Điểm tổng kết (mở khóa) | - | - | - | - | A, mở khóa kèm lý do |
| Chứng nhận blockchain & xác minh | R (xác minh) | R (của mình), xác minh | R, xác minh | R (xác minh) | C R, thu hồi, cấp lại |
| Tài khoản, vai trò | - | - | - | R U (thành viên DN mình) | C R U |
| Chatbot (phạm vi tri thức) | Công khai | SV và dữ liệu của mình | GV | NTD và dữ liệu DN mình | Toàn bộ và quản trị tri thức |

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
| Công thức điểm | DN 40% + quá trình GVHD 20% + báo cáo GVHD 40% | DN 30% + báo cáo GVHD 30% + GVPB 40% |

### 3.2 Ba cách có nơi thực tập
1. **Ứng tuyển qua hệ thống:** SV nộp đơn vào tin tuyển dụng, DN nhận, SV xác nhận.
2. **Tự liên hệ:** SV khai báo thông tin DN, tải giấy tiếp nhận, Giáo vụ duyệt.
3. **Khoa phân công:** dành cho SV chưa có chỗ khi hết hạn.

### 3.3 Các giai đoạn của một đợt

| GĐ | Tên | Người thực hiện | Đầu ra |
|---|---|---|---|
| 1 | Mở đợt, import toàn bộ SV của khóa kèm tín chỉ và cờ `ttcs_passed` | Giáo vụ | Đợt ở trạng thái mở |
| 2 | Đăng tin | NTD, Giáo vụ duyệt | Danh sách tin |
| 3 | Ứng tuyển / tự khai báo / đề nghị phân công | SV, NTD | Nơi thực tập |
| 4 | Duyệt đăng ký, phân công GVHD (và GVPB với TTTN) | Giáo vụ | Danh sách chính thức |
| 5 | Thực tập, duyệt đề cương (TTTN) và theo dõi | SV, GV, Mentor | Đề cương duyệt, nhật ký, nhận xét |
| 6 | Nộp báo cáo, đánh giá | SV, NTD, GV | Điểm thành phần |
| 7 | Công bố điểm, đóng đợt | Giáo vụ | Bảng điểm, báo cáo thống kê |
| 8 | Cấp chứng nhận số Blockchain | Giáo vụ, Worker | Chứng nhận có QR và mã giao dịch |

### 3.4 Sơ đồ tuần tự toàn quy trình

```mermaid
sequenceDiagram
    actor KH as Giáo vụ
    actor SV as Sinh viên
    actor DN as Nhà tuyển dụng
    actor GV as Giảng viên
    participant HT as Hệ thống
    participant BC as Hàng đợi / Blockchain

    KH->>HT: Tạo, mở đợt và import danh sách SV
    DN->>HT: Đăng tin tuyển thực tập
    KH->>HT: Duyệt tin
    SV->>HT: Nộp đơn ứng tuyển kèm CV
    HT-->>DN: Thông báo ứng viên mới
    DN->>HT: Mời phỏng vấn và gửi đề nghị nhận
    SV->>HT: Xác nhận đề nghị
    HT->>HT: Tạo thẳng đăng ký "Chờ duyệt" từ đề nghị
    KH->>HT: Duyệt đăng ký, phân công GVHD (và GVPB với TTTN)
    opt Thực tập tốt nghiệp (TTTN)
        SV->>HT: Nộp đề cương
        GV->>HT: Duyệt đề cương
    end
    loop Mỗi tuần
        SV->>HT: Nộp nhật ký
        DN->>HT: Mentor xác nhận
        GV->>HT: Nhận xét
    end
    SV->>HT: Nộp báo cáo cuối
    DN->>HT: Mentor gửi phiếu đánh giá
    GV->>HT: GVHD / GVPB chấm điểm
    KH->>HT: Chốt và công bố điểm
    HT-->>SV: Thông báo kết quả
    KH->>HT: Yêu cầu cấp chứng nhận (SV đạt)
    HT->>BC: Đưa giao dịch vào hàng đợi
    BC-->>HT: Xác nhận txHash
    HT-->>SV: Thông báo chứng nhận sẵn sàng
```

---

## 4. MODULE 1: SINH VIÊN

### 4.1 Danh sách chức năng

Ưu tiên theo MoSCoW: M = bắt buộc, S = nên có, C = có thể có.

| Mã | Chức năng | Mô tả | Ưu tiên |
|---|---|---|---|
| SV-01 | Đăng nhập | Bằng email (ô nhập chấp nhận cả MSSV rồi tra ra email) và mật khẩu | M |
| SV-02 | Hồ sơ, CV và đồng ý chia sẻ | Thông tin cá nhân, kỹ năng, tải CV, quản lý đồng ý chia sẻ CV (`consents`) | M |
| SV-03 | Xem đợt thực tập | Điều kiện, mốc thời gian | M |
| SV-04 | Tìm tin thực tập | Lọc theo ngành, địa điểm, hình thức | M |
| SV-05 | Ứng tuyển | Nộp, theo dõi, rút đơn | M |
| SV-06 | Xác nhận đề nghị | Đồng ý (tự tạo đăng ký) hoặc từ chối nhận việc | M |
| SV-07 | Khai báo nơi tự liên hệ | Thông tin DN và giấy tiếp nhận | M |
| SV-08 | Theo dõi đăng ký | Trạng thái, lý do từ chối, GVHD | M |
| SV-09 | Đề cương (TTTN) | Nộp và chỉnh sửa theo góp ý | M |
| SV-10 | Nhật ký tuần | Công việc, kết quả, khó khăn, minh chứng | M |
| SV-11 | Nộp báo cáo | Tải file PDF, quản lý phiên bản | M |
| SV-12 | Xem điểm và nhận xét | Sau khi công bố | M |
| SV-13 | Xin đổi hoặc hủy nơi thực tập | Kèm lý do | S |
| SV-14 | Đánh giá doanh nghiệp | Phản hồi sau thực tập | C |
| SV-15 | Chứng nhận số | Tải PDF có QR, chia sẻ link xác minh | M |
| SV-16 | Lưu nháp và gửi đăng ký | Lưu nháp form đăng ký tự liên hệ/phân công trước khi gửi duyệt | M |
| SV-17 | Đề nghị Khoa phân công | Gửi yêu cầu Khoa sắp xếp nơi thực tập khi chưa tìm được chỗ | M |
| SV-18 | Trung tâm thông báo | Xem, lọc, đánh dấu đã đọc thông báo | M |
| SV-19 | Trợ lý ảo RAG Chatbot | Hỏi đáp quy chế, hạn nộp, hồ sơ của mình | S |

### 4.2 Use case chi tiết

#### UC-SV-01: Đăng ký thực tập (Tự liên hệ / Đề nghị Khoa phân công)
- **Tác nhân:** Sinh viên
- **Tiền điều kiện:** đã đăng nhập, đợt đang mở đăng ký. Với nguồn **ứng tuyển qua hệ thống**, khi SV xác nhận đề nghị (`SV-06`), hệ thống tự động tạo thẳng đăng ký `Chờ duyệt` từ dữ liệu đề nghị (không qua form `UC-SV-01`).
- **Hậu điều kiện:** đăng ký ở trạng thái "Chờ duyệt" (hoặc "Chờ phân công nơi thực tập" nếu chọn Khoa phân công).

**Luồng chính**
1. SV chọn đợt thực tập (mỗi đợt gắn 1 loại TTCS hoặc TTTN cố định).
2. Hệ thống kiểm tra điều kiện tiên quyết (số tín chỉ và cờ đã đạt TTCS).
3. SV chọn nguồn: **Tự liên hệ**.
4. SV điền tên DN, MST/mã đơn vị, địa chỉ, thông tin mentor, vị trí, ngày bắt đầu/kết thúc và đính kèm giấy tiếp nhận.
5. SV gửi đăng ký.
6. Hệ thống lưu và thông báo cho Giáo vụ.

**Luồng thay thế**
- 3a. SV chưa có nơi thực tập: chọn "Đề nghị Khoa phân công" → đăng ký chuyển trạng thái "Chờ phân công nơi thực tập".
- 5a. SV chọn "Lưu nháp" để hoàn thiện sau.

**Ngoại lệ**
- 2a. Không đủ điều kiện: hiển thị lý do cụ thể và chặn gửi.
- 5b. Hết hạn hoặc đã có đăng ký hiệu lực trong đợt: từ chối.

```mermaid
flowchart TD
    A["Chọn đợt thực tập"] --> B{"Đủ điều kiện?"}
    B -- Không --> C["Hiển thị lý do và chặn"]
    B -- Có --> D{"Nguồn nơi thực tập?"}
    D -- "Xác nhận đề nghị trên hệ thống" --> E["Tự tạo đăng ký Chờ duyệt từ Offer"]
    D -- "Tự liên hệ" --> F["Nhập DN, mentor, ngày và tải giấy tiếp nhận"]
    D -- "Chưa có nơi" --> G["Gửi đề nghị Khoa phân công"]
    F --> H["Gửi đăng ký (Chờ duyệt)"]
    G --> G1["Chờ phân công nơi thực tập"]
    G1 --> H
    E --> I{"Giáo vụ duyệt?"}
    H --> I
    I -- "Cần bổ sung" --> F
    I -- "Từ chối" --> J["Đăng ký lại nếu còn hạn"]
    I -- "Đồng ý" --> K["Phân công GVHD (và GVPB với TTTN)"]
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
- **Tiền điều kiện:** đã nộp ≥ 80% số tuần nhật ký (làm tròn lên theo `BR-23`), đang trong hạn nộp. Với TTTN, đề cương đã được duyệt.
- **Luồng chính:** tải file `PDF ≤ 20 MB` → hệ thống kiểm tra định dạng, dung lượng → lưu phiên bản → thông báo GVHD.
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
| Đợt thực tập | Có | Tự động gắn loại TTCS hoặc TTTN theo đợt |
| Tên doanh nghiệp, mã số thuế | Có (tự liên hệ) | MST 10 số hoặc 13 số (chi nhánh); cơ quan không có MST dùng mã đơn vị do Giáo vụ nhập; duy nhất theo `(MST 10 số gốc, mã chi nhánh)` |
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
| GV-06 | Cảnh báo chậm tiến độ | SV có ≥ 2 tuần quá hạn chưa nộp nhật ký (`BR-24`) | S |
| GV-07 | Lịch hẹn, biên bản gặp | Tạo lịch, ghi nội dung | C |
| GV-08 | Chấm quá trình và báo cáo | Theo rubric | M |
| GV-09 | Phản biện (TTTN) | Chấm báo cáo được phân công (`40%` điểm TTTN) | M |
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
- **Ngoại lệ:** SV có ≥ 2 tuần quá hạn chưa nộp nhật ký (không cần liên tiếp, `BR-24`) thì hệ thống cảnh báo GV và Giáo vụ.

#### UC-GV-03: Chấm điểm
- **Tiền điều kiện:** hết hạn nộp báo cáo, đang trong thời gian chấm.
- **Luồng chính:** mở báo cáo → chấm từng tiêu chí → hệ thống tính điểm → lưu nháp → bấm "Nộp điểm".
- **Hậu điều kiện:** điểm bị khóa, muốn sửa phải được Giáo vụ mở khóa và ghi lý do.
- **Ngoại lệ:** SV không nộp báo cáo thì điểm báo cáo bằng 0, kèm ghi chú.

### 5.3 Rubric gợi ý (thang 10)

| Tiêu chí báo cáo (GVHD & GVPB) | Trọng số |
|---|---|
| Hiểu biết về đơn vị và công việc | 20% |
| Nội dung chuyên môn, giải quyết vấn đề | 40% |
| Hình thức trình bày, đúng mẫu | 20% |
| Bài học rút ra, đề xuất | 20% |

**Rubric điểm quá trình (TTCS — 20% tổng điểm, thang 10):**

| Tiêu chí quá trình (GVHD) | Trọng số | Cách tính |
|---|---|---|
| Tuân thủ tiến độ nhật ký (đúng hạn, đủ số tuần) | 40% | Hệ thống gợi ý điểm từ tỷ lệ nhật ký đúng hạn, GVHD xác nhận |
| Chất lượng nội dung nhật ký | 40% | GVHD đánh giá mức độ chi tiết, minh chứng công việc |
| Tương tác với GVHD và mentor | 20% | GVHD đánh giá phản hồi, trao đổi trong quá trình thực tập |

> TTTN không có điểm quá trình riêng: GVHD (`30%`) và GVPB (`40%`) chấm độc lập báo cáo và sản phẩm theo rubric báo cáo ở trên.

### 5.4 User story

| Mã | User story | Tiêu chí chấp nhận |
|---|---|---|
| US-GV-01 | Là GV, tôi muốn thấy ngay SV chậm tiến độ | Khi SV có ≥ 2 tuần quá hạn chưa nộp nhật ký (`BR-24`), dashboard hiện cảnh báo |
| US-GV-02 | Là GV, tôi muốn chấm theo rubric | Khi nhập đủ tiêu chí, điểm thành phần giữ 2 chữ số thập phân; điểm tổng kết làm tròn 1 chữ số (`half-up`) rồi so với `PassScore` (`BR-27`) |
| US-GV-03 | Là GV, tôi chỉ muốn thấy SV của mình | Khi truy cập hồ sơ SV khác, hệ thống trả lỗi không có quyền |

---

## 6. MODULE 3: NHÀ TUYỂN DỤNG

### 6.1 Danh sách chức năng

| Mã | Chức năng | Mô tả | Ưu tiên |
|---|---|---|---|
| NTD-01 | Đăng ký tài khoản DN | Thông tin pháp lý, người đại diện | M |
| NTD-02 | Hồ sơ doanh nghiệp | Logo, lĩnh vực, địa chỉ, giới thiệu | M |
| NTD-03 | Quản lý người dùng DN | Phân quyền nội bộ `company_role`: `CompanyAdmin`, `HR` (tin/ứng viên), `Mentor` (nhật ký/đánh giá) | S |
| NTD-04 | Đăng và quản lý tin | Vị trí, yêu cầu, chỉ tiêu, hạn | M |
| NTD-05 | Quản lý ứng viên | Xem CV, lọc, đổi trạng thái | M |
| NTD-06 | Hẹn phỏng vấn | Thời gian, địa điểm hoặc link | S |
| NTD-07 | Gửi đề nghị nhận | Nhập đủ vị trí, mentor, ngày bắt đầu/kết thúc; hạn phản hồi cố định `72 giờ` (`OfferExpiryDays = 3`) | M |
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
| AD-11 | Chứng nhận blockchain | Giáo vụ bấm cấp, thu hồi, cấp lại, gửi lại giao dịch lỗi qua giao diện |
| AD-12 | Quản lý quyền phát hành | Dùng ví admin tách riêng (`DEFAULT_ADMIN_ROLE`) cấp/thu hồi `ISSUER_ROLE` cho ví ký backend |
| AD-13 | Quản lý tri thức RAG Chatbot | Tải lên, cập nhật, ẩn tài liệu quy chế và biểu mẫu hướng dẫn |

---

## 8. Quy tắc nghiệp vụ

| Mã | Quy tắc |
|---|---|
| BR-01 | Mỗi SV chỉ có 1 đăng ký hiệu lực trong 1 đợt (mỗi đợt gắn 1 loại TTCS hoặc TTTN) |
| BR-02 | Phải đạt điều kiện của đợt mới được đăng ký, ngoại lệ do Giáo vụ cấp và ghi lý do |
| BR-03 | TTTN yêu cầu đã đạt TTCS (có thể tắt theo chương trình đào tạo) |
| BR-04 | Chỉ DN đã xác thực được đăng tin, tin phải được duyệt |
| BR-05 | SV có tối đa 5 đơn ứng tuyển đang xử lý (gồm `Đã nộp`, `Đang xem xét`, `Phỏng vấn`, `Đề nghị nhận` — `BR-25`) |
| BR-06 | SV chỉ xác nhận 1 đề nghị, các đơn còn lại tự rút |
| BR-07 | Đề nghị nhận hết hạn sau `72 giờ` (`OfferExpiryDays = 3`) kể từ lúc gửi nếu SV không phản hồi |
| BR-08 | Số SV xác nhận không vượt chỉ tiêu tin |
| BR-09 | Mỗi GVHD tối đa `15` SV mỗi đợt (`MaxStudentsPerLecturer`) |
| BR-10 | GVPB phải khác GVHD |
| BR-11 | Hạn nhật ký là 23:59 Chủ nhật hằng tuần |
| BR-12 | Phải nộp ≥ 80% nhật ký mới được nộp báo cáo cuối |
| BR-13 | Chỉ được đổi nơi thực tập trong 2 tuần đầu, cần GVHD và Giáo vụ duyệt; ngoại lệ bất khả kháng khi DN ngừng tiếp nhận sau tuần 2 do Giáo vụ chuyển nơi, tổng thời lượng tính cộng dồn hai nơi và giữ nguyên nhật ký cũ |
| BR-14 | Điểm đạt khi tổng ≥ 5.0 và không thành phần bắt buộc nào bằng 0 (mọi thành phần có trọng số > 0 trong công thức đợt đều bắt buộc) |
| BR-15 | Điểm đã công bố chỉ sửa khi mở khóa, lưu giá trị cũ và mới |
| BR-16 | Không xóa cứng dữ liệu đăng ký, điểm. Chỉ chuyển trạng thái |
| BR-17 | Chỉ cấp chứng nhận khi SV đạt và điểm đã công bố, khóa |
| BR-18 | Không đưa dữ liệu cá nhân hoặc file lên chuỗi, chỉ ghi mã định danh ngẫu nhiên và mã băm |
| BR-19 | Sửa dữ liệu đã ghi chuỗi phải thu hồi bản cũ, cấp bản mới và liên kết hai bản |
| BR-20 | Lỗi blockchain không chặn công bố điểm, giao dịch được xếp hàng và gửi lại |
| BR-21 | Backend signer giữ khóa ký (đồ án: biến môi trường ngoài repo; triển khai thật: KMS/HSM), không lưu trong mã nguồn hay CSDL |
| BR-22 | Hoàn lại chỉ tiêu tin tuyển dụng khi đăng ký từ nguồn đề nghị bị từ chối hoặc hủy; tin `Đủ chỉ tiêu` tự mở lại `Đang tuyển` nếu còn hạn |
| BR-23 | Tuần nhật ký = tuần lịch Thứ Hai–Chủ nhật giao với khoảng thực tập; số nhật ký yêu cầu = làm tròn lên `80%` tổng số tuần; nhật ký `Trễ` vẫn được tính |
| BR-24 | Cảnh báo chậm tiến độ khi SV có ≥ 2 tuần quá hạn chưa nộp nhật ký (không cần liên tiếp) |
| BR-25 | Đơn đang xử lý gồm: `Đã nộp`, `Đang xem xét`, `Phỏng vấn`, `Đề nghị nhận` |
| BR-26 | Trần GVPB tối đa `15` SV mỗi đợt (`MaxReviewStudents = 15`, cấu hình theo đợt) |
| BR-27 | Điểm thành phần giữ 2 chữ số thập phân; chỉ làm tròn điểm tổng kết 1 chữ số (`half-up`) rồi mới so với `PassScore` |
| BR-28 | DN không nộp phiếu đánh giá sau hạn thì Giáo vụ xử lý/nhập hoặc khóa hồ sơ theo quy chế, không tự gán 0 |

---

## 9. Vòng đời trạng thái

### 9.1 Đăng ký thực tập

```mermaid
stateDiagram-v2
    state "Nháp" as Draft
    state "Chờ phân công nơi thực tập" as WaitingAssignment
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
    Draft --> Pending: SV gửi (Tự liên hệ)
    Draft --> WaitingAssignment: SV đề nghị Khoa phân công
    [*] --> Pending: SV xác nhận đề nghị (Offer)
    WaitingAssignment --> Pending: Giáo vụ gán DN
    Pending --> Revise: Yêu cầu bổ sung
    Revise --> Pending: SV gửi lại
    Pending --> Approved: Giáo vụ duyệt
    Pending --> Rejected: Giáo vụ từ chối
    Approved --> Active: Đến ngày bắt đầu và đã có GVHD
    Approved --> Cancelled: Hủy hợp lệ
    Active --> Cancelled: Dừng thực tập
    Active --> Grading: Hết hạn nộp báo cáo
    Grading --> Passed: Giáo vụ công bố điểm
    Grading --> Failed: Giáo vụ công bố điểm
    Passed --> [*]
    Failed --> [*]
    Rejected --> [*]
    Cancelled --> [*]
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
    Offer --> Withdrawn: SV từ chối (status_reason)
    Offer --> Withdrawn: DN thu hồi (status_reason)
    Offer --> Expired: Quá 72 giờ
    Sent --> Withdrawn
    Review --> Withdrawn
    Interview --> Withdrawn
    Accepted --> [*]
```

> Cột `status_reason` phân biệt rõ 3 nguyên nhân `Đã rút` (`SV tự rút`, `SV từ chối đề nghị`, `Hệ thống tự rút theo BR-06`, `DN thu hồi đề nghị`).

### 9.3 Tin tuyển dụng
`Nháp → Chờ duyệt → Đang tuyển → Đủ chỉ tiêu / Hết hạn → Đã đóng`
- Nhánh phụ: `Chờ duyệt → Bị từ chối → Nháp`; `Đang tuyển → Chờ duyệt` (khi sửa nội dung chính của tin đang hiển thị); `Đủ chỉ tiêu → Đang tuyển` (khi hoàn lại chỉ tiêu theo `BR-22` và còn hạn).

---

## 10. Mô hình dữ liệu

```mermaid
erDiagram
    USERS ||--o| STUDENTS : "là"
    USERS ||--o| LECTURERS : "là"
    USERS ||--o| COMPANY_MEMBERS : "là"
    USERS ||--o{ EVALUATIONS : "chấm"
    COMPANIES ||--|{ COMPANY_MEMBERS : "có"
    COMPANIES ||--o{ JOB_POSTS : "đăng"
    PERIODS ||--o{ JOB_POSTS : "thuộc"
    PERIODS ||--o{ INTERNSHIPS : "gồm"
    STUDENTS ||--o{ APPLICATIONS : "nộp"
    JOB_POSTS ||--o{ APPLICATIONS : "nhận"
    APPLICATIONS ||--o| OFFERS : "sinh"
    APPLICATIONS |o--o| INTERNSHIPS : "tạo"
    STUDENTS ||--o{ INTERNSHIPS : "đăng ký"
    COMPANIES |o--o{ INTERNSHIPS : "tiếp nhận"
    LECTURERS |o--o{ INTERNSHIPS : "hướng dẫn"
    LECTURERS |o--o{ INTERNSHIPS : "phản biện"
    COMPANY_MEMBERS |o--o{ INTERNSHIPS : "mentor"
    INTERNSHIPS ||--o{ WEEKLY_LOGS : "có"
    INTERNSHIPS ||--o{ REPORTS : "nộp"
    INTERNSHIPS ||--o{ EVALUATIONS : "được chấm"
    INTERNSHIPS ||--o{ BLOCKCHAIN_RECORDS : "xác thực"
    BLOCKCHAIN_RECORDS |o--o| BLOCKCHAIN_RECORDS : "thay thế"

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
        boolean ttcs_passed
    }
    LECTURERS {
        uuid user_id PK
        string lecturer_code UK
        string department
        int max_students
    }
    COMPANIES {
        uuid id PK
        string tax_code
        string branch_code
        string name
        string address
        string verify_status
    }
    COMPANY_MEMBERS {
        uuid user_id PK
        uuid company_id FK
        string company_role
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
        jsonb config_json
    }
    JOB_POSTS {
        uuid id PK
        uuid company_id FK
        uuid period_id FK
        string title
        string description
        string requirements
        string major
        string internship_type
        string work_mode
        string location
        string allowance
        int quota
        int filled_count
        date deadline
        string status
    }
    APPLICATIONS {
        uuid id PK
        uuid job_post_id FK
        uuid student_id FK
        string cv_url
        string cover_letter
        string status
        string status_reason
    }
    OFFERS {
        uuid id PK
        uuid application_id FK
        uuid mentor_id FK
        string position
        date start_date
        date end_date
        datetime sent_at
        datetime expires_at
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
        uuid application_id FK
        string source
        string company_name
        string tax_code
        string address
        string mentor_name
        string mentor_email
        string mentor_phone
        string position
        date start_date
        date end_date
        int total_weeks
        string receipt_file_url
        string status
        decimal final_score
    }
    WEEKLY_LOGS {
        uuid id PK
        uuid internship_id FK
        int week_no
        string content
        string status
        boolean is_late
        datetime submitted_at
        datetime reviewed_at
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
        string contract_address
        string source_type
        uuid source_id
        string record_id UK
        string file_url
        string data_hash
        string tx_hash
        string revoke_tx_hash
        string revoke_reason
        int retry_count
        string last_error
        int chain_id
        string status
        uuid replaced_by FK
        uuid created_by FK
        datetime confirmed_at
    }
```

**Bảng hỗ trợ:**
- Nghiệp vụ & hệ thống: `interviews`, `consents`, `appointments`, `notifications`, `attachments`, `change_requests`, `audit_logs`, `blockchain_issuers`.
- Nhóm RAG Chatbot (§16): `kb_documents`, `kb_chunks`, `chat_sessions`, `chat_messages`.

**Ràng buộc cơ sở dữ liệu trọng yếu:**
- `INTERNSHIPS`: unique `(student_id, period_id)` cho các bản ghi hiệu lực (`status NOT IN ('Rejected', 'Cancelled')`).
- `COMPANIES`: unique `(tax_code, branch_code)`.
- `WEEKLY_LOGS`: unique `(internship_id, week_no)`.
- Kiểm tra chỉ tiêu tin (`BR-08`) và giới hạn 5 đơn đang xử lý (`BR-05`) thực hiện trong cùng database transaction.
- `PERIODS.config_json` lưu dạng `jsonb` và kiểm schema theo các khóa cấu hình tại §18.1.

---

## 11. Ma trận thông báo

| Sự kiện | Người nhận | Kênh |
|---|---|---|
| Mở đợt thực tập | SV, GV, DN | Web, email |
| DN được xác thực hoặc bị từ chối | NTD | Web, email |
| Tin tuyển dụng được duyệt hoặc bị từ chối | NTD | Web, email |
| Có đơn ứng tuyển mới | NTD | Web, email |
| Đổi trạng thái đơn, có đề nghị hoặc đề nghị hết hạn | SV, NTD | Web, email |
| Đăng ký được duyệt / từ chối / cần bổ sung | SV | Web, email |
| Phân công hướng dẫn / phản biện | SV, GV | Web, email |
| Đề cương được duyệt hoặc yêu cầu sửa | SV, GV | Web, email |
| GV nhận xét nhật ký tuần | SV | Web |
| Sắp đến hạn nhật ký, báo cáo | SV | Web, email |
| SV chậm tiến độ | GV, Giáo vụ | Web |
| Yêu cầu đổi / hủy nơi thực tập | GVHD, Giáo vụ, SV | Web, email |
| Đến hạn đánh giá | Mentor, GV | Email |
| Công bố điểm hoặc mở khóa điểm | SV, GV, Giáo vụ | Web, email |
| Cấp hoặc thu hồi chứng nhận | SV | Web, email |
| Ghi blockchain thất bại hoặc số dư ví phát hành thấp | Giáo vụ | Web, email |

---

## 12. Yêu cầu phi chức năng

| Nhóm | Yêu cầu |
|---|---|
| Hiệu năng | Trang phản hồi < 3 giây, chịu được 500 người dùng đồng thời trong ngày mở đăng ký |
| Bảo mật | HTTPS, băm mật khẩu (bcrypt/argon2), JWT gồm access token 30 phút + refresh token 7 ngày (khóa tài khoản có hiệu lực ngay), phân quyền theo vai trò và theo bản ghi, khóa khi đăng nhập sai nhiều lần |
| Dữ liệu cá nhân | Tuân thủ Luật Bảo vệ dữ liệu cá nhân (hiệu lực 01/01/2026), SV đồng ý qua `consents` trước khi chia sẻ CV cho DN |
| File | Quét mã độc; định dạng & giới hạn riêng: Báo cáo cuối `PDF ≤ 20 MB`; Đề cương `PDF/DOCX ≤ 10 MB`; CV `PDF/DOCX ≤ 5 MB`; Giấy tiếp nhận và minh chứng `PDF/JPG/PNG ≤ 5 MB` |
| Khả dụng | Uptime ≥ 99%, sao lưu hằng ngày |
| Giao diện | Responsive trên điện thoại, tiếng Việt |
| Kiểm toán | Lưu lịch sử duyệt và sửa điểm |
| Blockchain | Ghi bất đồng bộ, không làm chậm giao diện, theo dõi số dư phí gas |

---

## 13. Ngoại lệ và tình huống đặc biệt

| Tình huống | Cách xử lý |
|---|---|
| DN ngừng tiếp nhận giữa chừng | DN hoặc SV báo, Giáo vụ chuyển nơi thực tập (kể cả sau tuần 2 theo ngoại lệ `BR-13`), tổng thời lượng tính cộng dồn hai nơi và giữ nhật ký cũ |
| GVHD nghỉ hoặc đổi | Phân công lại, lịch sử nhận xét được giữ |
| SV bảo lưu, dừng thực tập | Chuyển "Đã hủy" kèm lý do |
| Mentor không có tài khoản | Gửi link mời, hoặc cho tải phiếu đóng dấu |
| Hết hạn mà SV chưa đăng ký | Đưa vào danh sách cần Khoa xử lý |
| Hai người cùng xác nhận suất cuối | Kiểm tra chỉ tiêu trong transaction, người sau nhận thông báo hết chỗ |

---

## 14. Danh sách màn hình

| Khu vực | Màn hình |
|---|---|
| Công khai | Trang chủ, danh sách tin, chi tiết tin, đăng nhập, đăng ký DN, quên mật khẩu, xác minh chứng nhận, Chatbot công khai |
| Sinh viên | Dashboard, hồ sơ/CV & đồng ý chia sẻ, đơn ứng tuyển, đăng ký thực tập, đề cương (TTTN), nhật ký, báo cáo, đổi/hủy nơi thực tập, kết quả, chứng nhận số, trung tâm thông báo, Chatbot SV |
| Giảng viên | Dashboard, SV hướng dẫn, chi tiết SV, duyệt đề cương, nhật ký chờ xem, chấm điểm, phản biện (TTTN), Chatbot GV |
| Nhà tuyển dụng | Dashboard, hồ sơ DN, quản lý thành viên DN (HR/Mentor), quản lý tin, ứng viên, lịch phỏng vấn, thực tập sinh, đánh giá, Chatbot NTD |
| Giáo vụ | Đợt thực tập, tài khoản, duyệt DN/tin/đăng ký, phân công GVHD/GVPB, xử lý yêu cầu đổi/hủy, điểm & mở khóa, cấp/thu hồi chứng nhận, quyền phát hành, biểu mẫu, nhật ký hệ thống, thống kê, quản lý tri thức Chatbot |

---

## 15. Ứng dụng công nghệ Blockchain

### 15.1 Mục đích và nguyên tắc
Blockchain được dùng để **chứng minh dữ liệu không bị sửa sau khi ghi** và cho bên thứ ba xác minh. Nó không thay thế cơ sở dữ liệu, và không tự chứng minh dữ liệu nhập vào là đúng. Quy trình duyệt của Khoa vẫn bắt buộc.

| Lưu ngoài chuỗi (CSDL, kho file) | Lưu trên chuỗi |
|---|---|
| Hồ sơ SV, CV, nhật ký, báo cáo | Mã định danh bản ghi (ngẫu nhiên) |
| Điểm, nhận xét, phiếu đánh giá | Mã băm SHA-256 của file |
| File PDF chứng nhận | Thời điểm cấp, thời điểm thu hồi |

Người dùng **không cần ví tiền mã hóa**. Backend signer giữ khóa ví phát hành (đồ án: biến môi trường ngoài repo; triển khai thật: KMS/HSM) để ký giao dịch. Giáo vụ chỉ thao tác cấp/thu hồi chứng nhận trên giao diện web; ví admin tách riêng (`DEFAULT_ADMIN_ROLE`) quản lý `ISSUER_ROLE`.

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

> Trong phạm vi đồ án, khối `KMS hoặc HSM giữ khóa` được thay bằng biến môi trường bảo mật ngoài repo; khi triển khai thật chuyển sang KMS/HSM.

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

### 15.6 Sơ đồ tuần tự cấp và xác minh (bất đồng bộ qua hàng đợi)

```mermaid
sequenceDiagram
    actor KH as Giáo vụ
    participant API as Backend API
    participant Q as Hàng đợi giao dịch
    participant W as Blockchain Worker
    participant BC as Smart Contract
    actor SV as Sinh viên
    actor XM as Bên xác minh

    KH->>API: Yêu cầu cấp chứng nhận
    API->>API: Tạo PDF/JSON có QR, băm SHA-256, lưu trạng thái "Chờ ghi"
    API->>Q: Đẩy job issue(recordId, dataHash)
    API-->>KH: Trả về ngay (không chặn UI)
    Q->>W: Lấy job
    W->>BC: issue(recordId, dataHash)
    BC-->>W: Xác nhận txHash
    W->>API: Cập nhật trạng thái "Đã xác nhận"
    API-->>SV: Thông báo chứng nhận sẵn sàng
    SV->>XM: Chia sẻ file / link QR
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

## 16. Trợ lý ảo RAG Chatbot

### 16.1 Mục tiêu và nguyên tắc
Trợ lý ảo sử dụng kiến trúc **RAG (Retrieval-Augmented Generation)** để giải đáp nhanh quy chế thực tập, mốc thời gian, hướng dẫn nộp hồ sơ/nhật ký/báo cáo và tra cứu trạng thái hồ sơ cá nhân theo đúng phân quyền.
- **Không bịa đặt thông tin:** mọi câu trả lời về quy chế bắt buộc dựa trên đoạn văn bản truy xuất từ kho tri thức (`kb_chunks`) và **kèm trích dẫn nguồn** (tên tài liệu, mục).
- **Ngoài phạm vi:** nếu không tìm thấy đoạn tri thức đạt ngưỡng tương đồng, chatbot trả lời không đủ cơ sở và hướng dẫn liên hệ Giáo vụ.
- **Phân quyền dữ liệu:** chatbot chỉ truy xuất tài liệu tri thức và dữ liệu nghiệp vụ thuộc phạm vi vai trò của người đang hỏi.

### 16.2 Phân quyền tri thức theo vai trò

| Vai trò | Tài liệu quy chế (`kb_documents`) | Dữ liệu nghiệp vụ được phép tra cứu |
|---|---|---|
| Khách | Tài liệu công khai (giới thiệu đợt, hướng dẫn chung, cách xác minh QR) | Tin tuyển dụng công khai, trạng thái đợt mở |
| Sinh viên | Tài liệu công khai + hướng dẫn SV | Điều kiện tín chỉ, trạng thái đăng ký, hạn nhật ký/báo cáo, điểm đã công bố của **chính SV đó** |
| Giảng viên | Tài liệu công khai + hướng dẫn GV | Danh sách SV hướng dẫn/phản biện, SV chậm tiến độ, hạn chấm của **chính GV đó** |
| Nhà tuyển dụng | Tài liệu công khai + hướng dẫn NTD | Tin tuyển dụng, ứng viên, thực tập sinh thuộc **DN của mình** |
| Giáo vụ (Admin) | Toàn bộ kho tri thức + **quyền quản trị** (thêm/sửa/ẩn tài liệu) | Số liệu thống kê tổng hợp của đợt, danh sách hồ sơ chờ duyệt |

### 16.3 Kiến trúc và mô hình dữ liệu RAG

```mermaid
flowchart LR
    U["Người dùng (Web)"] --> API["Backend API / Chat Endpoint"]
    API --> AUTH["Kiểm tra vai trò & phạm vi"]
    AUTH --> RET["Truy xuất Vector (pgvector, top_k=5)"]
    DB[("kb_documents / kb_chunks")] --> RET
    AUTH --> BIZ["Truy vấn dữ liệu nghiệp vụ theo user_id"]
    RET --> LLM["LLM Tổng hợp + Trích dẫn"]
    BIZ --> LLM
    LLM --> API
    API --> LOG[("chat_sessions / chat_messages")]
```

| Bảng | Các cột chính | Mục đích |
|---|---|---|
| `kb_documents` | `id`, `title`, `category`, `visibility_roles`, `file_url`, `is_active`, `updated_by`, `updated_at` | Quản lý tài liệu quy chế, biểu mẫu, FAQ |
| `kb_chunks` | `id`, `document_id (FK)`, `chunk_index`, `content`, `embedding (vector)`, `metadata_json` | Lưu đoạn văn bản và vector phục vụ tìm kiếm ngữ nghĩa |
| `chat_sessions` | `id`, `user_id (nullable)`, `role`, `created_at` | Phiên hội thoại (hỗ trợ cả Khách và người dùng đăng nhập) |
| `chat_messages` | `id`, `session_id (FK)`, `sender`, `content`, `citations_json`, `created_at` | Lưu lịch sử hỏi đáp và nguồn trích dẫn |

### 16.4 Tiêu chí chấp nhận

| Cho | Khi | Thì |
|---|---|---|
| SV hỏi điều kiện TTTN | Gửi câu hỏi trên Chatbot | Trả lời đúng `110` tín chỉ + đạt TTCS kèm trích dẫn tài liệu quy chế |
| SV hỏi điểm của SV khác | Gửi câu hỏi trên Chatbot | Từ chối truy xuất vì vi phạm phạm vi dữ liệu cá nhân |
| Câu hỏi ngoài quy chế thực tập | Không có chunk đạt ngưỡng | Trả lời không có thông tin trong tài liệu và gợi ý liên hệ Giáo vụ |
| Giáo vụ ẩn tài liệu quy chế cũ | SV hỏi lại nội dung đó | Chatbot không còn trích dẫn tài liệu đã ẩn |

---

## 17. Lộ trình triển khai (16 tuần song song)

Dự án được triển khai theo cơ cấu **5 thành viên** (`TV1 Nhóm trưởng`, `TV2`, `TV3`, `TV4`, `TV5`). Toàn bộ phạm vi của **Thành viên 1 (Nhóm trưởng)** — gồm Blockchain, RAG Chatbot, Đăng ký Thực tập & Theo dõi quá trình — đã **hoàn thành 100%** kèm [báo cáo nghiệm thu](docs/bao-cao/BaoCao_ThanhVien1_NhomTruong.md); lộ trình còn lại phân bổ cân bằng cho **TV2**, **TV3**, **TV4** và **TV5**:

| Giai đoạn | Thời gian | Nội dung thực hiện song song | Đầu ra chính |
|---|---|---|---|
| **GĐ1: Khởi động & Nền tảng** | Tuần 1 – 2 | Chốt BA v1.5, thiết kế ERD/API contract, dựng repo, Docker (SQL Server + Qdrant HNSW), CI/CD GitHub Actions (`develop → main`), Auth JWT *(TV2 phụ trách nền tảng)* | Tài liệu BA v1.5, DB schema, khung Backend, Frontend & CI |
| **GĐ2: MVP Nghiệp vụ lõi** | Tuần 3 – 7 | **Luồng A (TV2):** Đợt thực tập, Import SV/GV, Hồ sơ SV & Auth.<br>**Luồng B (TV3):** Doanh nghiệp, Tin tuyển dụng, Ứng tuyển, Phỏng vấn, Offer `72h`.<br>**Luồng C (TV4):** Portal DThU (Trang chủ/Tin tức/Ảnh), Kho Tệp dùng chung (`FileService`), Biểu mẫu, `AuditLogs` & Mobile Expo.<br>**Luồng D (TV1 Nhóm trưởng — ✅ Đã xong):** Đăng ký thực tập 3 nguồn, Duyệt & Phân công GVHD/GVPB/Mentor. | Chạy trọn luồng đăng ký, tuyển dụng, cổng thông tin & phân công GV |
| **GĐ3: Theo dõi, Điểm, Blockchain & RAG** | Tuần 8 – 12 | **Luồng E (TV1 Nhóm trưởng — ✅ Đã xong):** Đề cương, Nhật ký tuần, Báo cáo, Đổi/Hủy nơi, Smart contract `InternshipRegistry`, Worker, `/xac-minh`, RAG Chatbot (`Qdrant` + `BM25`).<br>**Luồng F (TV5):** Rubric chấm điểm, Khóa/công bố điểm, Trung tâm thông báo, Dashboard thống kê. | Hoàn chỉnh toàn bộ nghiệp vụ, chấm điểm, cấp/xác minh chứng nhận và Chatbot |
| **GĐ4: Tích hợp, Kiểm thử & Nghiệm thu** | Tuần 13 – 16 | Tích hợp chéo E2E giữa **TV2 – TV3 – TV4 – TV5** với lõi **TV1 (Nhóm trưởng)** đã xong; kiểm thử tải (`500 CCU`), bảo mật & phân quyền, sửa lỗi, hoàn thiện báo cáo đồ án | Bản release ổn định, test report, slide & demo bảo vệ |

---

## 18. Quy chuẩn nghiệp vụ và cấu hình chốt cho đồ án

Tất cả các điểm nghiệp vụ trước đây cần xác nhận đã được chuẩn hóa và cố định theo quy mô đồ án và cấu hình thực tế của hệ thống:

### 18.1 Điều kiện, thời lượng và công thức điểm chuẩn

| Hạng mục | Thực tập công sở (TTCS) | Thực tập tốt nghiệp (TTTN) | Ghi chú cấu hình |
|---|---|---|---|
| Số tín chỉ tối thiểu | `70` tín chỉ | `110` tín chỉ | Cấu hình qua `MinCredits` |
| Điều kiện tiên quyết | Không yêu cầu | Bắt buộc đã đạt TTCS | Cấu hình qua `RequirePassedTtcs` |
| Thời lượng thực tập | `6 – 8` tuần | `10 – 15` tuần | `MinDurationWeeks` – `MaxDurationWeeks` |
| Đề cương thực tập | Không bắt buộc | Bắt buộc nộp và được GVHD duyệt | `RequireProposal` |
| Tỷ lệ nhật ký tối thiểu | `80%` số tuần (làm tròn lên, gồm cả nhật ký `Trễ`) | `80%` số tuần (làm tròn lên, gồm cả nhật ký `Trễ`) | `MinLogPercent` (`BR-23`) |
| Công thức điểm tổng kết | `40%` DN + `20%` Quá trình GVHD + `40%` Báo cáo GVHD | `30%` DN + `30%` Báo cáo GVHD + `40%` Phản biện GVPB | Tổng trọng số = `100%` |
| Thang điểm & điều kiện đạt | Thang `0 – 10`; thành phần giữ 2 chữ số thập phân, tổng kết làm tròn 1 chữ số (`half-up`) rồi so `>= 5.0` và không thành phần nào `= 0` | Thang `0 – 10`; thành phần giữ 2 chữ số thập phân, tổng kết làm tròn 1 chữ số (`half-up`) rồi so `>= 5.0` và không thành phần nào `= 0` | `PassScore = 5.0` (`BR-27`, `BR-14`) |
| Phản biện / bảo vệ | Không có GVPB (`ReviewerWeight = 0%`) | Có Giảng viên phản biện chấm độc lập (`ReviewerWeight = 40%`), không tổ chức hội đồng | Phân công GVPB bởi Giáo vụ (`MaxReviewStudents = 15`) |

### 18.2 Phạm vi vận hành, xác thực, Blockchain và RAG Chatbot

| Nội dung | Quy chuẩn chốt cho hệ thống |
|---|---|
| Quy trình SV tự liên hệ DN | Không bắt buộc giấy giới thiệu trước; SV khai báo thông tin đơn vị (MST 10/13 số hoặc mã đơn vị do Giáo vụ cấp) và tải lên **giấy tiếp nhận** (`PDF/JPG/PNG ≤ 5 MB`) để Giáo vụ phê duyệt. |
| Phạm vi triển khai | Vận hành chuẩn cho quy mô **một Khoa**, với vai trò Giáo vụ/Khoa quản lý tập trung các đợt thực tập. |
| Cơ chế đăng nhập & phân quyền | Đăng nhập nội bộ bằng **Email (hoặc MSSV tra ra email) + Mật khẩu**, JWT gồm access token `30 phút` + refresh token `7 ngày` cho 4 vai trò (`Student`, `Lecturer`, `CompanyMember`, `Admin`), phân quyền phụ DN qua `company_role`; không dùng SSO trường. |
| Quản trị Blockchain & khóa phát hành | Chỉ ghi `recordId` ngẫu nhiên (32 bytes) và mã băm `SHA-256` lên smart contract `InternshipRegistry`; xử lý bất đồng bộ qua hàng đợi. Backend signer giữ khóa (`ENV` ngoài repo khi dev/đồ án, `KMS/HSM` khi thật); ví admin tách riêng quản lý `ISSUER_ROLE`. |
| Mạng Blockchain & chi phí vận hành | Triển khai trên **Polygon Amoy Testnet** (`ChainId = 80002`, `GasLimit = 250,000`), không phát sinh phí thật; hỗ trợ chế độ mô phỏng cục bộ (`chain-ledger.json`) để demo. |
| Thông số RAG Chatbot | Truy xuất `top_k = 5` chunk, lọc theo phân quyền vai trò, bắt buộc trả về trích dẫn nguồn (`citations_json`), thời gian phản hồi mục tiêu `< 5 giây`. |

---

## 19. Phân công nhóm 5 thành viên (TV1 Nhóm trưởng đã hoàn thành & chia đều cho 4 thành viên còn lại)

> **Cập nhật tổ chức nhóm (v1.5 — 16/12/2026):** **Thành viên 1 (Nhóm trưởng)** đã hoàn thành 100% phần mã nguồn và nghiệm thu ([BaoCao_ThanhVien1_NhomTruong.md](docs/bao-cao/BaoCao_ThanhVien1_NhomTruong.md): `106/106` Backend Unit Test, `34/34` Hardhat, `20/20` RAG Benchmark & `30/30` Live Gemini, `20/20` SQL E2E, Playwright `27/27`). Toàn bộ khối lượng còn lại được phân công cân đối cho **4 thành viên còn lại (`TV2`, `TV3`, `TV4`, `TV5`)**, nâng tổng quy mô lên **5 thành viên**.

### 19.1 Phân công theo module, model, API và màn hình

| Thành viên | Trạng thái | Vai trò & Phạm vi module | Model / Bảng sở hữu | Khối lượng API & Màn hình Frontend | Đầu ra bàn giao & kiểm thử |
|---|---|---|---|---|---|
| **Thành viên 1 (Nhóm trưởng)** | ✅ **Hoàn thành 100%** *(đã có báo cáo kết quả)* | **Blockchain, RAG Chatbot, Đăng ký Thực tập & Theo dõi quá trình** | `BlockchainRecords`, `BlockchainIssuers`, `KnowledgeDocuments`, `KnowledgeChunks`, `ChatSessions`, `ChatMessages`, `Internships`, `WeeklyLogs`, `Reports`, `ChangeRequests`, `Meetings`, `CompanyFeedbacks` (12 bảng) | **60/60 API** (`14` Blockchain + `16` Chat/KB + `30` Thực tập/Theo dõi) · **17 màn hình/widget** (`/xac-minh`, `/verify`, `/app/chung-nhan`, `/app/chung-nhan-cua-toi`, `/app/tri-thuc-chatbot`, `ChatbotWidget`, 12 màn hình Thực tập & Theo dõi qua 4 vai trò) | Đã hoàn thành toàn bộ mã nguồn & nghiệm thu ([BA Nhóm trưởng](docs/ba/BA_ThanhVien1_NhomTruong.md), [Báo cáo Nhóm trưởng](docs/bao-cao/BaoCao_ThanhVien1_NhomTruong.md)) |
| **Thành viên 2** | ⏳ Đang thực hiện | **Nền tảng Xác thực JWT, Quản lý Tài khoản/Import SV–GV & Đợt thực tập (`PeriodConfig`)** | `Users`, `StudentProfiles`, `LecturerProfiles`, `InternshipPeriods` (4 bảng) | **16–17 API** (`POST /api/auth/login`, `GET /api/public/periods`, `/api/me/*`, `/api/admin/users/*`, `/api/admin/lecturers`, `/api/periods/*`) · **6 nhóm màn hình** (Đăng nhập/Đổi MK, Đợt của tôi, Hồ sơ cá nhân, QL Đợt thực tập, QL Tài khoản & Import) | Unit Test Auth/Account/Eligibility + RBAC phân quyền & vòng đời Đợt `Draft → Open → Closed` ([BA TV2](docs/ba/BA_ThanhVien2.md)) |
| **Thành viên 3** | ⏳ Đang thực hiện | **Doanh nghiệp, Xác thực MST, Sàn Tuyển dụng, Ứng tuyển & Offer 72h** | `Companies`, `CompanyMembers`, `JobPosts`, `Applications` (4 bảng) | **28 API** (`POST /api/auth/register-company`, `/api/companies/*`, `/api/job-posts/*`, `/api/applications/*`, `/api/dashboard/company`) · **8 nhóm màn hình** (Đăng ký DN, Tin tuyển dụng công khai + Chi tiết, Ứng tuyển của tôi, Workspace DN 4 trang, Duyệt DN & Tin phía Giáo vụ) | Luồng Xác thực DN → Đăng/Duyệt tin → Ứng tuyển (`5` đơn) → Offer 72h → Sinh `Internship` `SystemOffer` & hoàn chỉ tiêu `BR-22` ([BA TV3](docs/ba/BA_ThanhVien3.md)) |
| **Thành viên 4** | ⏳ Đang thực hiện | **Cổng thông tin (Portal DThU), Kho Tệp dùng chung (`FileService`), Biểu mẫu, `AuditLogs` & Mobile Expo** | `Attachments`, `PortalNews`, `GalleryPhotos`, `FormTemplates`, `AuditLogs` (5 bảng + `PortalSeed` & `mobile/`) | **15 API + App Mobile** (`GET /api/public/portal`, `/api/admin/news/*`, `/api/admin/gallery/*`, `GET /api/admin/audit-logs`, `/api/files/*`, `/api/forms/*`) · **7 nhóm màn hình Web + Mobile Expo** (Trang chủ Boxed Layout, Tin tức, Thư viện ảnh, QL Nội dung/Biểu mẫu/AuditLogs + `mobile/src/`) | Unit Test `FileService` (`8` category) & `PortalSeederTests`; bảo mật tải tệp chống IDOR, CRUD Tin tức/Ảnh/Biểu mẫu & Mobile Expo ([BA TV4](docs/ba/BA_ThanhVien4.md)) |
| **Thành viên 5** | ⏳ Đang thực hiện | **Đánh giá & Chấm điểm Rubric, Trung tâm Thông báo (`Notifier`), Dashboard Thống kê & QA Hệ thống** | `Evaluations`, `Notifications` (2 bảng + tổng hợp thống kê đọc từ các phân hệ) | **14 API + QA toàn hệ thống** (`/api/evaluations/*`, `/api/periods/{id}/publish-scores`, `/api/notifications/*`, `/api/dashboard/student`, `/api/dashboard/lecturer`, `/api/admin/stats`) · **6 màn hình & Trung tâm QA** (Kết quả SV, Chấm điểm GV/DN, Công bố/Mở khóa điểm Admin, Thông báo, Thống kê) | Unit Test `ScoringCalculator` (`BR-14`/`BR-15`/`BR-27`/`BR-28`), kích hoạt thu hồi `BR-19` với TV1, kiểm thử tải `500 CCU` & E2E 5 thành viên ([BA TV5](docs/ba/BA_ThanhVien5.md)) |

### 19.2 Ma trận khớp nối dữ liệu & API giữa 5 thành viên

| Luồng giao tiếp (Bên tạo → Bên nhận) | Điểm khớp nối chuẩn (Model / API / Service) | Ràng buộc đồng bộ & trạng thái |
|---|---|---|
| **TV2 → TV1 (Nhóm trưởng), TV3, TV4, TV5** | `Users` (JWT + `Role`), `InternshipPeriods` (`PeriodConfig`), `StudentProfiles`, `LecturerProfiles` | Mọi phân hệ dùng chung `CurrentUser`, `PeriodConfig` và `PeriodService.CheckEligibilityAsync`. |
| **TV4 → TV1, TV2, TV3, TV5** | `FileService` (`/api/files` với 8 `category`), `AuditLogs` (`Notifier.Audit`), `PortalNews` & `GalleryPhotos` | Mọi phân hệ tải tệp qua `FileService` có `UploadedByUserId` + `Sha256Hash` chống IDOR và ghi biến động vào `AuditLogs`. |
| **TV3 ↔ TV1 (Nhóm trưởng — ✅ Đã sẵn sàng)** | SV xác nhận Offer (`POST /api/applications/{id}/accept`) → tạo `Internships` (`Source = SystemOffer`, `Status = Pending`, `ApplicationId`) | Chạy cùng transaction; nếu TV1 hủy/từ chối hồ sơ `SystemOffer`, `InternshipService` tự động hoàn `AcceptedCount` và mở lại `Open` (`BR-22`). |
| **TV1 (Nhóm trưởng) → TV5** | `Internships` (`Active → Grading` khi qua `ReportDeadline`), `WeeklyLogs` (`BR-23`), `Reports` (`FinalReport`) | TV5 đọc `Internships` + `Periods.ConfigJson` để chấm `Evaluations`, tính `FinalScore` (`BR-27`), chốt `Passed`/`Failed`, công bố & khóa điểm (`BR-14`, `BR-15`). |
| **TV5 → TV1 (Nhóm trưởng — ✅ Đã sẵn sàng)** | `Internships` đạt `Status = Passed`, `IsScorePublished = true`, `IsScoreLocked = true` (`BR-17`) | TV1 chỉ cho phép cấp chứng nhận khi thỏa `BR-17`; khi TV5 mở khóa điểm (`POST /api/evaluations/internship/{id}/unlock` — `BR-15`/`BR-19`), tự động thu hồi bản ghi Blockchain cũ (`RevokeAsync`). |
| **TV1, TV2, TV3, TV4 → TV5 (Thông báo)** | Gọi `NotificationService` của TV5 để ghi `Notifications` và gửi Email/Web theo ma trận §11 | Dùng chung mã sự kiện chuẩn (`PeriodOpened`, `OfferSent`, `Assigned`, `LogSubmitted`, `EvaluationPublished`, `CertificateIssued`...). |
| **TV2, TV3, TV4, TV5 → TV1 (RAG Chatbot — ✅ Đã sẵn sàng)** | `ChatBusinessContext` đọc read-only `Periods`, `JobPosts`, `Internships`, `WeeklyLogs`, `Evaluations` | Lọc bắt buộc theo `Role` và `UserId` người hỏi (§16.2); tự động cập nhật khi các phân hệ ghi dữ liệu vào SQL Server. |

### 19.3 Danh mục tài liệu phân công & báo cáo chi tiết (5 thành viên)

| Thành viên | Tài liệu đặc tả BA chi tiết | Báo cáo nghiệm thu | Trạng thái |
|---|---|---|---|
| **Thành viên 1 (Nhóm trưởng)** | [docs/ba/BA_ThanhVien1_NhomTruong.md](docs/ba/BA_ThanhVien1_NhomTruong.md) | [docs/bao-cao/BaoCao_ThanhVien1_NhomTruong.md](docs/bao-cao/BaoCao_ThanhVien1_NhomTruong.md) · [OCR P1](docs/chuyen-de/BaoCao_P1_OCR_Vision_TV1.md) | ✅ Hoàn thành 100% *(đã live VPS/Netlify 02/01/2027)* |
| **Thành viên 2** | [docs/ba/BA_ThanhVien2.md](docs/ba/BA_ThanhVien2.md) | *(Cập nhật khi hoàn thành)* | ⏳ Đang thực hiện |
| **Thành viên 3** | [docs/ba/BA_ThanhVien3.md](docs/ba/BA_ThanhVien3.md) | *(Cập nhật khi hoàn thành)* | ⏳ Đang thực hiện |
| **Thành viên 4** | [docs/ba/BA_ThanhVien4.md](docs/ba/BA_ThanhVien4.md) | *(Cập nhật khi hoàn thành)* | ⏳ Đang thực hiện |
| **Thành viên 5** | [docs/ba/BA_ThanhVien5.md](docs/ba/BA_ThanhVien5.md) | *(Cập nhật khi hoàn thành)* | ⏳ Đang thực hiện |

---

## 20. Cập nhật vận hành thực tế (v1.6 — 02/01/2027)

> Ghi nhận trạng thái live production sau khi hoàn tất CI/CD 11 tầng / 22 job (PR #11 `0780b28` → `main` `836c2b2`) và giữ nguyên toàn bộ đặc tả nghiệp vụ gốc §1–§19.

| Hạng mục | Trạng thái live production (`02/01/2027`) |
|---|---|
| **Hạ tầng triển khai** | Frontend HTTPS trên **Netlify** (`https://dthu-internship.netlify.app`, giao diện sáng mặc định, proxy `/api` `26s`) · Backend trên **VPS `180.93.154.231`** (4 container `~1.22 GiB / 3.8 GiB`: `internship-api`, `internship-hardhat`, `internship-qdrant`, `internship-sqlserver`) · `298` tài khoản dữ liệu thực tế |
| **OCR & Trích xuất giấy tờ (P1)** | **`OCR_PROVIDER=modal`** (chỉ chạy trên Modal GPU `L4 → T4`, model `qwen3.5-4b-bf16`, `min_containers=0`, `scaledown_window=60`, `zeroRetention=true`, `consentRequired=true`). Đã kiểm chứng **`5` job `BusinessLicense` thật** (`avgLatencyMs: 11703.2 ms`), hit **cache SHA-256**, thẻ thống kê Việt hóa tại `/app/thong-ke` |
| **RAG Chatbot (`Trợ lý ảo`)** | **`Gemini gemini-3.5-flash-lite` chỉ dùng cho Chatbot RAG** + **`Qdrant v1.13.4` HNSW** (`36` tài liệu / `105` vector), `grounded=true`, `~1.4 s` qua Netlify HTTPS trên cả 4 vai trò |
| **Blockchain EVM thật** | **`BLOCKCHAIN_SIM=false`**, node nội bộ **`internship-hardhat` (`chainId: 31337`)**, contract `0x5FbDB2315678afecb367f032d93F642f64180aa3`, **`15` bản ghi on-chain thật** (`12` Confirmed, `1` Revoked, `1` FinalReportHash, `1` EvaluationHash), `12/12` test SHA-256 `Valid`/`Mismatch`. Polygon Amoy (`chainId: 80002`, `0xE045...0ef1`) được giữ làm tham chiếu public testnet tùy chọn |
| **CI/CD & Kiểm thử** | `.github/workflows/ci.yml` **DAG 11 tầng / 22 job**; **`234/234`** unit test Release; **`6/6`** Python worker; **`78/78`** E2E SQL Server (`14/14` bảo mật/biên + `11/11` OCR P1); chịu tải `5.000` request (`P95 356.92 ms`) |
