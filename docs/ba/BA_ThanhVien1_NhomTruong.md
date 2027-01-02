# BA CHI TIẾT — THÀNH VIÊN 1 (NHÓM TRƯỞNG)
## Phân hệ Blockchain, RAG Chatbot, Đăng ký Thực tập & Theo dõi quá trình

> Tài liệu này hợp nhất toàn bộ đặc tả nghiệp vụ và kỹ thuật của **Thành viên 1 (Nhóm trưởng)** gồm phần việc **Blockchain & RAG Chatbot** và **Phân hệ Thực tập & Theo dõi quá trình**, đối chiếu trực tiếp với [BA_He_thong_Quan_ly_Thuc_tap.md](../../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.5) và mã nguồn đã hoàn thiện.  
> **Trạng thái nghiệm thu:** ✅ **Đã hoàn thành 100%** (cơ cấu nhóm **5 thành viên** hiện hành: **TV1 Nhóm trưởng — Bùi Dĩ** ✅ Đã xong, cùng **TV2**, **TV3**, **TV4**, **TV5**).  
> **Bổ sung live production (02/01/2027):** xem **Phần C** — cập nhật đầy đủ **OCR Modal GPU (`OCR_PROVIDER=modal`)**, **RAG Chatbot live VPS (`Gemini + Qdrant 105 vector`)**, **Blockchain Hardhat EVM thật (`chainId: 31337`, `BLOCKCHAIN_SIM=false`, `15` bản ghi on-chain)**, **CI/CD 11 tầng / 22 job**, bảo mật/hiệu năng và vá lỗi audit BE↔FE.

---

## 0. Tổng quan hợp nhất — Thành viên 1 (Nhóm trưởng)

| Hạng mục | Phần A: Blockchain & RAG Chatbot | Phần B: Thực tập & Theo dõi quá trình | Tổng hợp sở hữu (Nhóm trưởng) |
|---|---|---|---|
| **Bảng CSDL sở hữu** | `BLOCKCHAIN_RECORDS`, `blockchain_issuers`, `kb_documents`, `kb_chunks`, `chat_sessions`, `chat_messages` (6 bảng) | `Internships`, `WeeklyLogs`, `Reports`, `ChangeRequests`, `Meetings`, `CompanyFeedbacks` (6 bảng) | **12 bảng dữ liệu** + Smart Contract `InternshipRegistry.sol` |
| **API Endpoints (`Endpoints.cs`)** | **30 API** (`14` Blockchain/Verify + `16` Chat/KB) | **30 API** (`13` Internships + `2` ChangeRequests + `13` Tracking + `2` AutoAssign/Unregistered) | **60/60 API** đã kết nối & đồng bộ FE–BE |
| **Màn hình Frontend** | `/xac-minh`, `/verify`, `/app/chung-nhan`, `/app/chung-nhan-cua-toi`, `/app/tri-thuc-chatbot`, `ChatbotWidget` (5 vai trò) | **12 màn hình** (SV: `3`, GV: `5`, NTD: `1`, Giáo vụ: `3`) | **17 màn hình & widget chuyên biệt** |
| **Kiểm chứng chất lượng** | `34/34` Hardhat, RAG Benchmark `20/20` (100%), Qdrant HNSW `36` tài liệu / `104` vector (live VPS `02/01/2027`: `105` vector), `5/5` nhóm E2E TV1 | `20/20` SQL Server E2E ([acceptance_tv4.py](../../backend/tests/e2e/acceptance_tv4.py)), Playwright 4 vai trò `0` lỗi | **106/106** unit test Backend (mốc 16/12; cập nhật 02/01/2027: **234/234** Release), `0` lỗi build/lint, Playwright **5 vai trò** `0` console error / `0` HTTP `>= 400` |

---

## Phần A — Phân hệ Blockchain & Trợ lý ảo RAG Chatbot

### 1. Phạm vi sở hữu của Thành viên 1

| Hạng mục | Chi tiết |
|---|---|
| **Vai trò** | Nhóm trưởng (điều phối, review PR) & phụ trách trực tiếp **Blockchain + RAG Chatbot** |
| **Bảng CSDL sở hữu** | `BLOCKCHAIN_RECORDS`, `blockchain_issuers`, `kb_documents`, `kb_chunks`, `chat_sessions`, `chat_messages` |
| **Smart Contract** | `backend/contracts/InternshipRegistry.sol` — mốc 16/12: Polygon Amoy Testnet (`ChainId = 80002`, `GasLimit = 250,000`); **live production 02/01/2027:** Hardhat EVM nội bộ VPS (`ChainId = 31337`, `0x5FbDB2315678afecb367f032d93F642f64180aa3`, `BLOCKCHAIN_SIM=false`) — xem **Phần C.9** |
| **Thành phần Backend** | `BlockchainService`, `BlockchainWorker`, `IBlockchainGateway`, `PolygonAmoyBlockchainGateway`, `SimulatedBlockchainGateway`, `RagChatService`, `KnowledgeBaseService`, `GeminiChatProvider`, `GeminiEmbeddingProvider`, `QdrantVectorStore`, `KnowledgeRetriever`, `ChatBusinessContext`, `QueryExpander` |
| **Màn hình Frontend** | Trang xác minh công khai (`/xac-minh` & `/verify`), màn hình cấp/thu hồi chứng nhận & quản lý ví phát hành (`/app/chung-nhan`, Giáo vụ), tải/chia sẻ QR chứng nhận (`/app/chung-nhan-cua-toi`, SV), `ChatbotWidget` (5 vai trò + chế độ mở rộng + trích dẫn bấm được + gợi ý nối tiếp + copy/retry + responsive mobile), quản trị kho tri thức & Benchmark 20 kịch bản (`/app/tri-thuc-chatbot`, Giáo vụ), và thẻ giới thiệu RAG (`36 tài liệu chính thức · Qdrant HNSW` trên `HomeMiddleSections`) |

---

### 2. Phân hệ Blockchain — Chứng nhận số thực tập

#### 2.1 Nguyên tắc nghiệp vụ & bảo mật (BR-17 → BR-21)
- **Không lưu PII lên chuỗi:** chỉ ghi `recordId` ngẫu nhiên (32 bytes) và `dataHash` (`SHA-256` của file chứng nhận). Họ tên, MSSV, điểm, email chỉ nằm trong file chứng nhận lưu ngoài chuỗi.
- **Điều kiện cấp (`BR-17`):** chỉ cấp khi `INTERNSHIPS.status == Passed`, `is_score_published == true` và `is_score_locked == true`.
- **Ghi bất đồng bộ (`BR-20`):** API cấp chứng nhận chỉ tạo bản ghi `Queued` và trả về ngay, `BlockchainWorker` xử lý gửi transaction nền; lỗi mạng/gas không chặn công bố điểm và cho phép gửi lại (`retry_count`).
- **Thu hồi & cấp lại (`BR-19`):** nếu sửa dữ liệu đã ghi chuỗi (ví dụ mở khóa và sửa điểm), bắt buộc thu hồi bản cũ (`revoke(recordId, replacedBy)`) và tạo bản mới liên kết qua `replaced_by`.
- **Quản lý khóa (`BR-21`, `AD-12`):** Backend signer giữ khóa ký (`ENV` ngoài repo khi dev/đồ án; KMS/HSM khi triển khai thật). Ví admin (`DEFAULT_ADMIN_ROLE`) tách riêng để cấp/thu hồi `ISSUER_ROLE` cho ví ký. Giáo vụ không giữ private key.

#### 2.2 Luồng cấp, thu hồi & xác minh công khai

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

#### 2.3 Vòng đời `BLOCKCHAIN_RECORDS`
- `Queued` → `Sent` → `Confirmed` → `Revoked`
- `Queued` / `Sent` → `Failed` → `Queued` (khi Giáo vụ bấm gửi lại; trước khi gửi lại phải kiểm tra `recordId` đã tồn tại trên chuỗi chưa để tránh ghi trùng).

#### 2.4 Smart contract `InternshipRegistry.sol`
- Kế thừa `AccessControl` (OpenZeppelin 5.x), vai trò `ISSUER_ROLE`.
- Các hàm chính:
  - `issue(bytes32 recordId, bytes32 dataHash)` (`onlyRole(ISSUER_ROLE)`)
  - `revoke(bytes32 recordId, bytes32 replacedBy)` (`onlyRole(ISSUER_ROLE)`)
  - `verify(bytes32 recordId, bytes32 dataHash)` (`view` → `exists, matched, revoked, issuedAt`)
- Sau khi deploy, ví admin gọi `grantRole(ISSUER_ROLE, signerWalletAddress)`.

#### 2.5 API Endpoints Blockchain (đã triển khai)

| Method | Endpoint | Quyền | Mô tả |
|---|---|---|---|
| `POST` | `/api/public/verify` | Công khai | Xác minh theo `recordId` + `dataHash` |
| `GET` | `/api/public/verify/{recordId}` | Công khai | Tra cứu trạng thái bản ghi theo `recordId` |
| `POST` | `/api/public/verify-file` | Công khai | Upload file chứng nhận, server băm SHA-256 và đối chiếu on-chain |
| `GET` | `/api/certificates` | Đăng nhập (lọc theo vai trò) | Danh sách chứng nhận |
| `GET` | `/api/certificates/{id}/download` | Chủ sở hữu / `Admin` | Tải file chứng nhận |
| `POST` | `/api/certificates/issue/{internshipId}` | `Admin` | Cấp chứng nhận cho 1 sinh viên thỏa `BR-17` |
| `POST` | `/api/certificates/issue-batch/{periodId}` | `Admin` | Cấp hàng loạt cho toàn đợt |
| `POST` | `/api/certificates/{id}/revoke` | `Admin` | Thu hồi (và tùy chọn cấp lại bản mới `replaced_by`) |
| `POST` | `/api/certificates/{id}/retry` | `Admin` | Gửi lại giao dịch `Failed` |
| `POST` | `/api/certificates/process-queue` | `Admin` | Kích hoạt xử lý hàng đợi thủ công (ngoài worker nền 15 giây/lần) |
| `GET/POST` | `/api/certificates/issuers`, `/api/certificates/issuers/{id}/revoke` | `Admin` | Danh sách / cấp / thu hồi ví phát hành (`blockchain_issuers`) |

> Ghi chú: bản BA v1.3 đề xuất tiền tố `/api/blockchain/...`; code thực tế dùng `/api/certificates/...` (frontend đã gọi theo đường dẫn này), bảng trên đã cập nhật cho khớp.

---

### 3. Phân hệ RAG Chatbot — Trợ lý ảo hỏi đáp quy chế & hồ sơ

#### 3.1 Nguyên tắc hoạt động
1. **Grounded & Citation bắt buộc:** mọi câu trả lời về quy chế, biểu mẫu, mốc thời gian phải truy xuất từ **Hybrid RAG (Qdrant HNSW Cosine 768d + Okapi BM25 + RRF `k = 60` + Per-Document Diversity Cap `maxPerDoc = 2`, `top_k = 5`, tự fallback SQL Server)** và trả về `citations_json` (tên tài liệu, mục).
2. **Không bịa đặt ngoài phạm vi:** nếu không có chunk đạt ngưỡng tương đồng hoặc thuộc chủ đề ngoài học vụ (thời tiết, giá vàng...), trả lời chưa có thông tin trong tài liệu chính thức và gợi ý liên hệ Giáo vụ.
3. **Lọc dữ liệu theo đúng phân quyền (`role` + `user_id`):** chatbot tuyệt đối không rò rỉ dữ liệu của SV/GV/DN khác hoặc tài liệu nội bộ vượt quyền.
4. **Bảo mật & Ngôn ngữ tự nhiên:** **Chống Prompt Injection / Jailbreak xác định trước truy xuất (`0 ms`)**; chuẩn hóa viết tắt/không dấu/telex tiếng Việt (`QueryExpander`: `sv`, `cntt`, `khmt`, `tcnh`, `sptin`, `ttcs`, `tttn`, `cty`...); hỗ trợ giao tiếp đồng cảm (`SmallTalk`).

#### 3.2 Ma trận phân quyền tri thức Chatbot

| Vai trò | Kho tri thức (`kb_documents.visibility_roles`) | Dữ liệu nghiệp vụ được truy vấn read-only |
|---|---|---|
| `Guest` (Khách) | Tài liệu công khai (quy trình chung, cách xác minh QR, từ điển viết tắt, biểu mẫu email) | Tin tuyển dụng công khai, danh sách đợt đang mở, **đề xuất công ty & vị trí thực tập đa tín hiệu** (lọc ngành/kỹ năng/khu vực/hình thức/phụ cấp) |
| `Student` | Công khai + hướng dẫn SV | Điều kiện tín chỉ, trạng thái đăng ký, hạn nhật ký/báo cáo, điểm đã công bố của **chính SV đó** + **đề xuất công ty & vị trí thực tập cá nhân hóa** theo ngành, kỹ năng & tín chỉ |
| `Lecturer` | Công khai + hướng dẫn GV | Danh sách SV hướng dẫn/phản biện, cảnh báo SV chậm tiến độ (`BR-24`), hạn chấm của **chính GV đó** |
| `CompanyMember` | Công khai + hướng dẫn NTD | Tin tuyển dụng, ứng viên, thực tập sinh thuộc **DN của mình** |
| `Admin` (Giáo vụ) | Toàn bộ kho tri thức + **quyền CRUD/ẩn tài liệu** | Thống kê tổng hợp của đợt, danh sách hồ sơ chờ duyệt |

