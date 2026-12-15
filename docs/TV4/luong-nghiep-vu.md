# TV4 · Luồng ứng tuyển và xác nhận thực tập

## F04 và F06 qua các vai trò

Sinh viên chọn một bản CV đang hoạt động. Doanh nghiệp xét đơn theo từng bước. Chỉ sinh viên sở hữu đơn mới có thể nhận lời, từ chối hoặc hủy xác nhận. Mỗi lần chuyển trạng thái thành công tăng phiên bản và ghi một sự kiện lịch sử.

```mermaid
flowchart TD
    A([Sinh viên chọn tin và CV]) --> B{Hồ sơ, CV và tin hợp lệ?}
    B -- Không --> E[Trả lỗi, giữ nguyên dữ liệu]
    B -- Có --> C{Đã nộp cùng tin?}
    C -- Có --> E
    C -- Không --> D[SUBMITTED]
    D --> V[VIEWED]
    V --> S[SHORTLISTED]
    S --> I[INTERVIEW]
    V --> I
    V --> O[ACCEPTED]
    S --> O
    I --> O
    D & V & S & I --> W[WITHDRAWN]
    D & V & S & I & O --> R[REJECTED có lý do]
    O --> N[DECLINED]
    O --> F{Đủ điều kiện và còn chỗ xác nhận trong kỳ?}
    F -- Không --> H[Giữ nguyên lời mời]
    F -- Có --> T[CONFIRMED]
    T --> K[CANCELLED có lý do]
    K --> L([Có thể chọn lời mời khác])
```

Doanh nghiệp chỉ được thu hồi lời mời trước khi sinh viên xác nhận. Lý do từ chối ứng viên, thu hồi hoặc hủy xác nhận phải có từ 1 đến 1.000 ký tự sau khi bỏ khoảng trắng ở hai đầu. Sinh viên được rút đến hết bước phỏng vấn. Đơn kết thúc vẫn giữ liên kết CV và không được nộp lại cùng tin.

## Trình tự nộp đơn

```mermaid
sequenceDiagram
    actor SV as Sinh viên
    participant UI as React
    participant API as M4
    participant DB as MySQL
    participant U as M1
    participant P as M3
    participant S as M2
    SV->>UI: Chọn CV và gửi đơn
    UI->>API: POST /applications
    API->>DB: BEGIN READ COMMITTED
    API->>P: Đọc ID chủ tin
    API->>U: Khóa tài khoản theo ID
    API->>P: Khóa doanh nghiệp rồi tin, kiểm tra lại
    API->>S: Khóa hồ sơ
    API->>U: Đọc kỳ từ danh tính sinh viên
    API->>S: Khóa CV đúng chủ và kiểm tra active
    API->>DB: Kiểm tra trùng và hạn tại thời điểm ghi
    alt Không thỏa điều kiện
        API->>DB: ROLLBACK
        API-->>UI: ErrorDto
    else Đủ điều kiện
        API->>DB: INSERT đơn và lịch sử, COMMIT
        API-->>UI: 201 ApplicationDetailDto
    end
```

Các cổng M1, M2 và M3 chạy trong cùng tiến trình, dùng chung một DbContext, một kết nối và giao dịch. Bước đọc đầu chỉ tìm ID để khóa theo thứ tự. Kiểm tra lại sau khi khóa giúp xử lý trường hợp tin vừa đóng, doanh nghiệp vừa bị đình chỉ hoặc CV vừa được lưu trữ. Không mở luồng PDF trong giao dịch.

## Hai yêu cầu xác nhận trong cùng học kỳ

```mermaid
sequenceDiagram
    participant A as Yêu cầu xác nhận A
    participant DB as MySQL
    participant B as Yêu cầu xác nhận B
    A->>DB: BEGIN, khóa tài khoản theo ID
    B->>DB: BEGIN, chờ khóa cùng sinh viên
    A->>DB: Khóa doanh nghiệp, tin, hồ sơ rồi đơn A
    A->>DB: Kiểm tra owner, eligibility, version và ACCEPTED
    A->>DB: Thêm xác nhận active, đổi trạng thái, ghi lịch sử
    A->>DB: COMMIT
    DB-->>A: Thành công
    DB-->>B: Cấp khóa sau A
    B->>DB: Đọc lại dữ liệu theo READ COMMITTED
    alt Khác đơn, cùng kỳ
        B->>DB: Đã có xác nhận, ROLLBACK
        DB-->>B: 409 CONFIRMATION_EXISTS
    else Cùng đơn và version cũ
        B->>DB: Version đã thay đổi, ROLLBACK
        DB-->>B: 409 VERSION_CONFLICT
    end
```

Hai yêu cầu khóa tài khoản theo cùng thứ tự. Yêu cầu đến sau kiểm tra lại phiên bản và xác nhận đang hiệu lực. Cột sinh `active_slot` bằng 1 khi hiệu lực và NULL khi đã hủy. Ràng buộc duy nhất theo sinh viên, học kỳ và cột này bảo vệ cả trường hợp một luồng ghi bỏ qua bước kiểm tra trước. Hủy xác nhận luôn ghi lý do, tăng cả hai phiên bản và giải phóng chỗ trong kỳ.

## Quyền sau khi nộp

| Tình huống | Nộp mới | Xét và tải CV của doanh nghiệp | Xác nhận mới | Xác nhận đã có |
| --- | --- | --- | --- | --- |
| Chủ ACTIVE, doanh nghiệp VERIFIED, tin APPROVED còn hạn | Có | Có theo trạng thái đơn | Có nếu ACCEPTED | Giữ |
| Cùng điều kiện nhưng tin hết hạn hoặc CLOSED | Không | Có theo trạng thái đơn | Có nếu ACCEPTED | Giữ |
| Chủ bị khóa, doanh nghiệp chưa VERIFIED hoặc tin SUSPENDED | Không | Không | Không | Giữ và đánh dấu cần xem xét |

Doanh nghiệp chỉ tải được CV của đơn thuộc tin của mình ở các bước SUBMITTED, VIEWED, SHORTLISTED, INTERVIEW, ACCEPTED và CONFIRMED. Khi bị đình chỉ, tài khoản còn hoạt động chỉ xem được thông tin tối thiểu. Sinh viên vẫn được xem và tải CV cũ, từ chối hoặc hủy theo đúng trạng thái. Không thu hồi được tệp đã tải về. Báo cáo M5 đếm xác nhận còn hiệu lực, kể cả các trường hợp cần xem xét. Chỉ tiêu tuyển là cảnh báo phía M3 khi tổng số lời mời đang chờ và số xác nhận vượt chỉ tiêu.
