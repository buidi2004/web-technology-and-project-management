# BA CHI TIẾT — THÀNH VIÊN 1 (NHÓM TRƯỞNG)
## Phân hệ Blockchain (Chứng nhận số) & Trợ lý ảo RAG Chatbot

> Tài liệu này trích xuất và cụ thể hóa phần việc của **Thành viên 1 (Nhóm trưởng)** từ [BA_He_thong_Quan_ly_Thuc_tap.md](../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.3) để triển khai trực tiếp Backend, Smart Contract, Frontend và kiểm thử.

---

## 1. Phạm vi sở hữu của Thành viên 1

| Hạng mục | Chi tiết |
|---|---|
| **Vai trò** | Nhóm trưởng (điều phối, review PR) & phụ trách trực tiếp **Blockchain + RAG Chatbot** |
| **Bảng CSDL sở hữu** | `BLOCKCHAIN_RECORDS`, `blockchain_issuers`, `kb_documents`, `kb_chunks`, `chat_sessions`, `chat_messages` |
| **Smart Contract** | `backend/contracts/InternshipRegistry.sol` (Polygon Amoy Testnet, `ChainId = 80002`, `GasLimit = 250,000`) |
| **Thành phần Backend** | `BlockchainService`, `BlockchainWorker`, `IBlockchainGateway`, `PolygonAmoyBlockchainGateway`, `SimulatedBlockchainGateway`, `RagChatService`, `KnowledgeBaseService` |
| **Màn hình Frontend** | Trang xác minh công khai (`/verify`), màn hình cấp/thu hồi chứng nhận & quản lý ví phát hành (Giáo vụ), nút tải/chia sẻ QR chứng nhận (SV), widget/trang RAG Chatbot (5 vai trò) & quản trị kho tri thức (Giáo vụ) |

---

## 2. Phân hệ Blockchain — Chứng nhận số thực tập

### 2.1 Nguyên tắc nghiệp vụ & bảo mật (BR-17 → BR-21)
- **Không lưu PII lên chuỗi:** chỉ ghi `recordId` ngẫu nhiên (32 bytes) và `dataHash` (`SHA-256` của file chứng nhận). Họ tên, MSSV, điểm, email chỉ nằm trong file chứng nhận lưu ngoài chuỗi.
- **Điều kiện cấp (`BR-17`):** chỉ cấp khi `INTERNSHIPS.status == Passed`, `is_score_published == true` và `is_score_locked == true`.
- **Ghi bất đồng bộ (`BR-20`):** API cấp chứng nhận chỉ tạo bản ghi `Queued` và trả về ngay, `BlockchainWorker` xử lý gửi transaction nền; lỗi mạng/gas không chặn công bố điểm và cho phép gửi lại (`retry_count`).
- **Thu hồi & cấp lại (`BR-19`):** nếu sửa dữ liệu đã ghi chuỗi (ví dụ mở khóa và sửa điểm), bắt buộc thu hồi bản cũ (`revoke(recordId, replacedBy)`) và tạo bản mới liên kết qua `replaced_by`.
- **Quản lý khóa (`BR-21`, `AD-12`):** Backend signer giữ khóa ký (`ENV` ngoài repo khi dev/đồ án; KMS/HSM khi triển khai thật). Ví admin (`DEFAULT_ADMIN_ROLE`) tách riêng để cấp/thu hồi `ISSUER_ROLE` cho ví ký. Giáo vụ không giữ private key.

### 2.2 Luồng cấp, thu hồi & xác minh công khai

```mermaid
sequenceDiagram
    actor KH as Giáo vụ
    participant API as Backend API (BlockchainService)
    participant Q as Hàng đợi (Queued)
    participant W as BlockchainWorker
    participant GW as PolygonAmoy / Simulated Gateway
    participant SC as Smart Contract (InternshipRegistry)
    actor SV as Sinh viên
    actor XM as Bên xác minh

    KH->>API: Yêu cầu cấp chứng nhận (đơn lẻ / hàng loạt)
    API->>API: Kiểm tra BR-17, sinh file JSON/PDF gắn QR + SHA-256
    API->>Q: Lưu BlockchainRecord (status = Queued)
    API-->>KH: Trả về ngay (không chặn UI)
    Q->>W: Lấy batch bản ghi Queued
    W->>GW: IssueAsync(recordId, dataHash)
    GW->>SC: issue(recordId, dataHash)
    SC-->>GW: Transaction receipt (txHash)
    W->>API: Cập nhật Confirmed + confirmed_at + gọi Notifier (TV5)
    API-->>SV: Thông báo chứng nhận sẵn sàng
    SV->>XM: Chia sẻ file / link QR (/verify?recordId=...)
    XM->>API: POST /api/public/verify hoặc /verify-file
    API->>SC: verify(recordId, dataHash)
    SC-->>API: exists, matched, revoked, issuedAt
    API-->>XM: Hợp lệ / Đã thu hồi / Không khớp / Không tìm thấy
```