#### 3.3 Bảng dữ liệu RAG

| Bảng | Cột chính | Ghi chú |
|---|---|---|
| `kb_documents` | `id`, `title`, `category`, `visibility_roles`, `file_url`, `is_active`, `updated_by`, `updated_at` | Tài liệu PDF/DOCX/Markdown do Giáo vụ tải lên |
| `kb_chunks` | `id`, `document_id (FK)`, `chunk_index`, `content`, `embedding (varbinary float32)`, `embedding_model`, `metadata_json` | Chia đoạn theo mục/điều (`ChunkTargetChars = 650`, `ChunkMaxChars = 1.100`, gối đầu `120` ký tự; ~104 chunks từ 36 tài liệu) |
| `chat_sessions` | `id`, `user_id (nullable)`, `role`, `created_at` | Hỗ trợ cả Khách (anonymous session) và người dùng đăng nhập |
| `chat_messages` | `id`, `session_id (FK)`, `sender`, `content`, `citations_json`, `created_at` | Lưu lịch sử hội thoại và trích dẫn |

> **Kiến trúc RAG nâng cấp so với BA v1.3:** hệ thống chạy **Qdrant v1.13.4 (Vector DB HNSW Cosine: `768d` với Gemini `gemini-embedding-001` hoặc fallback `1.024d` với `local-hash-v2-1024`, tự động tái tạo collection khi đổi `VectorSize`)** song song SQL Server 2022 (`kb_chunks`), kết hợp **Hybrid Dense HNSW + Okapi BM25 + RRF (`k = 60`) + Multi-signal Reranker + Per-Document Diversity Cap (`maxPerDoc = 2`) + Lazy SQL Embedding Fetching + Query Expansion/Multi-turn + Pre-Retrieval Normalized Answer Cache (`~1,17 ms`)** (`top_k = 5`, `Rag:MinScore = 0.28`, `ChunkTargetChars = 650`), tự fallback sang SQL Server nếu Qdrant tắt. Ở tầng sinh câu trả lời, hỗ trợ **Native Gemini Developer API (`gemini-3.5-flash-lite` với `thinkingLevel = "minimal"` + `gemini-embedding-001`)** cấu hình cục bộ qua `appsettings.Development.local.json` (đã `.gitignore`), và tự fallback an toàn về `AnswerComposer` (Extractive) + `local-hash-v2-1024` khi thiếu key hoặc gặp HTTP `429`. Kho tri thức seed **36 tài liệu chuẩn** (`26` cốt lõi + `10` Markdown nhúng `KbMarkdown/*.md`), tự đồng bộ & đánh chỉ mục lại khi thay đổi.

#### 3.4 API Endpoints RAG Chatbot (đã triển khai)

| Method | Endpoint | Quyền | Mô tả |
|---|---|---|---|
| `POST` | `/api/chat/sessions` | Công khai / Đăng nhập | Tạo phiên chat mới gắn `role` hiện tại (kèm câu hỏi gợi ý) |
| `GET` | `/api/chat/sessions` | Đăng nhập | Danh sách phiên của tôi |
| `GET` | `/api/chat/sessions/{id}/messages` | Chủ phiên / `Admin` | Lấy lịch sử tin nhắn kèm trích dẫn |
| `POST` | `/api/chat/sessions/{id}/messages` | Chủ phiên | Gửi câu hỏi → Guard (Prompt Injection/RBAC) → Answer Cache → Qdrant HNSW + BM25 + RRF + dữ liệu nghiệp vụ → Gemini / Extractive → trả lời + `citations` + `followUpSuggestions` + telemetry (`vectorBackend`, `latencyMs`, `fromCache`, `llmModel`, `mode`: `greeting`/`llm`/`extractive`/`guard`/`no-info`) |
| `GET` | `/api/admin/kb/stats` | `Admin` | Thống kê kho tri thức, sức khỏe Qdrant HNSW (`pointCount`, `vectorSize`, collection), cache hit/miss, `llmEnabled`/`llmModel` & độ trễ trung bình |
| `GET` | `/api/admin/kb/analytics` | `Admin` | Báo cáo phân tích hoạt động Chatbot (phiên/tin nhắn theo 5 vai trò, `groundedRatePercent`, `cacheHitRatePercent`, phân bổ tài liệu theo danh mục, 10 câu hỏi gần đây) |
| `POST` | `/api/admin/kb/benchmark` | `Admin` | Chạy bộ kiểm tra chuyên sâu tự động **20 kịch bản** (5 vai trò, viết tắt sâu, đề xuất công ty, chặn RBAC Khách/GV/NTD, Prompt Injection, SmallTalk, Multi-turn, ngoài phạm vi) |
| `GET/POST` | `/api/admin/kb/documents` | `Admin` | Danh sách / thêm tài liệu (nội dung dán trực tiếp) và đánh chỉ mục |
| `POST` | `/api/admin/kb/documents/upload` | `Admin` | Tải tệp PDF/DOCX/MD/TXT (≤ 20 MB) → trích văn bản → đánh chỉ mục |
| `GET/PUT/PATCH/DELETE` | `/api/admin/kb/documents/{id}` | `Admin` | Xem / sửa (tự đánh chỉ mục lại) / bật-tắt `is_active` / xóa |
| `POST` | `/api/admin/kb/reindex` | `Admin` | Đánh chỉ mục lại toàn bộ kho |
| `GET` | `/api/admin/kb/search?q=&role=` | `Admin` | Thử truy xuất như chatbot với một vai trò (kiểm tra phân quyền tài liệu) |

---

### 4. Điểm khớp nối với các thành viên khác

| **Thành viên** | **Giao diện khớp nối với Nhóm trưởng (Blockchain & RAG)** |
|---|---|
| **TV2 (Nền tảng, Auth & Đợt)** | Dùng `CurrentUser` (`user_id`, `role`), `PeriodConfig` |
| **TV3 (Doanh nghiệp & Tuyển dụng)** | RAG Chatbot đọc `JOB_POSTS` công khai (Khách/SV) hoặc theo `company_id` (NTD) |
| **TV4 (Portal, Kho Tệp & AuditLogs)** | Dùng `FileService` (`/api/files`) để lưu chứng nhận & tài liệu `kb_documents`, ghi `AuditLogs` |
| **Nhóm trưởng (Thực tập & Theo dõi)** | RAG Chatbot đọc `INTERNSHIPS`, `WEEKLY_LOGS`, `REPORTS` theo `student_id` / `lecturer_id` |
| **TV5 (Điểm, Thông báo & QA)** | TV5 chốt & khóa điểm (`BR-17`) để mở cấp chứng nhận; TV1 gọi `Notifier` khi `Confirmed` / `Revoked` / `Failed` |

---

### 5. Checklist triển khai cho Thành viên 1

> Cập nhật 16/12/2026.

- [x] **Blockchain — Smart contract:** `InternshipRegistry.sol` nâng lên OpenZeppelin 5.x `AccessControl` (`ISSUER_ROLE`), thêm `verify(recordId, dataHash)`, giữ tương thích ABI cũ (`setIssuer`, `issuers`, `getRecord`). Dự án Hardhat tại `backend/contracts/` với **34/34 test pass** và script deploy (`npm run deploy:amoy`). Xem [README contracts](../../backend/contracts/README.md).
  - [x] **Deploy Polygon Amoy:** đã deploy `InternshipRegistry` tại `0xE0454e4131E3e579e899E355371E3E7578180ef1` (tx `0x3291ebf6c0405ed822029f7a7a56581f3d6abebf8e0c6cc66be53c9c489b8694`, ví `0x67151f22a6a64fC5C0D8d8E18149557b0caE3CB1` có `ISSUER_ROLE`). Cấu hình & khóa ký đã ghi vào `dotnet user-secrets` của `Internship.Api`.
- [x] **Blockchain Backend & UI:** luồng `Queued → Sent → Confirmed`, `Failed → Queued` (kiểm tra `recordId` trên chuỗi trước khi gửi lại), `Revoke & Reissue` (`replaced_by`), trang `/xac-minh` (và `/verify?recordId=`) quét QR + upload file; endpoint và nút `process-queue`; chặn mở khóa điểm khi còn chứng nhận hiệu lực (BR-19); SV tải file / sao chép link chia sẻ chứng nhận. Unit test `BlockchainServiceTests` (**18/18 PASS** — BR-17..BR-21, xác minh 4 kết quả, BR-19, phạm vi tải file).
- [x] **RAG Pipeline hiệu năng cao, Gemini AI & Qdrant Vector DB:** 4 bảng (`kb_documents`, `kb_chunks`, `chat_sessions`, `chat_messages`), **Qdrant v1.13.4 HNSW** (`768d` Gemini `gemini-embedding-001` / fallback `1.024d` `local-hash-v2-1024`), Hybrid Dense + Okapi BM25 + RRF (`k=60`) + Per-Document Diversity Cap (`maxPerDoc=2`) + Lazy SQL Embedding Fetching, Pre-Retrieval Prompt-Injection Guard (`0 ms`), Query Expansion (viết tắt sâu/teencode/không dấu + viết lại câu hỏi đa lượt), Pre-Retrieval Normalized Answer Cache (`1,17 ms`), **Gemini LLM (`gemini-3.5-flash-lite`)** kèm fallback `AnswerComposer` (Extractive), đề xuất công ty đa tín hiệu, seed sẵn **36 tài liệu chuẩn (`104` vector `768d`)** (`26` cốt lõi + `10` tệp Markdown nhúng `KbMarkdown/27..36_*.md`).
- [x] **Chatbot UI & Admin KB:** widget chat (`ChatbotWidget.tsx`) hỗ trợ mở rộng cửa sổ, trích dẫn `[n]` bấm được, Markdown an toàn, nút sao chép/thử lại, gợi ý nối tiếp động, responsive mobile và nhãn model/hiệu năng trực tiếp; trang Giáo vụ (`/app/tri-thuc-chatbot`) giám sát Qdrant/Cache (`/api/admin/kb/stats`), **Báo cáo Analytics (`/api/admin/kb/analytics`)**, **Kiểm tra chuyên sâu 20 kịch bản (`/api/admin/kb/benchmark`)**, thêm/sửa/ẩn/xóa, tải tệp, đánh chỉ mục lại, thử truy xuất theo vai trò.
- [x] **Kiểm thử & Kiểm toán chuyên sâu:** **64/64** unit test backend (`BlockchainServiceTests`: 18, `TextProcessingTests`: 12, `RagChatServiceTests`: 34) pass, **34/34** test Hardhat pass, **20/20** Admin Benchmark pass (`334,47 ms` avg trên Qdrant 768d), **30/30** Live Stress Test qua đủ 5 vai trò + bảo mật + cache (`100%`, `P50 = 1.870,3 ms`, cache hit `0,92–1,17 ms`, `0` HTTP 500), **15/15** Browser E2E (Playwright + Qdrant + Amoy) + **9/9** kiểm toán bảo mật/biên/failover Qdrant pass (0 `pageerror`, 0 `HTTP 5xx`, 0 warning `oxlint` trên các file FE đã sửa).
- [x] **Nghiệm thu §15.9 + §16.4 & Báo cáo hợp nhất:** **11/11 PASS** trên Polygon Amoy + Qdrant HNSW; `20/20` Benchmark & `30/30` Live RAG PASS. Chi tiết xem [Báo cáo Thành viên 1 (Nhóm trưởng)](../bao-cao/BaoCao_ThanhVien1_NhomTruong.md).

---

## Phần B — Phân hệ Thực tập (Đăng ký, Phê duyệt, Phân công) & Theo dõi quá trình

### 1. Phạm vi sở hữu của Thành viên 1 (Nhóm trưởng)

| Hạng mục | Chi tiết |
|---|---|
| **Vai trò** | Phụ trách trọn vẹn **Module Thực tập & Theo dõi quá trình** (từ tiếp nhận đăng ký 3 nguồn → phê duyệt & phân công GVHD/GVPB/Mentor → theo dõi đề cương, nhật ký tuần, lịch hẹn, cảnh báo chậm tiến độ, xử lý đổi/hủy nơi thực tập → nộp báo cáo cuối & đánh giá doanh nghiệp) |
| **Bảng CSDL sở hữu** | `Internships` (`INTERNSHIPS`), `WeeklyLogs` (`WEEKLY_LOGS`), `Reports` (`ReportSubmission` / `REPORTS`), `ChangeRequests` (`change_requests`), `Meetings` (`appointments` trong BA v1.3), `CompanyFeedbacks` |
| **Thành phần Backend** | `InternshipService`, `TrackingService`, `ScoringCalculator` (`GetWeeklyLogDeadlineUtc`, `MeetsMinimumLogPercentage`), `InternshipEntities.cs`, `ChangeRequest` (`SystemEntities.cs`), `InternshipEnums.cs`, `Endpoints.cs` (`MapInternships`, `MapTracking`, `auto-assign` và `unregistered` trong `MapPeriods`) |
| **Màn hình Frontend** | **Sinh viên:** `/app/dang-ky` (`InternshipRegisterPage`), `/app/nhat-ky` (`WeeklyLogPage`), `/app/bao-cao` (`ReportsPage`)<br>**Giảng viên:** `/app/sinh-vien` (`LecturerStudentsPage`), `/app/sinh-vien/:id` (`LecturerStudentDetailPage`), `/app/de-cuong` (`OutlineReviewsPage`), `/app/duyet-nhat-ky` (`LogReviewsPage`), `/app/lich-hen` (`LecturerAppointmentsPage`)<br>**Doanh nghiệp:** `/app/thuc-tap-sinh` (`EmployerInternsPage`)<br>**Giáo vụ:** `/app/duyet-dang-ky` (`AdminRegistrationsPage`), `/app/phan-cong` (`AdminAssignmentPage`), `/app/yeu-cau` (`AdminRequestsPage`) |

---

### 2. Nghiệp vụ cốt lõi & Quy tắc nghiệp vụ (Business Rules)

#### 2.1 Quy tắc nghiệp vụ áp dụng cho Thành viên 1 (Nhóm trưởng)

| Mã | Quy tắc nghiệp vụ | Cơ chế thực thi trong mã nguồn |
|---|---|---|
| `BR-01` | Mỗi sinh viên chỉ có tối đa **1 đăng ký hiệu lực** trong 1 đợt (`Status != Rejected && Status != Cancelled`); mỗi đợt gắn 1 loại `Ttcs` hoặc `Tttn`. | `InternshipService.SaveAsync` và `ApplicationService.AcceptOfferAsync` kiểm tra trùng theo `(StudentId, PeriodId)` trước khi lưu. |
| `BR-02` | Phải đạt điều kiện tín chỉ (`TTCS >= 70 TC`, `TTTN >= 110 TC`) mới được đăng ký; ngoại lệ do **Giáo vụ** cấp và bắt buộc ghi lý do. | `InternshipService.SaveAsync` chặn khi gửi nếu không đạt `PeriodService.CheckEligibilityAsync`; `ApproveAsync` cho phép truyền `ExceptionReason` và ghi `AuditLog("EligibilityException")`. |
| `BR-03` | `TTTN` yêu cầu đã đạt `TTCS` (có thể bật/tắt qua `PeriodConfig.RequirePassedTtcs`). Hỗ trợ 3 nguồn: `SystemOffer`, `SelfFound`, `FacultyAssigned`. | `SaveAsync` từ chối nếu client gửi thủ công `Source == SystemOffer` (nguồn này chỉ sinh tự động qua `AcceptOfferAsync`). |
| `BR-09` | Giới hạn số sinh viên hướng dẫn của mỗi GVHD trong 1 đợt (BA quy chuẩn `MaxStudentsPerLecturer = 15`). | `InternshipService.AssignAsync` & `AutoAssignAsync` lấy `Math.Min(lecturer.MaxStudents, period.GetConfig().MaxStudentsPerLecturer)` và kiểm tra số hồ sơ hiệu lực hiện tại. |
| `BR-10` | Giảng viên phản biện (**GVPB**) bắt buộc phải khác Giảng viên hướng dẫn (**GVHD**). | `InternshipService.AssignAsync` kiểm tra `reviewerId == lecturerId` → ném `BadRequestException("GVPB phải khác GVHD (BR-10)")`. |
| `BR-11` | Hạn nộp nhật ký tuần là **23:59:59 Chủ nhật hằng tuần** (giờ Việt Nam UTC+7). Nhật ký nộp sau hạn vẫn được nhận nhưng gắn cờ `IsLate = true` (`Status = Late`). | `ScoringCalculator.GetWeeklyLogDeadlineUtc` tính hạn theo tuần lịch giao khoảng thực tập; `TrackingService.SubmitLogAsync` khóa sửa khi `Status == Approved`, và tự xóa `LecturerReviewedAt`/`LecturerComment` khi SV nộp lại bản `NeedsRevision`. |
| `BR-12`, `BR-23` | Phải nộp **>= 80%** số tuần nhật ký (tính trên số tuần phân biệt `WeekNo`, bao gồm cả nhật ký `Late`; làm tròn lên `MinLogPercent = 80`) và được duyệt **Đề cương** (nếu `RequireProposal = true`) mới được nộp **Báo cáo cuối** trước `Period.ReportDeadline`. | `TrackingService.SubmitReportAsync` gọi `ScoringCalculator.MeetsMinimumLogPercentage` và kiểm tra `Reports` có `Proposal` ở trạng thái `Approved` trước khi tạo `FinalReport`. |
| `BR-13` | Chỉ được xin đổi nơi thực tập (`ChangeCompany`) trong **2 tuần đầu** (`ChangeCompanyWindowWeeks = 2`) kể từ `StartDate`; bắt buộc qua duyệt 2 cấp (**GVHD duyệt trước → Giáo vụ duyệt**) và giữ nguyên nhật ký cũ. Trường hợp bất khả kháng DN ngừng tiếp nhận sau tuần 2 do Giáo vụ xử lý trực tiếp. | `InternshipService.CreateChangeRequestAsync` kiểm tra cửa sổ thời gian và chặn trùng yêu cầu `Pending`; `DecideChangeRequestAsync` ép trình tự `Pending → LecturerApproved → Approved` (nếu có GVHD) rồi gọi `ApplyChangeAsync`. |
| `BR-16` | Không xóa cứng dữ liệu đăng ký, nhật ký, báo cáo, điểm; mọi thao tác dừng/từ chối chỉ chuyển trạng thái và lưu lý do. | Sử dụng `CancelAsync` (`Status = Cancelled`, `CancellationReason`), `RejectAsync` (`Status = Rejected`, `ReviewNote`) và `AuditLog`. |
| `BR-22` | Hoàn lại chỉ tiêu tin tuyển dụng (`JobPost.AcceptedCount--`, chuyển `QuotaReached → Open` nếu còn hạn) khi đăng ký từ nguồn `SystemOffer` bị hủy/từ chối hoặc đổi sang đơn vị khác. | `InternshipService.ReleaseJobQuotaIfOfferAsync` áp dụng đồng bộ ở `RejectAsync`, `CancelAsync` và `ApplyChangeAsync` (`ChangeCompany`); chỉ mở lại `JobPostStatus.Open` khi `post.Deadline >= now` (ngược lại chuyển `Expired`). |
| `BR-24` | Cảnh báo chậm tiến độ khi SV đang `Active` có **>= 2 tuần quá hạn** chưa nộp nhật ký (không cần liên tiếp). | `TrackingService.LaggingAsync` (`GET /api/lagging-students`) đếm số tuần có `GetWeeklyLogDeadlineUtc < now` trừ số tuần đã nộp. |
| `BR-26` | Trần GVPB tối đa `15` SV mỗi đợt (`MaxReviewStudents = 15`, cấu hình theo đợt). Hỗ trợ phân công tự động GVHD theo chuyên ngành. | `AssignAsync` kiểm tra `PeriodConfig.MaxReviewStudents = 15` (`409 Conflict` khi vượt trần); `AutoAssignAsync` ưu tiên GV khớp `Specialization` với `Student.Major`, ít SV nhất và tự loại trừ `ReviewerId` (`BR-10`). |

#### 2.2 Ràng buộc dữ liệu Form đăng ký thực tập & Tệp đính kèm

| Trường / Tài liệu | Bắt buộc | Quy tắc kiểm tra (`InternshipService.Validate` & BA §4.4, §12) |
|---|---|---|
| Đợt thực tập (`PeriodId`) | Có | Đợt phải đang `Open` và `now` nằm trong `[RegisterStart, RegisterEnd]`; tự động gắn `Ttcs` hoặc `Tttn`. |
| Tên doanh nghiệp, Mã số thuế | Có (với `SelfFound`) | MST gồm đúng **10 hoặc 13 chữ số** (`^\d{10}(\d{3})?$`); nếu chọn DN đã xác thực trên hệ thống thì ánh xạ `CompanyId`. Với `FacultyAssigned`, chưa cần nhập nơi thực tập. |
| Địa chỉ thực tập (`WorkAddress`) | Có (trừ `FacultyAssigned`) | Bắt buộc nhập, độ dài tối đa **255 ký tự**. |
| Mentor (họ tên, email, SĐT) | Có (trừ `FacultyAssigned`) | Email đúng định dạng và **phải khác email sinh viên**. |
| Ngày bắt đầu, kết thúc | Có | Phải nằm trong khung `[Period.StartDate, Period.EndDate]` và tổng số tuần nằm trong `[MinDurationWeeks, MaxDurationWeeks]` (`6–8` tuần cho TTCS, `10–15` tuần cho TTTN). |
| Giấy tiếp nhận (`AcceptanceLetterUrl`) | Có (với `SelfFound`) | Định dạng `PDF/JPG/PNG`, dung lượng `<= 5 MB` (qua `FileService`). |
| Nhật ký tuần & minh chứng | Tùy chọn đính kèm | Định dạng `PDF/DOCX/JPG/JPEG/PNG` qua `FileService` (`category = "log"`, giới hạn `<= 5 MB`). |
| Đề cương (`Proposal`) | Bắt buộc với `TTTN` | Định dạng `PDF/DOCX`, `<= 20 MB`, lưu phiên bản (`Version`) và `FileSha256`. |
| Báo cáo cuối (`FinalReport`) | Có | Định dạng `PDF/DOCX`, `<= 20 MB`, lưu phiên bản (`Version`) và `FileSha256`; tự khóa sửa sau `Period.ReportDeadline`. |

---

### 3. Danh mục chức năng & Use Case của Thành viên 1 (Nhóm trưởng)

#### 3.1 Ma trận chức năng theo 4 vai trò

| Vai trò | Mã chức năng | Tên chức năng | Mô tả nghiệp vụ |
|---|---|---|---|
| **Sinh viên** | `SV-07`, `SV-08` | Khai báo nơi tự liên hệ & Theo dõi đăng ký | Khai báo DN, MST, địa chỉ, mentor, tải giấy tiếp nhận; xem trạng thái, lý do cần bổ sung/từ chối và thông tin GVHD/GVPB. |
| **Sinh viên** | `SV-16`, `SV-17` | Lưu nháp / Gửi đăng ký & Đề nghị Khoa phân công | Lưu bản `Draft`, chỉnh sửa khi ở `Draft` hoặc `NeedsRevision`, hoặc gửi đề nghị Khoa sắp xếp đơn vị thực tập. |
| **Sinh viên** | `SV-09` | Nộp đề cương thực tập (TTTN) | Tải lên đề cương theo phiên bản (`v1, v2...`), nhận góp ý và nộp lại khi `NeedsRevision` cho tới khi được `Approved`. |
| **Sinh viên** | `SV-10` | Nộp nhật ký tuần | Ghi công việc đã làm, kết quả, khó khăn, kế hoạch tuần sau và tệp minh chứng theo từng tuần (`1..TotalWeeks`); sửa lại nếu GV yêu cầu bổ sung. |
| **Sinh viên** | `SV-11` | Nộp báo cáo cuối | Chỉ mở khi đạt `>= 80%` nhật ký và đề cương đã duyệt (với TTTN); quản lý lịch sử phiên bản và mã băm SHA-256. |
| **Sinh viên** | `SV-13`, `SV-14` | Xin đổi/hủy nơi thực tập & Đánh giá DN | Gửi yêu cầu đổi nơi trong 2 tuần đầu hoặc xin hủy kèm lý do (`BR-13`); đánh giá doanh nghiệp `1–5` sao sau khi kết thúc (`Grading`/`Passed`/`Failed`). |
| **Giảng viên** | `GV-02`, `GV-03` | Danh sách & Chi tiết hồ sơ SV phụ trách | Xem danh sách SV được phân công (hướng dẫn hoặc phản biện), nơi thực tập, mentor, lịch sử nhật ký, báo cáo và xử lý yêu cầu đổi/hủy cấp 1. |
| **Giảng viên** | `GV-04` | Duyệt đề cương & Nhận xét báo cáo | Duyệt (`Approved`) hoặc yêu cầu chỉnh sửa (`NeedsRevision`, bắt buộc ghi góp ý) đối với đề cương và báo cáo cuối. |
| **Giảng viên** | `GV-05` | Theo dõi & Nhận xét nhật ký tuần | Xem hàng đợi nhật ký chờ duyệt (`/api/logs/pending`), đối chiếu xác nhận của Mentor, chấm `Đạt` (`Approved`) hoặc `Cần bổ sung` (`NeedsRevision`). |
| **Giảng viên** | `GV-06`, `GV-07` | Cảnh báo chậm tiến độ & Lịch hẹn gặp | Xem danh sách SV thiếu `>= 2` nhật ký quá hạn (`BR-24`); tạo/cập nhật lịch hẹn và lưu biên bản gặp (`Meetings`). |
| **Doanh nghiệp** | `NTD-08` | Quản lý thực tập sinh đang tiếp nhận | Xem danh sách SV thực tập tại DN (trừ `Draft`) và gán tài khoản thành viên DN làm Mentor phụ trách (`AssignMentorAsync`). |
| **Doanh nghiệp** | `NTD-09` | Mentor xác nhận nhật ký tuần | Đánh dấu `MentorConfirmed` (xác nhận chuyên cần, khối lượng công việc thực tế) và ghi `MentorNote` để GVHD tham chiếu. |
| **Giáo vụ Khoa** | `AD-04` | Duyệt đăng ký thực tập | Duyệt đơn lẻ / hàng loạt (`approve-batch`), yêu cầu bổ sung, từ chối kèm lý do, hoặc duyệt ngoại lệ `BR-02` kèm `ExceptionReason`; xem DS SV chưa đăng ký. |
| **Giáo vụ Khoa** | `AD-05` | Phân công GVHD & GVPB | Phân công thủ công GVHD/GVPB (`BR-09`, `BR-10`) hoặc chạy tự chia đều theo chuyên ngành (`AutoAssignAsync`). |
| **Giáo vụ Khoa** | `AD-06` | Xử lý yêu cầu đổi/hủy & Hủy hồ sơ | Duyệt cấp 2 yêu cầu đổi nơi (sau khi GVHD đã duyệt) hoặc hủy hồ sơ, hoàn chỉ tiêu `BR-22` và lưu toàn bộ vào `AuditLog`. |