### 2.3 Vòng đời `BLOCKCHAIN_RECORDS`
- `Queued` → `Sent` → `Confirmed` → `Revoked`
- `Queued` / `Sent` → `Failed` → `Queued` (khi Giáo vụ bấm gửi lại; trước khi gửi lại phải kiểm tra `recordId` đã tồn tại trên chuỗi chưa để tránh ghi trùng).

### 2.4 Smart contract `InternshipRegistry.sol`
- Kế thừa `AccessControl` (OpenZeppelin 5.x), vai trò `ISSUER_ROLE`.
- Các hàm chính:
  - `issue(bytes32 recordId, bytes32 dataHash)` (`onlyRole(ISSUER_ROLE)`)
  - `revoke(bytes32 recordId, bytes32 replacedBy)` (`onlyRole(ISSUER_ROLE)`)
  - `verify(bytes32 recordId, bytes32 dataHash)` (`view` → `exists, matched, revoked, issuedAt`)
- Sau khi deploy, ví admin gọi `grantRole(ISSUER_ROLE, signerWalletAddress)`.

### 2.5 API Endpoints Blockchain

| Method | Endpoint | Quyền | Mô tả |
|---|---|---|---|
| `POST` | `/api/public/verify` | Công khai | Xác minh theo `recordId` + `dataHash` |
| `GET` | `/api/public/verify/{recordId}` | Công khai | Tra cứu trạng thái bản ghi theo `recordId` |
| `POST` | `/api/public/verify-file` | Công khai | Upload file chứng nhận, server băm SHA-256 và đối chiếu on-chain |
| `POST` | `/api/blockchain/certificates/{internshipId}` | `Admin` | Cấp chứng nhận cho 1 sinh viên thỏa `BR-17` |
| `POST` | `/api/blockchain/periods/{periodId}/issue-batch` | `Admin` | Cấp hàng loạt cho toàn đợt |
| `POST` | `/api/blockchain/records/{id}/revoke` | `Admin` | Thu hồi (và tùy chọn cấp lại bản mới `replaced_by`) |
| `POST` | `/api/blockchain/process-queue` | `Admin` | Kích hoạt xử lý hàng đợi thủ công (ngoài worker nền) |
| `GET/POST` | `/api/blockchain/issuers` | `Admin` | Danh sách / cấp / thu hồi ví phát hành (`blockchain_issuers`) |

---

## 3. Phân hệ RAG Chatbot — Trợ lý ảo hỏi đáp quy chế & hồ sơ

### 3.1 Nguyên tắc hoạt động
1. **Grounded & Citation bắt buộc:** mọi câu trả lời về quy chế, biểu mẫu, mốc thời gian phải truy xuất từ `kb_chunks` (`pgvector`, `top_k = 5`) và trả về `citations_json` (tên tài liệu, mục).
2. **Không bịa đặt ngoài phạm vi:** nếu không có chunk đạt ngưỡng tương đồng, trả lời chưa có thông tin trong tài liệu chính thức và gợi ý liên hệ Giáo vụ.
3. **Lọc dữ liệu theo đúng phân quyền (`role` + `user_id`):** chatbot tuyệt đối không rò rỉ dữ liệu của SV/GV/DN khác.

### 3.2 Ma trận phân quyền tri thức Chatbot

| Vai trò | Kho tri thức (`kb_documents.visibility_roles`) | Dữ liệu nghiệp vụ được truy vấn read-only |
|---|---|---|
| `Guest` (Khách) | Tài liệu công khai (quy trình chung, cách xác minh QR) | Tin tuyển dụng công khai, danh sách đợt đang mở |
| `Student` | Công khai + hướng dẫn SV | Điều kiện tín chỉ, trạng thái đăng ký, hạn nhật ký/báo cáo, điểm đã công bố của **chính SV đó** |
| `Lecturer` | Công khai + hướng dẫn GV | Danh sách SV hướng dẫn/phản biện, cảnh báo SV chậm tiến độ (`BR-24`), hạn chấm của **chính GV đó** |
| `CompanyMember` | Công khai + hướng dẫn NTD | Tin tuyển dụng, ứng viên, thực tập sinh thuộc **DN của mình** |
| `Admin` (Giáo vụ) | Toàn bộ kho tri thức + **quyền CRUD/ẩn tài liệu** | Thống kê tổng hợp của đợt, danh sách hồ sơ chờ duyệt |

### 3.3 Bảng dữ liệu RAG

| Bảng | Cột chính | Ghi chú |
|---|---|---|
| `kb_documents` | `id`, `title`, `category`, `visibility_roles`, `file_url`, `is_active`, `updated_by`, `updated_at` | Tài liệu PDF/DOCX/Markdown do Giáo vụ tải lên |
| `kb_chunks` | `id`, `document_id (FK)`, `chunk_index`, `content`, `embedding (vector)`, `metadata_json` | Chia đoạn ~500–800 token, index vector bằng `pgvector` |
| `chat_sessions` | `id`, `user_id (nullable)`, `role`, `created_at` | Hỗ trợ cả Khách (anonymous session) và người dùng đăng nhập |
| `chat_messages` | `id`, `session_id (FK)`, `sender`, `content`, `citations_json`, `created_at` | Lưu lịch sử hội thoại và trích dẫn |

### 3.4 API Endpoints RAG Chatbot (đề xuất chuẩn hóa)

| Method | Endpoint | Quyền | Mô tả |
|---|---|---|---|
| `POST` | `/api/chat/sessions` | Công khai / Đăng nhập | Tạo phiên chat mới gắn `role` hiện tại |
| `GET` | `/api/chat/sessions/{id}/messages` | Chủ phiên / `Admin` | Lấy lịch sử tin nhắn kèm trích dẫn |
| `POST` | `/api/chat/sessions/{id}/messages` | Công khai / Đăng nhập | Gửi câu hỏi → truy xuất `kb_chunks` + dữ liệu nghiệp vụ theo quyền → trả lời + `citations` |
| `GET/POST` | `/api/admin/kb/documents` | `Admin` | Danh sách / tải lên & đánh chỉ mục tài liệu tri thức |
| `PATCH/DELETE` | `/api/admin/kb/documents/{id}` | `Admin` | Bật/tắt (`is_active`) hoặc xóa tài liệu khỏi kho tri thức |

---

## 4. Điểm khớp nối với các thành viên khác

| Thành viên | Giao diện khớp nối với Thành viên 1 |
|---|---|
| **TV2 (Nền tảng & Auth)** | Dùng `CurrentUser` (`user_id`, `role`), `FileService` (`attachments`) để lưu file chứng nhận & file tài liệu `kb_documents` |
| **TV3 (Doanh nghiệp & Tuyển dụng)** | RAG Chatbot đọc `JOB_POSTS` công khai (cho Khách/SV) hoặc theo `company_id` (cho NTD) |
| **TV4 (Thực tập & Theo dõi)** | RAG Chatbot đọc `INTERNSHIPS`, `WEEKLY_LOGS`, `REPORTS` theo `student_id` / `lecturer_id` |
| **TV5 (Điểm, Thông báo & QA)** | TV5 chốt & khóa điểm (`BR-17`) để mở khóa cấp chứng nhận; TV1 gọi `Notifier` của TV5 khi `Confirmed` / `Revoked` / `Failed` (`CertificateIssued`, `CertificateRevoked`, `BlockchainFailed`); phối hợp TV5 chạy E2E |

---

## 5. Checklist triển khai cho Thành viên 1

- [ ] **Blockchain:** viết test Hardhat/Foundry cho `InternshipRegistry.sol` (`issue`, `revoke`, `verify`, `ISSUER_ROLE`) và deploy lên Polygon Amoy Testnet.
- [ ] **Blockchain Backend & UI:** kiểm thử luồng `Queued → Sent → Confirmed`, xử lý `Failed → Queued` (chống cấp trùng), `Revoke & Reissue` (`replaced_by`), trang `/verify` quét QR + upload file.
- [ ] **RAG Pipeline:** dựng `pgvector`, bộ nạp & chunking tài liệu (`kb_documents` → `kb_chunks`), lọc quyền theo `visibility_roles` + `user_id`.
- [ ] **Chatbot UI & Admin KB:** giao diện chat hiển thị trích dẫn nguồn, màn hình Giáo vụ thêm/ẩn tài liệu tri thức.
- [ ] **Tiêu chí nghiệm thu:** đạt 100% test cases ở mục §15.9 (Blockchain) và §16.4 (RAG Chatbot) trong BA tổng.