#### 3.2 Tóm tắt các Use Case đặc tả

- **`UC-SV-01` — Đăng ký thực tập (Tự liên hệ / Đề nghị Khoa phân công):** Chọn đợt → kiểm tra điều kiện tín chỉ & `BR-01` → lưu nháp hoặc gửi (`Pending`); nếu từ nguồn `SystemOffer` thì tự tạo `Pending` ngay khi SV chấp nhận Offer ở TV3.
- **`UC-SV-03` — Nộp nhật ký tuần:** Khi hồ sơ `Active`, SV chọn tuần đã mở (`weekStart <= now`), nhập công việc & kết quả → hệ thống đối chiếu `GetWeeklyLogDeadlineUtc` gắn `Submitted` hoặc `Late`, gửi thông báo cho GVHD; không cho sửa nếu đã `Approved`.
- **`UC-SV-04` — Nộp báo cáo cuối:** Kiểm tra `now <= ReportDeadline`, đủ `>= MinLogPercent` nhật ký (`BR-12`/`BR-23`) và đề cương đã `Approved` (nếu `RequireProposal`) → tăng `Version` và thông báo GVHD.
- **`UC-GV-01` & `UC-GV-02` — Duyệt đề cương & Nhận xét nhật ký:** GVHD mở tài liệu/nhật ký → duyệt Đạt hoặc trả về `NeedsRevision` (bắt buộc nhập góp ý) → hệ thống thông báo cho SV và cập nhật cảnh báo `BR-24`.
- **`UC-CR-01` — Yêu cầu đổi/hủy nơi thực tập (`BR-13`):** SV gửi yêu cầu khi hồ sơ đang `Approved`/`Active` (đổi nơi chỉ trong 2 tuần đầu) → GVHD duyệt cấp 1 (`LecturerApproved`) → Giáo vụ xử lý cấp 2 (`Approved`/`Rejected`), giữ nguyên nhật ký cũ nếu đổi nơi hoặc gọi `CancelAsync` nếu hủy.

---

### 4. Sơ đồ quy trình & Vòng đời trạng thái

#### 4.1 Luồng đăng ký thực tập 3 nguồn & phân công

```mermaid
flowchart TD
    A["Sinh viên chọn đợt thực tập"] --> B{"Đủ điều kiện BR-01 và BR-02?"}
    B -- "Không đủ" --> C["Hiển thị lý do và chặn gửi"]
    B -- "Đủ hoặc có ngoại lệ" --> D{"Nguồn nơi thực tập"}
    D -- "Xác nhận Offer hệ thống" --> E["Tự tạo hồ sơ Pending từ Offer"]
    D -- "Tự liên hệ DN" --> F["Nhập DN, MST, mentor, ngày và giấy tiếp nhận"]
    D -- "Đề nghị Khoa phân công" --> G["Gửi yêu cầu Khoa sắp xếp đơn vị"]
    F --> H["Lưu Draft hoặc Gửi Pending"]
    G --> H
    E --> I{"Giáo vụ xét duyệt"}
    H --> I
    I -- "Yêu cầu bổ sung" --> F
    I -- "Từ chối" --> J["Kết thúc Rejected - SV đăng ký lại nếu còn hạn"]
    I -- "Duyệt Approved" --> K["Phân công GVHD và GVPB theo BR-09, BR-10"]
```

> **Tóm tắt quy trình (Text fallback):** Sinh viên chọn đợt thực tập và kiểm tra điều kiện tín chỉ/tiên quyết (`BR-01`, `BR-02`). Có 3 luồng đầu vào: (1) xác nhận Offer từ sàn tuyển dụng tự sinh hồ sơ `Pending`; (2) tự liên hệ nhập đủ thông tin DN, MST, mentor và giấy tiếp nhận rồi gửi `Pending`; hoặc (3) đề nghị Khoa phân công. Giáo vụ xem xét duyệt (`Approved`), trả về sửa (`NeedsRevision`), hoặc từ chối (`Rejected`), sau đó phân công GVHD (và GVPB cho TTTN) bảo đảm giới hạn tải (`BR-09`) và tách biệt vai trò (`BR-10`).

#### 4.2 Vòng đời trạng thái `INTERNSHIPS.status`

```mermaid
stateDiagram-v2
    state "Nháp (Draft)" as Draft
    state "Chờ duyệt (Pending)" as Pending
    state "Cần bổ sung (NeedsRevision)" as NeedsRevision
    state "Đã duyệt (Approved)" as Approved
    state "Đang thực tập (Active)" as Active
    state "Chờ đánh giá (Grading)" as Grading
    state "Hoàn thành (Passed)" as Passed
    state "Không đạt (Failed)" as Failed
    state "Từ chối (Rejected)" as Rejected
    state "Đã hủy (Cancelled)" as Cancelled

    [*] --> Draft: SV lưu nháp
    [*] --> Pending: SV gửi đăng ký hoặc xác nhận Offer
    Draft --> Pending: SV gửi duyệt
    Pending --> NeedsRevision: Giáo vụ yêu cầu bổ sung
    NeedsRevision --> Pending: SV chỉnh sửa và gửi lại
    Pending --> Rejected: Giáo vụ từ chối
    Pending --> Approved: Giáo vụ phê duyệt
    Approved --> Active: Đến StartDate và đã có GVHD
    Approved --> Cancelled: Giáo vụ hủy hoặc duyệt đơn hủy
    Active --> Cancelled: Hủy / dừng thực tập giữa chừng
    Active --> Grading: Qua hạn nộp báo cáo (ReportDeadline)
    Grading --> Passed: TV5 công bố điểm đạt
    Grading --> Failed: TV5 công bố điểm không đạt
    Passed --> [*]
    Failed --> [*]
    Rejected --> [*]
    Cancelled --> [*]
```

> **Tóm tắt trạng thái (Text fallback):** Hồ sơ bắt đầu từ `Draft` (lưu nháp) hoặc `Pending` (khi SV gửi đăng ký tự liên hệ/đề nghị Khoa phân công hoặc xác nhận Offer). Giáo vụ có thể chuyển sang `NeedsRevision` (SV sửa lại), `Rejected` (từ chối), hoặc `Approved` (đã duyệt). Khi đến ngày `StartDate` và đã có `LecturerId`, `RefreshStatusesAsync` tự chuyển `Approved → Active`; khi quá `Period.ReportDeadline`, tự chuyển `Active → Grading` để TV5 chấm và chốt kết quả `Passed`/`Failed`. Bất kỳ hồ sơ `Approved`/`Active` bị hủy hợp lệ đều chuyển `Cancelled`. *(Lưu ý: BA v1.3 vẽ thêm nút trung gian `WaitingAssignment`; trong mã nguồn thực tế, đề nghị Khoa phân công dùng chung `Status = Pending` kết hợp `Source = FacultyAssigned`).*

#### 4.3 Luồng theo dõi quá trình & xử lý đổi nơi thực tập

```mermaid
sequenceDiagram
    actor SV as Sinh viên
    actor MN as Mentor DN
    actor GV as Giảng viên (GVHD)
    actor KH as Giáo vụ Khoa
    participant API as Backend API (Tracking & Internship)

    SV->>API: POST /api/reports (Proposal - TTTN)
    API-->>GV: Thông báo đề cương mới
    GV->>API: POST /api/reports/{id}/review (Approved / NeedsRevision)
    API-->>SV: Kết quả duyệt đề cương

    loop Hằng tuần (tuần 1..TotalWeeks)
        SV->>API: POST /api/internships/{id}/logs (TasksDone, Results, Attachment)
        API->>API: Đối chiếu hạn 23:59 Chủ nhật (BR-11) -> Submitted / Late
        MN->>API: POST /api/logs/{id}/mentor-confirm (Confirmed, Note)
        GV->>API: POST /api/logs/{id}/review (Approved / NeedsRevision)
        API-->>SV: Trạng thái & nhận xét nhật ký
    end

    GV->>API: GET /api/lagging-students
    API-->>GV: Cảnh báo SV thiếu >= 2 nhật ký quá hạn (BR-24)

    opt Xin đổi nơi trong 2 tuần đầu (BR-13)
        SV->>API: POST /api/internships/{id}/change-requests
        GV->>API: POST /api/change-requests/{id}/decision (Cấp 1: LecturerApproved)
        KH->>API: POST /api/change-requests/{id}/decision (Cấp 2: Approved -> giữ nhật ký cũ)
    end

    SV->>API: POST /api/reports (FinalReport - kiểm tra >= 80% log & đề cương đã duyệt)
    API-->>GV: Thông báo báo cáo cuối sẵn sàng
    SV->>API: POST /api/internships/{id}/feedback (Rating 1..5 sao)
```

> **Tóm tắt luồng theo dõi (Text fallback):** Trong giai đoạn thực tập, SV TTTN nộp đề cương để GVHD duyệt trước; hằng tuần SV nộp nhật ký (tự đánh dấu `Late` nếu quá 23:59 Chủ nhật), Mentor DN xác nhận thực tế làm việc và GVHD duyệt `Approved` hoặc yêu cầu bổ sung. Hệ thống tổng hợp danh sách chậm tiến độ khi thiếu từ 2 tuần quá hạn (`BR-24`). Nếu phát sinh đổi nơi trong 2 tuần đầu (`BR-13`), yêu cầu đi qua 2 bước phê duyệt GVHD → Giáo vụ. Cuối kỳ, khi đạt `>= 80%` nhật ký và đã duyệt đề cương (nếu yêu cầu), SV nộp báo cáo cuối để chuyển sang bước chấm điểm của TV5 và có thể gửi đánh giá 1–5 sao cho doanh nghiệp.

---

### 5. Mô hình dữ liệu & Ràng buộc CSDL

#### 5.1 Sơ đồ quan hệ thực thể (ERD) phạm vi Thành viên 1 (Nhóm trưởng)

```mermaid
erDiagram
    PERIODS ||--o{ INTERNSHIPS : "gom dot"
    STUDENTS ||--o{ INTERNSHIPS : "dang ky"
    LECTURERS ||--o{ INTERNSHIPS : "huong dan / phan bien"
    COMPANIES ||--o{ INTERNSHIPS : "tiep nhan"
    APPLICATIONS ||--o| INTERNSHIPS : "tu offer"

    INTERNSHIPS ||--o{ WEEKLY_LOGS : "co nhat ky"
    INTERNSHIPS ||--o{ REPORTS : "co de cuong va bao cao"
    INTERNSHIPS ||--o{ CHANGE_REQUESTS : "co yeu cau doi huy"
    INTERNSHIPS ||--o{ MEETINGS : "co lich hen"
    INTERNSHIPS ||--o| COMPANY_FEEDBACKS : "co danh gia DN"

    INTERNSHIPS {
        uuid Id PK
        uuid PeriodId FK
        uuid StudentId FK
        uuid CompanyId FK
        uuid ApplicationId FK
        uuid LecturerId FK
        uuid ReviewerId FK
        uuid MentorUserId
        string Source
        string Status
        string CompanyName
        string CompanyTaxCode
        datetime StartDate
        datetime EndDate
    }
    WEEKLY_LOGS {
        uuid Id PK
        uuid InternshipId FK
        int WeekNo
        string Status
        bool IsLate
        bool MentorConfirmed
        datetime SubmittedAt
    }
    REPORTS {
        uuid Id PK
        uuid InternshipId FK
        string Type
        int Version
        string Status
        string FileSha256
        bool IsLocked
    }
    CHANGE_REQUESTS {
        uuid Id PK
        uuid InternshipId FK
        uuid RequestedByUserId
        string Type
        string Status
        string PayloadJson
    }
    MEETINGS {
        uuid Id PK
        uuid InternshipId FK
        uuid LecturerId
        datetime ScheduledAt
        string LocationOrLink
        string Agenda
    }
    COMPANY_FEEDBACKS {
        uuid Id PK
        uuid InternshipId FK
        uuid StudentId
        uuid CompanyId
        int Rating
    }
```

> **Tóm tắt mô hình dữ liệu (Text fallback):** Trung tâm là bảng `Internships` liên kết tới `Periods`, `Students`, `Lecturers` (`LecturerId` và `ReviewerId`), `Companies` và `Applications` (nếu tạo từ Offer). Từ `Internships` mở ra 5 bảng con nghiệp vụ do TV1 (Nhóm trưởng) quản lý: `WeeklyLogs` (`1-N`), `Reports` (`1-N` theo `Proposal`/`FinalReport` và `Version`), `ChangeRequests` (`1-N`), `Meetings` (`1-N`) và `CompanyFeedbacks` (`1-0..1`).

#### 5.2 Chi tiết các bảng sở hữu (`InternshipEntities.cs` & `SystemEntities.cs`)

| Bảng CSDL | Cột chính & kiểu nghiệp vụ | Ràng buộc & Ghi chú |
|---|---|---|
| `Internships` | `Id`, `PeriodId`, `StudentId`, `CompanyId?`, `ApplicationId?`, `LecturerId?`, `ReviewerId?`, `MentorUserId?`, `Source` (`SystemOffer` / `SelfFound` / `FacultyAssigned`), `Status` (`Draft` / `Pending` / `NeedsRevision` / `Approved` / `Active` / `Grading` / `Passed` / `Failed` / `Rejected` / `Cancelled`), `CompanyName`, `CompanyTaxCode?`, `WorkAddress`, `PositionTitle`, `MentorName`, `MentorEmail`, `MentorPhone?`, `AcceptanceLetterUrl?`, `StartDate`, `EndDate`, `ReviewNote?`, `EligibilityExceptionReason?`, `CancellationReason?`, các trường điểm `CompanyScore`, `ProcessScore`, `ReportScore`, `ReviewerScore`, `FinalScore`, `IsScorePublished`, `ScorePublishedAt?`, `IsScoreLocked` | `TotalWeeks = Math.Max(1, Ceiling((EndDate - StartDate) / 7))`. Các trường điểm do TV5 ghi, TV1 (Nhóm trưởng) đọc/mask theo vai trò qua `InternshipService.Mask`. |
| `WeeklyLogs` | `Id`, `InternshipId (FK)`, `WeekNo`, `TasksDone`, `Results`, `Difficulties?`, `NextWeekPlan?`, `AttachmentUrl?`, `SubmittedAt`, `IsLate`, `Status` (`Submitted` / `Late` / `Approved` / `NeedsRevision`), `MentorConfirmed`, `MentorConfirmedAt?`, `MentorNote?`, `LecturerComment?`, `LecturerReviewedAt?` | Mỗi `(InternshipId, WeekNo)` chỉ có 1 bản ghi; không cho phép sửa sau khi `Status == Approved`. |
| `Reports` (`ReportSubmission`) | `Id`, `InternshipId (FK)`, `Type` (`Proposal` / `FinalReport`), `FileUrl`, `FileName`, `FileSizeBytes`, `FileSha256`, `Version`, `Status` (`Submitted` / `Approved` / `NeedsRevision` / `Locked`), `Feedback?`, `ReviewedByUserId?`, `ReviewedAt?`, `IsLocked` | Quản lý tăng dần `Version` theo từng `Type`; khóa nộp mới `Proposal` khi đã `Approved`/`Locked`, khóa nộp `FinalReport` hoặc `ReviewReportAsync` khi `IsLocked`/`Locked`, và công nhận đề cương `Approved`/`Locked` khi xét `BR-12`. |
| `ChangeRequests` | `Id`, `InternshipId (FK)`, `RequestedByUserId`, `Type` (`ChangeCompany` / `CancelInternship`), `Reason`, `PayloadJson?`, `Status` (`Pending` / `LecturerApproved` / `Approved` / `Rejected`), `LecturerApprovedByUserId?`, `LecturerApprovedAt?`, `LecturerNote?`, `AdminProcessedByUserId?`, `AdminProcessedAt?`, `AdminNote?` | `PayloadJson` lưu dạng camelCase `NewCompanyName`, `NewCompanyTaxCode`, `NewAddress` (đọc case-insensitive). Mỗi hồ sơ chỉ có tối đa 1 yêu cầu đang mở (`Pending` hoặc `LecturerApproved`) tại một thời điểm. |
| `Meetings` | `Id`, `InternshipId (FK)`, `LecturerId`, `ScheduledAt`, `LocationOrLink`, `Agenda`, `Minutes?` | Lưu lịch hẹn trao đổi giữa GVHD và SV; GVHD tạo lịch, GVHD hoặc Giáo vụ có thể cập nhật biên bản `Minutes`. |
| `CompanyFeedbacks` | `Id`, `InternshipId (FK)`, `StudentId`, `CompanyId`, `Rating` (`1..5`), `Comment?` | Mỗi hồ sơ chỉ được đánh giá 1 lần sau khi kết thúc (`Grading` / `Passed` / `Failed`) và phải có `CompanyId`. |

> **Đối chiếu giữa BA v1.3 và mã nguồn thực tế:**
> 1. Bảng `appointments` trong BA §10 được đặt tên là `Meetings` trong EF Core (`DbSet<Meeting> Meetings`) và API `/api/meetings`, `/api/internships/{id}/meetings`.
> 2. Bảng `REPORTS` trong BA §10 được ánh xạ bởi entity `ReportSubmission` (`DbSet<ReportSubmission> Reports`), còn bảng `CompanyFeedbacks` được bổ sung để hiện thực hóa chức năng `SV-14`.
> 3. Trạng thái `WaitingAssignment` trong sơ đồ §9.1 của BA v1.3 được hiện thực hóa bằng cặp `Source = FacultyAssigned` và `Status = Pending` trong `InternshipService.SaveAsync`, giúp Giáo vụ lọc và phân công trên cùng hàng đợi duyệt đăng ký.
> 4. `BR-22`, `BR-26` & `BR-13` đã được đồng bộ đầy đủ theo TDD: `InternshipService.ReleaseJobQuotaIfOfferAsync` hoàn chỉ tiêu ở cả `RejectAsync` và `CancelAsync` (chỉ mở lại `Open` khi tin chưa quá `Deadline`, ngược lại chuyển `Expired`); `AssignAsync` kiểm tra trần GVPB `PeriodConfig.MaxReviewStudents = 15`; `CreateChangeRequestAsync`/`ApplyChangeAsync` chuẩn hóa camelCase và hỗ trợ đọc không phân biệt hoa thường cùng 2 cấp duyệt GVHD → Giáo vụ trên Frontend.

---

### 6. Danh sách API Endpoints của Thành viên 1 (Nhóm trưởng) (đã triển khai)

#### 6.1 Nhóm Đăng ký, Phân công & Yêu cầu Đổi/Hủy (`Endpoints.cs`)

| Method | Endpoint | Quyền (`RBAC`) | Service Method & Mô tả |
|---|---|---|---|
| `GET` | `/api/internships` | Đăng nhập | `ListAsync` — Danh sách hồ sơ thực tập lọc theo vai trò (`SV` của mình, `GV` được phân công, `NTD` thuộc DN trừ `Draft`, `Admin` toàn bộ) và bộ lọc `periodId`, `status`, `lecturerId`, `q`. |
| `GET` | `/api/internships/{id}` | Chủ sở hữu / `Admin` / `GV` / `NTD` liên quan | `GetAsync` — Chi tiết hồ sơ kèm `RefreshStatusesAsync` và masking điểm theo vai trò. |
| `POST` | `/api/internships` | `Student` | `SaveAsync(null, ...)` — Tạo nháp hoặc gửi đăng ký (`SelfFound` / `FacultyAssigned`). |
| `PUT` | `/api/internships/{id}` | `Student` | `SaveAsync(id, ...)` — Cập nhật và gửi lại hồ sơ đang ở `Draft` hoặc `NeedsRevision`. |
| `POST` | `/api/internships/{id}/mentor/{mentorId}` | `CompanyMember` | `AssignMentorAsync` — DN gán thành viên thuộc DN mình làm Mentor phụ trách hồ sơ. |
| `POST` | `/api/internships/{id}/approve` | `Admin` | `ApproveAsync` — Giáo vụ duyệt đăng ký đơn lẻ (hỗ trợ `exceptionReason` theo `BR-02`). |
| `POST` | `/api/internships/approve-batch` | `Admin` | `ApproveBatchAsync` — Giáo vụ duyệt hàng loạt danh sách ID đăng ký. |
| `POST` | `/api/internships/{id}/reject` | `Admin` | `RejectAsync(..., needsRevision: false)` — Từ chối đăng ký kèm lý do bắt buộc. |
| `POST` | `/api/internships/{id}/request-revision` | `Admin` | `RejectAsync(..., needsRevision: true)` — Trả hồ sơ về `NeedsRevision` kèm ghi chú sửa. |
| `POST` | `/api/internships/{id}/assign` | `Admin` | `AssignAsync` — Phân công `LecturerId` và `ReviewerId` (`BR-09`, `BR-10`, `BR-26`), tự kích hoạt `Active` nếu đã đến `StartDate`. |
| `POST` | `/api/internships/{id}/assign-company` | `Admin` | `AssignCompanyAsync` — Giáo vụ gán doanh nghiệp đã xác thực (`VerifyStatus == Verified`) cho hồ sơ đề nghị Khoa phân công. |
| `POST` | `/api/internships/{id}/cancel` | `Admin` | `CancelAsync` — Hủy hồ sơ kèm lý do, hoàn chỉ tiêu tuyển dụng `BR-22` nếu từ Offer. |
| `POST` | `/api/periods/{id}/auto-assign` | `Admin` | `AutoAssignAsync` — Tự động phân công GVHD cho các hồ sơ chưa có GVHD theo chuyên ngành và tải nhỏ nhất. |
| `GET` | `/api/periods/{id}/unregistered` | `Admin` | `UnregisteredAsync` — Liệt kê sinh viên chưa có đăng ký hiệu lực trong đợt để Khoa xử lý ngoại lệ. |
| `POST` | `/api/internships/{id}/change-requests` | `Student` | `CreateChangeRequestAsync` — Gửi yêu cầu đổi nơi (`BR-13`, trong 2 tuần đầu) hoặc hủy thực tập. |
| `GET` | `/api/change-requests` | `Student`, `Lecturer`, `Admin` | `ListChangeRequestsAsync` — Danh sách yêu cầu đổi/hủy (`SV` của mình, `GV` SV mình HD, `Admin` tất cả; chặn `CompanyMember` trả `403 Forbidden`). |
| `POST` | `/api/change-requests/{id}/decision` | `Lecturer`, `Admin` | `DecideChangeRequestAsync` — Phê duyệt/từ chối 2 cấp: GVHD duyệt (`LecturerApproved`) → Giáo vụ chốt (`Approved`) và áp dụng thay đổi. |

#### 6.2 Nhóm Theo dõi quá trình (`Endpoints.cs`)

| Method | Endpoint | Quyền (`RBAC`) | Service Method & Mô tả |
|---|---|---|---|
| `GET` | `/api/internships/{id}/logs` | Theo `AuthorizeReadAsync` | `ListLogsAsync` — Danh sách nhật ký tuần của 1 hồ sơ kèm `Deadline` theo `UTC+7`. |
| `POST` | `/api/internships/{id}/logs` | `Student` | `SubmitLogAsync` — Nộp/nộp lại nhật ký tuần (`Active`, kiểm tra `WeekNo`, tự gắn `IsLate` theo `BR-11`). |
| `GET` | `/api/logs/pending` | `Lecturer` | `PendingLogsForLecturerAsync` — Danh sách nhật ký chưa nhận xét (`LecturerReviewedAt == null`) của SV mình hướng dẫn. |
| `POST` | `/api/logs/{id}/review` | `Lecturer` | `ReviewLogAsync` — GVHD nhận xét Đạt (`Approved`) hoặc Yêu cầu bổ sung (`NeedsRevision`, bắt buộc có góp ý). |
| `POST` | `/api/logs/{id}/mentor-confirm` | `CompanyMember` | `MentorConfirmAsync` — Mentor xác nhận thực tế công việc và ghi chú (`NTD-09`). |
| `GET` | `/api/lagging-students` | `Lecturer`, `Admin` | `LaggingAsync` — Cảnh báo SV đang `Active` thiếu `>= 2` nhật ký đã quá hạn (`BR-24`). |
| `GET` | `/api/internships/{id}/reports` | Theo `AuthorizeReadAsync` | `ListReportsAsync` — Danh sách đề cương và báo cáo cuối cùng các phiên bản. |
| `POST` | `/api/reports` | `Student` | `SubmitReportAsync` — Nộp `Proposal` hoặc `FinalReport` (kiểm tra `BR-12`, `BR-23`, hạn `ReportDeadline`, đề cương đã duyệt). |
| `POST` | `/api/reports/{id}/review` | `Lecturer` | `ReviewReportAsync` — GVHD duyệt hoặc yêu cầu sửa đề cương / báo cáo cuối. |
| `GET` | `/api/internships/{id}/meetings` | Theo `AuthorizeReadAsync` | `ListMeetingsAsync` — Danh sách lịch hẹn và biên bản gặp của hồ sơ thực tập. |
| `POST` | `/api/meetings` | `Lecturer` | `CreateMeetingAsync` — GVHD tạo lịch hẹn gặp sinh viên và bắn thông báo Web/Email. |
| `PUT` | `/api/meetings/{id}` | `Lecturer`, `Admin` | `UpdateMeetingAsync` — Cập nhật thời gian, địa điểm/link, nội dung và biên bản cuộc gặp (`Minutes`). |
| `POST` | `/api/internships/{id}/feedback` | `Student` | `SubmitFeedbackAsync` — Sinh viên gửi đánh giá 1–5 sao về doanh nghiệp sau khi kết thúc (`Grading`/`Passed`/`Failed`). |

---

### 7. Ma trận màn hình Frontend & Định tuyến (`router.tsx`)

| Vai trò | Route Frontend | Component & Tệp nguồn | Nghiệp vụ & API chính |
|---|---|---|---|
| **Sinh viên** | `/app/dang-ky` | `InternshipRegisterPage` (`StudentPages.tsx`) | Đăng ký tự liên hệ / đề nghị Khoa phân công, lưu nháp, xem trạng thái & gửi yêu cầu đổi/hủy (`POST/PUT /api/internships`, `POST /api/internships/{id}/change-requests`). |
| **Sinh viên** | `/app/nhat-ky` | `WeeklyLogPage` (`StudentPages.tsx`) | Nộp & theo dõi nhật ký hằng tuần, xem hạn 23:59 Chủ nhật, trạng thái trễ/đạt/bổ sung, xác nhận của Mentor (`GET/POST /api/internships/{id}/logs`). |
| **Sinh viên** | `/app/bao-cao` | `ReportsPage` (`StudentPages.tsx`) | Nộp đề cương (TTTN) & báo cáo cuối khi đạt `>= 80%` nhật ký, xem lịch hẹn GVHD & gửi đánh giá DN (`POST /api/reports`, `/meetings`, `/feedback`). |
| **Giảng viên** | `/app/sinh-vien` | `LecturerStudentsPage` (`LecturerPages.tsx`) | Danh sách SV hướng dẫn/phản biện, lọc theo đợt/trạng thái & hiển thị cảnh báo chậm tiến độ (`GET /api/internships`, `/api/lagging-students`). |
| **Giảng viên** | `/app/sinh-vien/:id` | `LecturerStudentDetailPage` (`LecturerPages.tsx`) | Hồ sơ tổng hợp 1 SV: nơi thực tập, mentor, nhật ký từng tuần, đề cương/báo cáo, lịch hẹn (`GET /api/internships/{id}`, `/logs`, `/reports`, `/meetings`). |
| **Giảng viên** | `/app/de-cuong` | `OutlineReviewsPage` (`LecturerPages.tsx`) | Hàng đợi duyệt đề cương và nhận xét báo cáo của SV hướng dẫn (`POST /api/reports/{id}/review`). |
| **Giảng viên** | `/app/duyet-nhat-ky` | `LogReviewsPage` (`LecturerPages.tsx`) | Danh sách nhật ký chờ duyệt và thao tác chấm Đạt / Cần bổ sung (`GET /api/logs/pending`, `POST /api/logs/{id}/review`). |
| **Giảng viên** | `/app/lich-hen` | `LecturerAppointmentsPage` (`LecturerAppointmentsPage.tsx`) | Tạo lịch hẹn, cập nhật địa điểm/link và lưu biên bản trao đổi với SV (`POST /api/meetings`, `PUT /api/meetings/{id}`). |
| **Doanh nghiệp** | `/app/thuc-tap-sinh` | `EmployerInternsPage` (`EmployerPages.tsx`) | Xem DS thực tập sinh tại DN, gán Mentor phụ trách và Mentor xác nhận nhật ký tuần (`POST /api/internships/{id}/mentor/{mentorId}`, `POST /api/logs/{id}/mentor-confirm`). |
| **Giáo vụ** | `/app/duyet-dang-ky` | `AdminRegistrationsPage` (`AdminPages.tsx`) | Duyệt đơn lẻ/hàng loạt, duyệt ngoại lệ `BR-02`, yêu cầu bổ sung, từ chối, hủy hồ sơ, xem DS SV chưa đăng ký (`/api/internships/{id}/approve`, `approve-batch`, `reject`, `request-revision`, `cancel`, `unregistered`). |
| **Giáo vụ** | `/app/phan-cong` | `AdminAssignmentPage` (`AdminPages.tsx`) | Phân công thủ công GVHD/GVPB hoặc phân công tự động theo chuyên ngành (`POST /api/internships/{id}/assign`, `POST /api/periods/{id}/auto-assign`). |
| **Giáo vụ** | `/app/yeu-cau` | `AdminRequestsPage` (`AdminRequestsPage.tsx`) | Xem & xử lý cấp 2 các yêu cầu đổi nơi/hủy thực tập do SV gửi lên sau khi GVHD đã duyệt (`GET /api/change-requests`, `POST /api/change-requests/{id}/decision`). |

---

### 8. Điểm khớp nối liên module & Xử lý ngoại lệ đặc biệt

#### 8.1 Ma trận khớp nối với các thành viên khác

| Thành viên | Giao diện khớp nối với Thành viên 1 (Nhóm trưởng) |
|---|---|
| **TV2 (Nền tảng, Auth & Đợt)** | Dùng `ICurrentUserService` (`Role`, `UserId`), `PeriodService` (`PeriodConfig`, `CheckEligibilityAsync`), bảng `Students` & `Lecturers`. |
| **TV3 (Doanh nghiệp & Tuyển dụng)** | Khi SV chấp nhận Offer ở `ApplicationService.AcceptOfferAsync`, TV3 tự tạo bản ghi `Internships` (`Source = SystemOffer`, `Status = Pending`, gắn `ApplicationId`, `CompanyId`, `PositionTitle`); khi TV1 (Nhóm trưởng) hủy hồ sơ từ Offer (`CancelAsync`), TV1 (Nhóm trưởng) giảm `JobPost.AcceptedCount` và mở lại `JobPostStatus.Open` (`BR-22`). |
| **TV4 (Portal, Kho Tệp & AuditLogs)** | Dùng `FileService` (`/api/files` cho giấy tiếp nhận, minh chứng nhật ký, đề cương, báo cáo) và ghi nhận toàn bộ biến động vào `AuditLogs`. |
| **TV5 (Điểm, Thông báo & QA)** | TV1 (Nhóm trưởng) cập nhật trạng thái `Active → Grading` khi qua `ReportDeadline`, cung cấp dữ liệu tỷ lệ nhật ký (`BR-23`) và `Reports` để TV5 chấm `Evaluations`, tính `FinalScore` và chốt `Passed`/`Failed`; TV1 (Nhóm trưởng) phát 13 mã sự kiện qua `Notifier` (`InternshipPending`, `InternshipApproved`, `InternshipReviewed`, `InternshipActive`, `InternshipCancelled`, `Assigned`, `ChangeRequest`, `ChangeRequestResult`, `LogSubmitted`, `LogReviewed`, `ReportSubmitted`, `ReportReviewed`, `Meeting`). |
| **Nhóm trưởng — Phân hệ Blockchain & RAG Chatbot** | RAG Chatbot đọc read-only `Internships`, `WeeklyLogs`, `Reports` lọc chặt theo `StudentId` / `LecturerId` / `CompanyId` để trả lời trạng thái hồ sơ, hạn nộp nhật ký và cảnh báo chậm tiến độ cho đúng chủ thể. |

#### 8.2 Xử lý ngoại lệ và tình huống đặc biệt (BA §13)

| Tình huống ngoại lệ | Cách xử lý nghiệp vụ & kỹ thuật |
|---|---|
| **DN ngừng tiếp nhận sau tuần 2** | Cho phép Giáo vụ xử lý ngoại lệ `BR-13` chuyển nơi thực tập cho SV; giữ nguyên toàn bộ `WeeklyLogs` cũ và cộng dồn thời gian thực tập hai nơi. |
| **GVHD nghỉ hoặc cần đổi giữa kỳ** | Giáo vụ gọi `POST /api/internships/{id}/assign` gán GVHD mới (`BR-09`, `BR-10`); toàn bộ lịch sử `WeeklyLogs`, `Reports`, `Meetings` và nhận xét cũ được giữ nguyên. |
| **SV bảo lưu hoặc dừng thực tập** | Giáo vụ hủy hồ sơ (`POST /api/internships/{id}/cancel`) hoặc duyệt `ChangeRequestType.CancelInternship`, chuyển `Status = Cancelled`, lưu `CancellationReason` và hoàn chỉ tiêu `BR-22` nếu cần. |
| **Hết hạn đăng ký nhưng SV chưa có hồ sơ** | Giáo vụ tra cứu danh sách qua `GET /api/periods/{id}/unregistered` (`UnregisteredAsync`) để phân công bổ sung hoặc xử lý học vụ theo quy chế. |

---

### 9. Tiêu chí chấp nhận & Checklist triển khai cho Thành viên 1 (Nhóm trưởng)

#### 9.1 Tiêu chí chấp nhận trọng yếu (Given / When / Then)

1. **Điều kiện tín chỉ & chống trùng đăng ký (`BR-01`, `BR-02`):** Cho SV thiếu tín chỉ hoặc đã có đăng ký hiệu lực trong đợt, khi gửi form `POST /api/internships`, hệ thống chặn và trả thông báo lỗi chi tiết (trừ khi Giáo vụ cấp ngoại lệ kèm `ExceptionReason`).
2. **Phân công GVHD/GVPB (`BR-09`, `BR-10`, `BR-26`):** Cho đợt có giới hạn SV/GV và hai giảng viên khác nhau, khi Giáo vụ gán `ReviewerId == LecturerId` hoặc gán GVHD đã đủ chỉ tiêu, hệ thống từ chối bằng HTTP `400`/`409`.
3. **Nhật ký tuần & Khóa sau duyệt (`BR-11`):** Cho nhật ký nộp sau `23:59:59 Chủ nhật (UTC+7)`, hệ thống vẫn tiếp nhận nhưng gắn `IsLate = true`, `Status = Late`; khi GVHD đã duyệt `Approved`, mọi yêu cầu sửa lại tuần đó đều bị từ chối.
4. **Cảnh báo chậm tiến độ (`BR-24`):** Cho SV `Active` có `>= 2` tuần đã qua hạn nhưng chưa có bản ghi trong `WeeklyLogs`, khi GVHD hoặc Giáo vụ gọi `GET /api/lagging-students`, SV xuất hiện đúng số tuần thiếu.
5. **Điều kiện nộp báo cáo cuối (`BR-12`, `BR-23`):** Cho SV TTTN chưa đạt `80%` số tuần nhật ký hoặc chưa có đề cương `Approved`, khi nộp `FinalReport`, hệ thống chặn và báo rõ điều kiện còn thiếu.
6. **Đổi nơi thực tập 2 cấp (`BR-13`):** Cho SV đang `Approved`/`Active` gửi `ChangeCompany` sau cửa sổ 2 tuần đầu, hệ thống từ chối; nếu trong hạn 2 tuần, Giáo vụ không thể duyệt khi GVHD chưa duyệt `LecturerApproved`.
7. **Bảo mật & Masking dữ liệu (`BR-16`):** Cho SV chưa được `IsScorePublished` hoặc NTD khác doanh nghiệp, API `GET /api/internships/{id}` ẩn toàn bộ điểm chưa công bố (với SV) và chặn HTTP `403` khi truy cập chéo hồ sơ.

#### 9.2 Checklist triển khai thực tế của Thành viên 1 (Nhóm trưởng)

> Cập nhật đối chiếu mã nguồn: 16/12/2026.

- [x] **CSDL & Domain Entities:** Hoàn thiện bảng & quan hệ `Internships`, `WeeklyLogs`, `Reports` (`ReportSubmission`), `ChangeRequests`, `Meetings`, `CompanyFeedbacks`, enum trạng thái (`InternshipEnums.cs`) và helper `ScoringCalculator` (`GetWeeklyLogDeadlineUtc`, `MeetsMinimumLogPercentage`).
- [x] **Backend Services & API:** Hoàn thiện `InternshipService`, `TrackingService` cùng 30 endpoint trong `Endpoints.cs` (gồm 13 endpoint `/api/internships/...`, 2 endpoint `/api/change-requests/...`, 13 endpoint `MapTracking` và 2 endpoint `auto-assign`/`unregistered`), kiểm soát RBAC bản ghi và ghi `AuditLog`/`Notifier`.
- [x] **Frontend đa vai trò:** Hoàn thiện đầy đủ 12 màn hình chức năng cho 4 vai trò (SV: `/app/dang-ky`, `/app/nhat-ky`, `/app/bao-cao`; GV: `/app/sinh-vien`, `/app/sinh-vien/:id`, `/app/de-cuong`, `/app/duyet-nhat-ky`, `/app/lich-hen`; NTD: `/app/thuc-tap-sinh`; Giáo vụ: `/app/duyet-dang-ky`, `/app/phan-cong`, `/app/yeu-cau`) kết nối dữ liệu thực từ SQL Server.
- [x] **Hoàn thiện đồng bộ `BR-22`, `BR-26` & luồng `BR-13` 2 cấp:** Bổ sung `ReleaseJobQuotaIfOfferAsync` cho cả `RejectAsync` và `CancelAsync` (kèm kiểm tra hạn tin `Deadline`), thêm `PeriodConfig.MaxReviewStudents` (`BR-26`), chuẩn hóa `PayloadJson` (`BR-13`) + fallback theo dõi trạng thái cho InMemory test, và nối trọn vẹn UI 2 cấp Sinh viên → GVHD → Giáo vụ (`types.ts`, `api.ts`, `store.tsx`, `StudentPages.tsx`, `LecturerPages.tsx`, `AdminRequestsPage.tsx`).
- [x] **Bộ Unit Test TDD chuyên sâu cho Nhóm trưởng (Thực tập & Theo dõi):** Đã triển khai theo quy trình Red → Green trên `ScoringCalculatorTrackingTests.cs` (**9/9** domain test), `InternshipServiceTests.cs` (**17/17** test) và `TrackingServiceTests.cs` (**10/10** test) — cùng **2/2** kịch bản liên thông trong `InternshipEndToEndWorkflowTests.cs` (**38/38** test chuyên biệt Thực tập & Theo dõi trong tổng **106/106** unit test backend pass, `0` warning build, Frontend `tsc -b` + `vite build` + `oxlint` 0 error).
- [x] **Diễn tập E2E liên thông với TV2, TV3, TV5 & Live API + Playwright đa vai trò:** Đã kiểm thử khép kín luồng `Mở đợt (TV2) → Offer (TV3) → Thực tập/Nhật ký/Báo cáo (Nhóm trưởng) → Chấm & Khóa điểm (TV5) → Chứng nhận Blockchain (Nhóm trưởng)`, kiểm chứng trực tiếp **20/20** kịch bản E2E ghi/đọc thật ([acceptance_tv4.py](../../backend/tests/e2e/acceptance_tv4.py)) + **26/26** ca Live API RBAC + **105/105** lượt benchmark sau tối ưu trên SQL Server (`avg = 3,28 ms`, `P50 = 3,08 ms`, `P95 = 5,84 ms`), **12/12** màn hình trình duyệt thật qua Playwright MCP (`Admin`, `Lecturer`, `Student`, `CompanyMember`) và hoàn tất toàn bộ hạng mục tối ưu & vá lỗi. Chi tiết xem [Báo cáo Thành viên 1 (Nhóm trưởng)](../bao-cao/BaoCao_ThanhVien1_NhomTruong.md).

---

## Phần C — Bổ sung sau nghiệm thu theo lịch sử commit (16/12/2026 → 02/01/2027)

> **Bổ sung ngày 02/01/2027** theo yêu cầu đối chiếu lịch sử commit của Thành viên 1 (tác giả git `buidi` / `Dĩ Bùi`). Phần A–B giữ nguyên nội dung nghiệm thu 16/12/2026; Phần C ghi nhận các hạng mục TV1 đã triển khai sau mốc đó (bao gồm cả các PR tích hợp liên module do TV1 đứng tên).

### C.1. Bảng đối chiếu commit → hạng mục bổ sung

| Nhóm | Commit tiêu biểu | Nội dung đã triển khai | Tài liệu / nguồn |
|---|---|---|---|
| **C.2 OCR P1 Zero-Mock** | `f3cd610`, `d2bcda1`, `647d1f4`, `7150498`, `0780b28` | Phân hệ OCR & trích xuất tài liệu (giấy tiếp nhận, GPKD, PDF scan cho KB), provider `disabled`/`modal`/`gemini`, worker nền, UI đối chiếu & thống kê | [BaoCao_P1_OCR_Vision_TV1.md](../chuyen-de/BaoCao_P1_OCR_Vision_TV1.md) |
| **C.3 Đối chiếu BE ↔ FE** | `5e8306c`, `d666d8c`, `4d8636a`, `df034a1`, `fbfb8f0`, `0780b28`, `1e32dc8`, `69613cb`, `68a21dc`, `25759f2`, `f684bd8` | Vá các lỗi audit BE↔FE (email outbox, OCR stats, PeriodConfig, topCompanies, company dashboard, verify revoked, báo lỗi tải dữ liệu), bỏ dữ liệu giả, sửa dashboard/certificate | [loi-md-59.md](../chuyen-de/loi-md-59.md) |
| **C.4 Bảo mật & biên** | `dc4f368` | Bộ E2E `SEC-01..SEC-14` (SQLi/XSS, upload, JWT, IDOR, đồng thời, CORS…) — `14/14 PASS` | [BaoCao_KiemThu_E2E_BaoMat_Va_Bien.md](../chuyen-de/BaoCao_KiemThu_E2E_BaoMat_Va_Bien.md) |
| **C.5 Hiệu năng & chịu tải** | `b6a6f36` | `PublicPortalCache` cache byte JSON, gộp `UseRateLimiter`, `BadHttpRequestException → 400`, đo 5.000 request (`P95 710 → 357 ms`) | [BaoCao_HieuNang_Va_ChiuTai_5000Req.md](../chuyen-de/BaoCao_HieuNang_Va_ChiuTai_5000Req.md) |
| **C.6 CI/CD & deploy** | `647e144`, `2f70cc2`, `46758e2`, `2efe914`, `fd24ad0`, `533b958`, `a07b127`, `5e8306c` | Pipeline GitHub Actions 11 tầng/22 job (build đa nền tảng, security/zero-mock scan, E2E matrix, GHCR, deploy VPS, smoke, auto PR/merge, back-sync), Dockerfile, `docker-compose.prod.yml`, `netlify.toml` | `.github/workflows/ci.yml`, `docker-compose.prod.yml`, `netlify.toml` |
| **C.7 Tích hợp TV2–TV5** | `38bcca6`, `f1ed3c8`, `32c74e2`, `e42b6aa`, `3dc102e`, `467a802`, `01f26f6`, `268a094`, `4fa38f0`, `18e209b` | Hỗ trợ/tích hợp và vá lỗi liên module cho TV2/TV3/TV4/TV5, bổ sung E2E thật (TV2 `8/8`, TV5 `15/15`, TV2-TV4-TV5 `5/5`, TV1-TV2-TV4-TV5 `5/5`) | Báo cáo từng TV + `backend/tests/e2e/` |
| **C.9 Live Production (OCR Modal GPU, RAG Gemini, Hardhat EVM `31337`)** | `fbfb8f0`, `0780b28`, PR #11 (`836c2b2`) | Vận hành thật trên VPS `180.93.154.231` + Netlify `https://dthu-internship.netlify.app`: `OCR_PROVIDER=modal` (`qwen3.5-4b-bf16`), RAG Chatbot `gemini-3.5-flash-lite` + Qdrant `105` vector, Hardhat EVM `31337` (`15` bản ghi on-chain thật) | Xem mục **C.9** bên dưới |

### C.2. Phân hệ OCR & Trích xuất tài liệu — P1 Zero-Mock

| Hạng mục | Chi tiết |
|---|---|
| **Bảng CSDL mới** | `document_extraction_jobs` (`DocumentExtractionJob`: `TaskType`, `FileId`, `FileHash`, `OwnerUserId`, `EntityType/EntityId`, `ConsentGranted/ConsentAtUtc`, `Status`, `RawText`, `AiJson`, `FinalJson`, `FlagsJson`, `ModelVersion`, `PromptVersion`, `LatencyMs`, `PageCount`, `OcrPageCount`, `AttemptCount`, `Error`, `CacheHit`, `CompletedAt`) + 4 composite index; `kb_documents` bổ sung `ExtractionMode`, `OcrStatus` |
| **Enum mới** | `ExtractionTaskType` (`AcceptanceLetter`, `BusinessLicense`, `KbOcr`), `ExtractionJobStatus` (`Pending`, `Processing`, `Succeeded`, `NeedsReview`, `Failed`, `SkippedConsent`) |
| **Backend** | `DocumentExtractionService`, `ExtractionValidator`, `DocumentExtractionWorker`, `PdfTextInspector` (PdfPig cho PDF digital); provider thật hoặc fail-closed: `DisabledDocumentExtractionProvider` (mặc định, không mock), `ModalDocumentExtractionProvider` (GPU L4 zero-retention), `GeminiVisionDocumentExtractionProvider`; `DocumentExtractionOptions` (`Provider`, `TimeoutSeconds=180`, `MaxRetries=2`, `MaxActiveJobsPerUser=3`, `MaxDocumentBytes=5MB`, `MaxKbBytes=20MB`, `MaxPdfPages=30`, `ConsentRequired=true`) |
| **API Endpoints (8 API mới, tổng sở hữu TV1: 68 API)** | `POST /api/extractions`; `GET /api/extractions/stats` (Admin); `GET /api/extractions/{id}`; `GET /api/extractions/entity/{entityType}/{entityId}`; `POST /api/extractions/{id}/final`; `POST /api/admin/companies/{id}/extract-proof` (Admin); `POST /api/admin/kb/documents/{id}/ocr` (Admin); `POST /api/admin/kb/documents/{id}/approve-ocr` (Admin) |
| **Frontend** | `ExtractionComparisonPanel.tsx` (đối chiếu giá trị khai báo vs AI + cờ cảnh báo); `AdminPages.tsx` (dialog OCR GPKD doanh nghiệp, thẻ "Thống kê OCR / trích xuất giấy tờ" theo provider + `byTask`); `AdminKnowledgePage.tsx` (chạy OCR & duyệt nội dung OCR vào Qdrant); `StudentPages.tsx` (opt-in consent + OCR điền nháp giấy tiếp nhận, vẫn nhập tay nếu từ chối); `api.ts` (`createExtraction`, `getExtraction`, `extractionForEntity`, `extractionStats`, `submitExtractionFinal`, `extractCompanyProof`, `approveKbOcr`) |
| **AI Worker** | `ai-worker/modal_worker.py` (worker GPU L4, fallback L4→T4, fp16/bf16), `benchmark_models.py`, `test_worker_logic.py` (`6/6 PASS`) |
| **Kiểm thử** | `12` unit test OCR mới (`DocumentExtractionServiceTests` `7`, `ExtractionValidatorTests` `5`) → tổng **`234/234`** unit test backend; `acceptance_p1_ocr.py` **`11/11 PASS`**; quét `0` mock trong `src/`; `0` rò rỉ PII trong log |
| **Ghi chú lịch sử** | Commit `d2bcda1` (hybrid Gemini + Modal tự fallback) đã được revert ở `7150498`; bản chốt chỉ hỗ trợ `disabled` / `modal` / `gemini`; `647d1f4` chỉnh worker Modal (torchvision, L4→T4, fp16/bf16, commit volume) |

### C.3. Đối chiếu BE ↔ FE & vá lỗi audit (02/01/2027)

| Nhóm lỗi audit (theo `docs/chuyen-de/loi-md-59.md`) | Hạng mục đã bổ sung trên FE |
|---|---|
| **A — Endpoint BE chưa có UI** | `GET /api/admin/email-outbox/failed` + `POST .../{id}/retry` → thẻ "Email thông báo gửi thất bại" + nút Thử lại (`AdminStatsPage`); `GET /api/dashboard/company` → nối `EmployerDashboard`; `GET /api/companies/{id}`, `GET /api/admin/kb/documents/{id}`, `GET /api/extractions/stats`, `POST /api/extractions/{id}/final` → bổ sung method trong `api.ts` |
| **B — Field BE bị cắt / hiển thị sai** | Hiển thị `PeriodConfig` (`maxApplicationsPerStudent`, `offerExpiryDays`, `changeCompanyWindowWeeks`, `evaluationOpenBeforeEndDays`, `passScore`) trong form đợt & `mapPeriod`; render `AdminStatsDto.topCompanies`; hiển thị `revokedAt`/`revokeReason` ở trang verify; giữ metadata giảng viên cho admin; hiện loại đợt (TTCS/TTTN) trên dashboard |
| **B — Dữ liệu bịa / fallback** | Bỏ fallback giả trong `recruitment.ts` (size/taxCode/address/field/description), bỏ bịa `offerExpiresAt = updatedAt + 72h`, bỏ default portal stats khi BE thiếu |
| **C — Lỗi bị nuốt** | Báo lỗi khi tải dữ liệu (`loadSessionData`/`hydratePublic`), `companyMembers`, thống kê KB, `use-rubric-template` fallback có cảnh báo, polling notifications, bọc try/catch `extractCompanyProof` |
| **Khác** | Nhãn EVM chainId động; hiển thị `contractAddress` trên chứng nhận admin/student; loading skeleton; sửa đếm điểm khóa chưa công bố trên dashboard admin; nhãn đợt SV, wrap hash chứng nhận, empty state NTD; mặc định light theme; `daysLeft()` dùng giờ thực thay mốc cứng |
| **Sản phẩm audit** | `docs/chuyen-de/loi-md-59.md` (commit kèm repo); các bản xuất `docs/exports/loi-md-59.docx`, `docs/exports/loi-md-59.pptx` lưu cục bộ (xuất 02/01/2027) |

### C.4. Kiểm thử bảo mật, biên dữ liệu & chống IDOR

- Bộ `acceptance_security_edge_cases.py` (**`14/14 PASS`**): `SEC-01` SQLi/XSS, `SEC-02` biên đầu vào/pagination, `SEC-03` upload, `SEC-04` JWT, `SEC-05` IDOR chéo DN, `SEC-06` biên JobPost, `SEC-07` biên Blockchain, `SEC-08` publish đồng thời `5×204` + điểm biên, `SEC-09` tài khoản, `SEC-10` Portal CMS, `SEC-11` CORS, `SEC-12` health, `SEC-13` ChangeRequest/Report/Meeting, `SEC-14` Application & Company.
- Tổng hợp bộ E2E hiện có: TV2 `8/8`, TV4 `20/20`, TV5 `15/15`, TV2-TV4-TV5 `5/5`, TV1-TV2-TV4-TV5 `5/5`, Security `14/14`, P1 OCR `11/11` → **`78/78` PASS** (chưa kể `acceptance_tv1.py` `11/11` riêng cho Blockchain/RAG).

### C.5. Hiệu năng & chịu tải 5.000 request

- `PublicPortalCache` lưu sẵn `byte[]` UTF-8 JSON đã serialize cho `GET /api/public/portal` (`460.574` bytes), trả `Results.Bytes(...)`; gỡ `UseRateLimiter()` bị gọi 2 lần; `ExceptionHandlingMiddleware` bắt `BadHttpRequestException` trả đúng `400`.
- Kết quả 5.000 request / 100 CCU: `100%` HTTP 200, `0` lỗi 5xx, RPS `626.9 → 717.4` (`+14.4%`), `P95` `710.17 → 356.92 ms` (`-49.7%`, đạt SLA `< 500 ms`), `public_portal` nhanh hơn `6.9×` (Avg) / `-78%` (P95).
- Hồi quy sau tối ưu: `219/219` unit test Release PASS (`20` Domain + `199` Application), E2E TV2 `8/8`, TV5 `15/15`, liên thông `5/5`.

### C.6. CI/CD & triển khai production

- **Pipeline** `.github/workflows/ci.yml` mở rộng từ workflow 2 nhánh ban đầu (`647e144`) thành DAG 11 tầng / 22 job: STAGE 0 chuẩn bị & scope (`changes`); STAGE 1 build/static song song 6 nhánh (`backend-build`, `frontend-check`, `mobile-check`, `contracts-test`, `ai-worker-check`, `docs-check`); STAGE 2 unit `domain`/`application` + `security-scan` & zero-mock + `docker-backend` GHCR; STAGE 3 E2E matrix (`e2e-tv3`, `e2e-tv2-tv4-tv5`, `e2e-security`); STAGE 4 `backend-gate`; STAGE 5 `ci-summary`; STAGE 6 `auto-merge-develop` và `auto-pr-main`; STAGE 7 `deploy-vps` (`180.93.154.231`); STAGE 8 `smoke-verify` (VPS + Netlify); STAGE 9 `sync-main-to-develop`; cuối cùng `pipeline-report`.
- **Hạ tầng**: `backend/Dockerfile`, `backend/.dockerignore`, `docker-compose.prod.yml` (env_file `.env`, `DocumentExtraction__Provider`, `DocumentExtraction__ConsentRequired`, persist DataProtection keys), `netlify.toml` (proxy API `/api` → VPS, timeout 26s), CORS origin `https://dthu-internship.netlify.app`.
- **Kiểm soát chất lượng**: security scan kiểm `0` class mock trong production backend, quét secret/private key, xác nhận `appsettings` không chứa `PrivateKey`.

### C.7. Tích hợp & ổn định liên module (TV2–TV5) do TV1 thực hiện

- **TV4 (Portal/File/Audit)**: `32c74e2` vá `FileService`/`PortalService`, tải tệp qua JWT, audit/modal, `PublicPortalCache`; `38bcca6` tích hợp BA-TV4 + CV guard từ TV3; `268a094` chặn rò dữ liệu nháp khi đổi đợt.
- **TV2 (Auth/Đợt)**: `e42b6aa` siết đóng đợt/ngày UTC, mở khóa tạm, validate độ dài hồ sơ, CSV BOM; `467a802` bộ E2E thật `8/8`.
- **TV5 (Điểm/Thông báo/QA)**: `3dc102e` tối ưu `DashboardService` + E2E `15/15`; `01f26f6` chặn ghi điểm đợt `Closed` (409) + E2E liên thông `5/5`; `18e209b` đồng bộ seed SV001 rubric/finalScore; `4fa38f0` E2E phụ thuộc TV1-TV2-TV4-TV5 `5/5`.
- **TV3 (Tuyển dụng)**: `2f70cc2` vá CV admin guard, Offer terms UTC, bộ E2E TV3.
- **Mobile & dev**: `533b958` cập nhật màn hình mobile + job Expo TypeScript; `788521a` tối ưu `run.sh` macOS; `f684bd8` sửa đồng hồ `daysLeft()`.

### C.8. Checklist bổ sung (đối chiếu mã nguồn & live production đến 02/01/2027)

- [x] **OCR & Trích xuất P1 Zero-Mock:** 1 bảng mới `document_extraction_jobs`, 2 enum, 8 endpoint, 3 provider thật/fail-closed, worker nền, UI đối chiếu/thống kê/duyệt OCR, `12` unit test + `11/11` E2E, `0` mock trong production; **live VPS chạy `OCR_PROVIDER=modal` (`qwen3.5-4b-bf16`, `5` job `BusinessLicense` thật, cache SHA-256)**.
- [x] **RAG Chatbot live production:** tách rõ ranh giới **Gemini `gemini-3.5-flash-lite` chỉ dùng cho Chatbot RAG**, kết hợp `Qdrant v1.13.4` HNSW (`36` tài liệu / `105` vector) trên VPS và proxy Netlify HTTPS (`grounded=true`, `~1.4 s`).
- [x] **Blockchain EVM thật trên VPS:** chuyển sang `BLOCKCHAIN_SIM=false`, node `internship-hardhat` (`chainId: 31337`) tại `0x5FbDB2315678afecb367f032d93F642f64180aa3`, **`15` bản ghi on-chain thật**, `12/12` test SHA-256 `Valid`/`Mismatch`, nhãn UI động theo `chainId`.
- [x] **Vá lỗi audit BE ↔ FE:** xử lý toàn bộ nhóm A/B/C trong [loi-md-59.md](../chuyen-de/loi-md-59.md) (email outbox, OCR stats, PeriodConfig, topCompanies, company dashboard, verify revoked, báo lỗi tải dữ liệu, bỏ fallback giả).
- [x] **Bảo mật & biên:** `acceptance_security_edge_cases.py` `14/14 PASS`; tổng E2E hiện hành `78/78 PASS`.
- [x] **Hiệu năng:** `PublicPortalCache` byte JSON + gỡ middleware trùng; `P95` 5.000 request đạt `356.92 ms` (SLA `< 500 ms`).
- [x] **CI/CD & deploy:** DAG 11 tầng / 22 job; Docker GHCR; deploy VPS + smoke; Netlify proxy; security/zero-mock scan; PR #11 (`0780b28` → `main` `836c2b2`) đã merge.
- [x] **Tích hợp liên module:** các bản vá TV2/TV3/TV4/TV5 và bộ E2E liên thông đã chạy xanh.
- [ ] **Còn lại (khuyến nghị):** bổ sung kịch bản E2E tự động riêng cho UI OCR/Email Outbox (hiện kiểm qua API + Playwright thủ công); khi có nhu cầu ghi public testnet thì chuyển `BLOCKCHAIN_SIM=false` sang Polygon Amoy (`chainId: 80002`, contract tham chiếu `0xE045...0ef1`).

### C.9. Trạng thái vận hành thực tế (Live Production — VPS `180.93.154.231` & Netlify)

| Thành phần | Cấu hình / Ranh giới kiến trúc | Thông số kiểm chứng thực tế (02/01/2027) |
|---|---|---|
| **Hosting & dữ liệu** | FE Netlify `https://dthu-internship.netlify.app` (`light mode` mặc định, proxy `/api` `26s`) · BE VPS `180.93.154.231` (2 vCPU, 3.8 GiB RAM, 4 container `~1.22 GiB`) | PR #11 (`0780b28` → `main` `836c2b2`) đã merge; `298` user thực tế (30 SV, 20 GV, 239 DN, 8 Mentor, 1 Admin) |
| **OCR / Vision (P1)** | **`OCR_PROVIDER=modal`** (chỉ chạy trên Modal GPU, **không** dùng Gemini). App `dthu-internship-ocr-p1` (`ap-C56YvtqT7lWykwW0aq2xRt`), GPU `L4 → T4` (`fp16`/`bf16`), model **`qwen3.5-4b-bf16`**, `min_containers=0`, `scaledown_window=60`, `requires_proxy_auth=True`, `zeroRetention=true`, `consentRequired=true` | **`5` job `BusinessLicense` thật**, `pendingJobs: 0`, `failedJobs: 0`, `avgLatencyMs: 11703.2` (`11.645–11.779 ms`), từ chối bịa `name`/`address`/`rep` (`MISSING_NAME` → `NeedsReview`), bấm `Quét lại` hit **cache SHA-256** tức thời, thẻ thống kê Việt hóa + `byTask` tại `/app/thong-ke` (`0780b28`) |
| **RAG Chatbot (`Trợ lý ảo`)** | **`Gemini gemini-3.5-flash-lite` chỉ dùng cho Chatbot RAG** (biến môi trường `GEMINI_API_KEY` trên VPS) + **`Qdrant v1.13.4` HNSW** (`internship-qdrant`, `23.63 MiB / 512 MiB`) | **`36` tài liệu / `105` vector**; live E2E trình duyệt qua Netlify HTTPS trên cả 4 vai trò (`admin`, `gv001`, `sv006`, `hr@fpt-demo.vn`): `grounded=true`, `~1.4 s`, `0` console error / `0` HTTP 4xx/5xx |
| **Blockchain EVM thật** | **`BLOCKCHAIN_SIM=false`**, node **`internship-hardhat`** (`healthy`, `105.8 MiB / 512 MiB`, mạng Docker nội bộ `internship_default`, không mở cổng `8545` ra ngoài). Contract `InternshipRegistry.sol` tại **`0x5FbDB2315678afecb367f032d93F642f64180aa3`** (`chainId: 31337`), ví `ISSUER_ROLE`: **`0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266`** *(tham chiếu public testnet tùy chọn: Polygon Amoy `80002`, `0xE0454e4131E3e579e899E355371E3E7578180ef1`)* | **`15` bản ghi on-chain thật** (`block: 18`): `12` Certificate Confirmed (`SV001`, `SV006`–`SV014`, `SV015` mới, `SV017`), `1` Revoked (`SV015` cũ), `1` FinalReportHash (`SV012`), `1` EvaluationHash (`SV012`). **`11/11`** EVM receipt (`status=0x1`, `gasUsed: 95.822–95.834`); **`12/12`** file gốc `Valid` / **`12/12`** file sửa đổi (+1 space) `Mismatch`; `5/5` RBAC/IDOR PASS; UI hiển thị động theo `chainId` + `contractAddress` + skeleton (`fbfb8f0`), `0` link sai sang `amoy.polygonscan.com` |

> **Mẫu tra cứu xác minh công khai (`/xac-minh` qua Netlify HTTPS, kiểm lại 02/01/2027):**
> - **Hợp lệ (`SV012`):** `42f19f7848b583d5af06c17d026fe081eda7541890ed8b8af1c3cef5ddef85a4` (`chainId: 31337`, `tx: 0x358995afc98e9c8acac201815829dd1266f874f0aa31412e1b6ea5810b2c38d0`)
> - **Đã thu hồi (`SV015` cũ):** `4607b2d08283fe2d73adf97622cdf41ee7964378de8654ca1302f84128c1e866` (`revokedAt: 2027-01-01T19:40:16Z`, kèm `revokeReason`)
> - **Hợp lệ cấp lại (`SV015` mới):** `a34cf67d1e41574f1f20b61e596c9981073f98327d225f5b46778ef51677916b` (`tx: 0xab3cd5a61be25db8e5be8a05e31524bde17d6b2d8b3d6a2fb91bc2f1114f76ef`)
