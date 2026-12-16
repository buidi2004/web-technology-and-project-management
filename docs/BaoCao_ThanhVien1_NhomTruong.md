# BÁO CÁO NGHIỆM THU ĐẦY ĐỦ — THÀNH VIÊN 1 (NHÓM TRƯỞNG)
## Phân hệ Blockchain, Trợ lý ảo RAG Chatbot, Thực tập & Theo dõi quá trình

> **Dự án:** Hệ thống Quản lý Thực tập — Trường Đại học Đồng Tháp  
> **Ngày hoàn thiện & hợp nhất hồ sơ:** 16/12/2026  
> **Tài liệu đặc tả đối chiếu:** [BA_ThanhVien1_NhomTruong.md](BA_ThanhVien1_NhomTruong.md) · [BA_He_thong_Quan_ly_Thuc_tap.md](../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.4)  
> **Phạm vi hợp nhất:** Toàn bộ kết quả **Phần A (Blockchain & RAG Chatbot)** từ `BaoCao_ThanhVien1.md` cũ và **Phần B (Thực tập & Theo dõi quá trình)** từ `BaoCao_ThanhVien4.md` cũ.

---

## 0. Bảng tổng hợp nghiệm thu toàn diện (Nhóm trưởng)

| Lớp kiểm chứng | Phạm vi thực hiện | Kết quả xác nhận | Ghi chú kỹ thuật |
|---|---|---|---|
| **Backend Unit & Integration Tests** | `Internship.Domain.UnitTests` + `Internship.Application.UnitTests` | ✅ **106/106 PASS** (`9/9` Domain + `97/97` Application) | `dotnet build` & `dotnet test`: **0 Warning(s), 0 Error(s)** |
| **Smart Contract Hardhat** | `InternshipRegistry.sol` (Polygon Amoy `ChainId 80002`) | ✅ **34/34 PASS** | Deploy & verify thật trên testnet; không lưu PII (`BR-18`) |
| **Frontend Build & Lint** | `tsc -b && vite build` + `oxlint` | ✅ **0 Error / 0 Vite Warning** | Tách chunk lazy routes, đồng bộ `60/60` API của Nhóm trưởng |
| **RAG Qdrant HNSW & Benchmark** | Qdrant v1.13.4 + Okapi BM25 + RRF + Cache + 36 tài liệu chính thức | ✅ **20/20 = 100%** Benchmark | `36` tài liệu / `104` vector HNSW; nhóm TV1 E2E **5/5 PASS** |
| **E2E SQL Server 2022 thật (Thực tập & Theo dõi)** | [acceptance_tv4.py](../backend/tests/e2e/acceptance_tv4.py) trên `Internship_E2E_TV4` | ✅ **20/20 PASS** | Ghi/đọc/upload/download thật + RBAC + chống IDOR |
| **Full-Stack Browser E2E (Playwright)** | `http://localhost:5174` ↔ `http://localhost:5000` (5 vai trò) | ✅ **0 console error, 0 page error, 0 HTTP ≥ 400** | Đã kiểm chứng liên thông SV, GVHD, DN/Mentor, Giáo vụ & Công khai |

> **Ghi chú:** Các mã định danh kiểm thử trong mã nguồn như `acceptance_tv4.py`, `Internship_E2E_TV4`, `E2E-TV4-xx`, `TV4-E2E-xx` được giữ nguyên tên gốc để bảo toàn tính ổn định của bộ test tự động.

---

## Phần A — Báo cáo Phân hệ Blockchain & Trợ lý ảo RAG Chatbot

### 1. Tóm tắt kết quả thực hiện

Toàn bộ phạm vi công việc của Thành viên 1 đã **hoàn thành 100%**, bao gồm Smart Contract đã deploy thật lên **Polygon Amoy Testnet**, toàn bộ Backend (Blockchain + RAG Chatbot + Quản trị kho tri thức), toàn bộ màn hình Frontend kết nối API thật, và kiểm thử đa tầng (Unit Test, Smart Contract Test, API E2E và **Browser E2E chuyên sâu qua cả 5 vai trò**).

| Hạng mục | Phạm vi | Trạng thái | Bằng chứng kiểm chứng |
|---|---|---|---|
| **Smart Contract** (`InternshipRegistry.sol`) | OpenZeppelin 5.x `AccessControl`, `ISSUER_ROLE`, `issue`, `revoke`, `verify`, tương thích ABI cũ | ✅ Hoàn thành | **34/34** test Hardhat pass; đã deploy trên Polygon Amoy (`chainId 80002`) |
| **Backend Blockchain** | `BlockchainService`, `BlockchainWorker`, `PolygonAmoyBlockchainGateway`, `SimulatedBlockchainGateway`, BR-17..BR-21 | ✅ Hoàn thành | **16/16** unit test xUnit (gồm atomic `RevokeAsync`) + **8/8** kịch bản E2E trên Polygon Amoy |
| **Backend RAG Hiệu năng cao & Vector DB** | **Qdrant v1.13.4 (HNSW)** + **Okapi BM25** + **RRF (`k=60`)** + **Reranker đa tín hiệu** + **Query Expansion** + **Multi-turn** + **Versioned Cache** + **16 tài liệu mẫu (trọng tâm NTD/Mentor)** | ✅ Hoàn thành | **32/32** unit test xUnit + **47 vector HNSW** đồng bộ Qdrant + failover/phục hồi SQL tự động + cache hit **1,15 ms** |
| **Frontend (UI & tích hợp API)** | `/xac-minh`, `/verify`, `/app/chung-nhan`, `/app/chung-nhan-cua-toi`, `/app/tri-thuc-chatbot` (Qdrant Telemetry), `ChatbotWidget` (5 vai trò + follow-up động + badge hiệu năng) | ✅ Hoàn thành | `tsc -b` + `oxlint` (0 warn/0 err file TV1) + `vite build` sạch; **15/15** kịch bản Browser E2E mới nhất pass |
| **Chi phí hạ tầng** | Hardhat, OpenZeppelin, Polygon Amoy Testnet, RPC công khai, **Qdrant Docker OSS**, embedding offline đa cấp `local-hash-v2-1024` | ✅ 100% miễn phí | Không phát sinh API key hay chi phí trả phí |

---

### 2. Kiến trúc tổng thể đã triển khai

```mermaid
flowchart LR
    subgraph FE["Frontend React + TypeScript (Vite)"]
        W["ChatbotWidget (5 vai trò)"]
        K["AdminKnowledgePage (/app/tri-thuc-chatbot)"]
        V["VerifyPage (/xac-minh & /verify)"]
        AC["AdminCertificatesPage (/app/chung-nhan)"]
        SC_UI["MyCertificatesPage (/app/chung-nhan-cua-toi)"]
    end

    subgraph BE["Backend ASP.NET Core (.NET 10)"]
        RC["RagChatService + QueryExpander (Multi-turn)"]
        KB["KnowledgeBaseService + DocumentTextExtractor"]
        RET["KnowledgeRetriever (Qdrant HNSW + Okapi BM25 + RRF + Reranker + Cache)"]
        BIZ["ChatBusinessContext (Read-only sâu 5 vai trò, nổi bật NTD)"]
        BS["BlockchainService (BR-17..BR-21)"]
        BW["BlockchainWorker (15s nền)"]
        GW["PolygonAmoyBlockchainGateway (Nethereum)"]
    end

    QDRANT[("Qdrant Vector DB v1.13.4\nHNSW Cosine (1024-d)\nCollection: internship_kb_chunks")]
    DB[("SQL Server 2022\nkb_documents · kb_chunks\nchat_sessions · chat_messages\nBlockchainRecords · BlockchainIssuers")]
    CHAIN["Smart Contract InternshipRegistry\nPolygon Amoy Testnet (ChainId 80002)\n0xE0454e41...78180ef1"]

    W --> RC
    K --> KB
    RC --> RET
    RC --> BIZ
    KB --> RET
    KB --> QDRANT
    RET --> QDRANT
    RET --> DB
    BIZ --> DB
    V --> BS
    AC --> BS
    SC_UI --> BS
    BS --> DB
    BW --> BS
    BS --> GW
    GW --> CHAIN
```

**Mô tả luồng (dạng chữ):**
- **Luồng Blockchain:** Giáo vụ cấp chứng nhận (đơn lẻ, chọn nhiều, hoặc cả đợt) hoặc ghi mã băm báo cáo/phiếu chấm → `BlockchainService` kiểm tra điều kiện BR-17, sinh file chứng nhận ngoài chuỗi chứa thông tin SV, băm `SHA-256` và tạo bản ghi `Queued` trả về ngay (BR-20). `BlockchainWorker` (mỗi 15 giây) hoặc nút "Xử lý hàng đợi" gọi `PolygonAmoyBlockchainGateway` gửi giao dịch `issue(recordId, dataHash)` lên hợp đồng `InternshipRegistry` trên Polygon Amoy. Bên xác minh quét QR hoặc tải file gốc tại `/xac-minh` hoặc `/verify?recordId=...` để đối chiếu trực tiếp trạng thái on-chain.
- **Luồng RAG Chatbot hiệu năng cao:** Người dùng (Khách hoặc 4 vai trò đăng nhập) gửi câu hỏi từ `ChatbotWidget` → `QueryExpander` nhận diện ý định (`Greeting`/`Thanks`/`Capabilities`/`Question`), viết lại câu hỏi nối tiếp đa lượt (`"Còn TTTN thì sao?"`) và mở rộng từ đồng nghĩa/viết tắt chuyên ngành → `KnowledgeRetriever` kiểm tra `RagQueryCache` theo phiên bản (`~1,15 ms` khi cache hit), nếu chưa có thì truy xuất song song **Dense HNSW từ Qdrant** (lọc payload `is_active` & `visibility_roles`, tự fallback sang SQL Server nếu Qdrant tắt) kết hợp **Okapi BM25**, trộn bằng **Reciprocal Rank Fusion (`RRF k=60`)**, chấm lại bằng **Reranker đa tín hiệu** (cổng chống đồng âm tiếng Việt ngoài phạm vi) → kết hợp dữ liệu nghiệp vụ read-only sâu của chính người dùng qua `ChatBusinessContext` → `AnswerComposer` tổng hợp câu trả lời tiếng Việt tự nhiên (lọc câu trùng bằng Jaccard ≥ 0,62), gắn trích dẫn `[n]` cùng câu hỏi gợi ý nối tiếp động.

---

### 3. Chi tiết triển khai kỹ thuật

#### 3.1 Smart Contract (`backend/contracts/`)
- **[InternshipRegistry.sol](../backend/contracts/InternshipRegistry.sol):**
  - Kế thừa OpenZeppelin 5.x `AccessControl`, định nghĩa `ISSUER_ROLE = keccak256("ISSUER_ROLE")`. Constructor cấp `DEFAULT_ADMIN_ROLE` và `ISSUER_ROLE` cho deployer.
  - `issue(bytes32 recordId, bytes32 dataHash)` (`onlyRole(ISSUER_ROLE)`): chặn `recordId`/`dataHash` rỗng và chặn ghi trùng.
  - `revoke(bytes32 recordId, bytes32 replacedBy)` (`onlyRole(ISSUER_ROLE)`): đánh dấu thu hồi và lưu `replacedBy` on-chain; chặn thu hồi bản không tồn tại hoặc đã thu hồi.
  - `verify(bytes32 recordId, bytes32 dataHash)` (`view`): trả về `(exists, matched, revoked, issuedAt)`.
  - Giữ tương thích ABI đầy đủ với backend hiện tại: `setIssuer(address, bool)` (`onlyRole(DEFAULT_ADMIN_ROLE)`), `issuers(address)`, `getRecord(bytes32)` và `owner()`.
  - Không lưu bất kỳ thông tin cá nhân (PII) nào lên chuỗi (BR-18).
- **Công cụ Hardhat (`backend/contracts/`):**
  - Bộ test tự động [InternshipRegistry.test.js](../backend/contracts/test/InternshipRegistry.test.js) (**34 test**, gồm cả test đối chiếu selector/kiểu trả về với `InternshipRegistryAbi` trong backend C#).
  - Các lệnh vận hành ([README.md](../backend/contracts/README.md)): `npm test`, `npm run wallet:new` (tạo ví deployer ghi `.env` quyền `600`, đã `.gitignore`), `npm run balance:amoy`, `npm run deploy:amoy` (tự đệm phí EIP-1559 cho Amoy và tự ghi cấu hình vào `dotnet user-secrets`), `npm run node` + `npm run deploy:localnode` (demo cục bộ miễn phí).

#### 3.2 Thông tin Deploy thực tế trên Polygon Amoy Testnet
| Hạng mục | Giá trị thực tế |
|---|---|
| **Mạng** | Polygon Amoy Testnet (`ChainId = 80002`) |
| **RPC công khai** | `https://polygon-amoy-bor-rpc.publicnode.com` |
| **Địa chỉ Smart Contract** | `0xE0454e4131E3e579e899E355371E3E7578180ef1` |
| **Giao dịch deploy** | `0x3291ebf6c0405ed822029f7a7a56581f3d6abebf8e0c6cc66be53c9c489b8694` |
| **Polygonscan Explorer** | https://amoy.polygonscan.com/address/0xE0454e4131E3e579e899E355371E3E7578180ef1 |
| **Ví deployer & ví ký backend (`ISSUER_ROLE`)** | `0x67151f22a6a64fC5C0D8d8E18149557b0caE3CB1` |
| **Số dư POL còn lại (sau deploy + 3 đợt E2E Amoy)** | **0,8618 POL** (đủ cho hàng chục giao dịch khi demo bảo vệ) |
| **Quản lý khóa ký (BR-21 / AD-12)** | `PrivateKey` chỉ lưu cục bộ trong `dotnet user-secrets` và `backend/contracts/.env` (đã `.gitignore`), tuyệt đối không commit vào repo; `ContractAddress` công khai nằm trong [appsettings.json](../backend/src/Internship.Api/appsettings.json) |

#### 3.3 Backend Blockchain
- **[BlockchainService.cs](../backend/src/Internship.Application/Services/BlockchainService.cs):**
  - Kiểm tra chặt BR-17 (`Passed` + `IsScorePublished` + `IsScoreLocked`), chống cấp trùng khi còn bản hiệu lực (BR-19).
  - Cấp đơn lẻ (`POST /api/certificates/issue/{internshipId}`), cấp hàng loạt theo đợt (`POST /api/certificates/issue-batch/{periodId}`), ghi mã băm báo cáo cuối / phiếu đánh giá (`POST /api/certificates/anchor/{internshipId}/{type}`).
  - Vòng đời hàng đợi bất đồng bộ `Queued → Sent → Confirmed / Failed` (`BlockchainWorker` mỗi 15 giây + kích hoạt thủ công `POST /api/certificates/process-queue`), gửi lại (`POST /api/certificates/{id}/retry`) có kiểm tra `recordId` trên chuỗi trước để chống ghi trùng.
  - Thu hồi & cấp lại (`POST /api/certificates/{id}/revoke`) liên kết `ReplacedById` và gửi thông báo `CertificateIssued` / `CertificateRevoked` / `BlockchainFailed` qua `Notifier`.
  - Xác minh công khai (`POST /api/public/verify`, `GET /api/public/verify/{recordId}`, `POST /api/public/verify-file`) trả đủ 4 trạng thái `Valid`, `Revoked`, `Mismatch`, `NotFound` và không lộ thông tin SV khi `Mismatch`/`NotFound`.
  - Phân quyền tải file chứng nhận (`GET /api/certificates/{id}/download`): SV chỉ tải được của mình, GV chỉ của SV mình hướng dẫn, DN chỉ của DN mình, Giáo vụ tải được tất cả.
  - Quản lý ví phát hành (`GET/POST /api/certificates/issuers`, `POST /api/certificates/issuers/{id}/revoke`) đồng bộ on-chain và ghi audit log.
- **[EvaluationService.cs](../backend/src/Internship.Application/Services/EvaluationService.cs):** bổ sung chặn mở khóa sửa điểm (`409 Conflict`) khi hồ sơ đang có chứng nhận số hiệu lực (BR-19); sau khi thu hồi → sửa/công bố/khóa lại → cấp chứng nhận mới sẽ tự động liên kết `replaced_by` với bản thu hồi gần nhất.
- **[PolygonAmoyBlockchainGateway.cs](../backend/src/Internship.Infrastructure/Blockchain/PolygonAmoyBlockchainGateway.cs):** kết nối Nethereum tới `InternshipRegistry`, truyền `Blockchain:GasLimit` (`250,000`), kiểm tra `receipt.Status == 1`, và giải mã chính xác tuple `getRecord` qua `[FunctionOutput]`/`[Parameter]`.

#### 3.4 Backend RAG Chatbot Hiệu năng cao, Vector DB Qdrant & Quản trị Kho tri thức
- **Hạ tầng Vector DB Qdrant ([docker-compose.yml](../docker-compose.yml), [QdrantVectorStore.cs](../backend/src/Internship.Infrastructure/Rag/QdrantVectorStore.cs)):**
  - Chạy container `qdrant/qdrant:v1.13.4` (`internship-qdrant`, cổng `6333`/`6334`, volume `internship-qdrant-data`), quản lý collection `internship_kb_chunks` sử dụng chỉ mục **HNSW Cosine (1.024 chiều)** và tạo payload index cho `document_id`, `visibility_roles`, `embedding_model`, `is_active`.
  - Đồng bộ tự động 2 chiều giữa SQL Server (`kb_chunks`) và Qdrant khi thêm/sửa/ẩn/hiện/xóa/reindex tài liệu; tự động fallback liền mạch sang `SqlServerVectorStore` nếu Qdrant tạm ngưng để không gián đoạn dịch vụ.
- **4 bảng CSDL ([KnowledgeEntities.cs](../backend/src/Internship.Domain/Entities/KnowledgeEntities.cs), [AppDbContext.cs](../backend/src/Internship.Infrastructure/Persistence/AppDbContext.cs)):** `kb_documents`, `kb_chunks`, `chat_sessions`, `chat_messages`. `EnsureMissingTablesAsync` trong [DatabaseExtensions.cs](../backend/src/Internship.Api/Extensions/DatabaseExtensions.cs) tự tạo các bảng còn thiếu trên DB cũ khi khởi động mà không ảnh hưởng dữ liệu có sẵn.
- **Pipeline Hybrid RAG hiệu năng cao (`backend/src/Internship.Application/Services/Rag/`):**
  - `VietnameseText`: chuẩn hóa bỏ dấu tiếng Việt, tách âm tiết, lọc hư từ, giữ số (`70`, `110`, `72`...).
  - `QueryExpander`: nhận diện ý định giao tiếp (`Greeting`, `Thanks`, `Capabilities`, `Question`), viết lại câu hỏi nối tiếp đa lượt dựa trên lượt hỏi trước (`"Còn TTTN thì sao?"` → nối ngữ cảnh `"Điều kiện tín chỉ"`), mở rộng từ đồng nghĩa/viết tắt chuyên ngành hai chiều (`ttcs`/`tttn`/`gvhd`/`gvpb`/`ntd`/`mst`/`offer`/`mentor`/`hr`/`cv`/`rubric`/`nda`/`qr`/`blockchain`...).
  - `TextChunker`: chia đoạn sắc nét theo mục/điều khoản (`ChunkTargetChars = 650`, `ChunkMaxChars = 1.100`, gối đầu `120` ký tự), bảo toàn tiêu đề mục (`Điều 1...`) để định vị chính xác trích dẫn và tăng độ sắc nét vector HNSW (~47–48 vector cho 16 tài liệu).
  - `LocalHashingEmbeddingProvider` (`local-hash-v2-1024`): vector 1.024 chiều kết hợp **unigram + bigram âm tiết + character 4-gram** (chịu lỗi chính tả/biến thể từ), chuẩn hóa L2, chạy hoàn toàn offline/miễn phí. Có sẵn `OpenAiCompatibleEmbeddingProvider` và `OpenAiCompatibleChatProvider` (cấu hình trong `appsettings.json`) để nâng cấp khi cần.
  - `Bm25Scorer`: chấm điểm **Okapi BM25** (`k1 = 1.5, b = 0.75`) có trọng số riêng cho tiêu đề (`×2,2`), tên mục (`×1,5`), bigram (`×1,2–1,4`) và từ đồng nghĩa (`×0,55`).
  - `KnowledgeRetriever` + `RagQueryCache`: truy xuất lai **Dense HNSW (Qdrant, pool=20) + Sparse Okapi BM25**, trộn bằng **Reciprocal Rank Fusion (`RRF k = 60`)**, chấm lại bằng **Reranker đa tín hiệu** (Cosine + BM25 + Coverage + RRF + Phrase/Bigram/Number/Title Boost + cổng chống đồng âm tiếng Việt ngoài phạm vi như *"giá vàng"* vs *"đánh giá"*), ngưỡng `MinScore = 0.28`, `top_k = 5`. Kết quả được cache theo phiên bản (`CacheSeconds = 60`, tự vô hiệu hóa ngay khi kho tri thức thay đổi) cùng bộ đo telemetry hit/miss/độ trễ trung bình.
  - `AnswerComposer`: tổng hợp câu trả lời tiếng Việt tự nhiên theo vai trò (Giáo vụ, NTD, GV, SV, Khách), khử câu trùng lặp bằng **Jaccard (≥ 0,62)**, giữ grounded 100% theo trích dẫn `[n]` và sinh danh sách **câu hỏi nối tiếp động (`FollowUpSuggestions`)** theo ngữ cảnh.
- **Truy vấn nghiệp vụ chuyên sâu theo phân quyền ([ChatBusinessContext.cs](../backend/src/Internship.Application/Services/Rag/ChatBusinessContext.cs)):**
  - `CompanyMember` (**trọng tâm nâng cấp**): trạng thái xác thực MST doanh nghiệp, đội ngũ HR/Mentor, chi tiết tin tuyển dụng kèm **số suất còn lại & hạn nộp**, ứng viên theo trạng thái & **Offer đang chờ phản hồi trong hạn 72 giờ**, cảnh báo **thực tập sinh chưa gán Mentor**, **nhật ký tuần chờ Mentor xác nhận**, và **sinh viên bước vào cửa sổ 7 ngày đánh giá cuối kỳ**; chặn tuyệt đối hỏi dữ liệu doanh nghiệp khác (`guard`).
  - `Guest`: đợt đang mở, tra cứu tin tuyển dụng công khai **có bộ lọc từ khóa / hình thức làm việc (`Remote`/`Hybrid`/`Onsite`) / `TTCS`/`TTTN`**; chặn hỏi hồ sơ/điểm cá nhân.
  - `Student`: tín chỉ, điều kiện TTCS/TTTN, trạng thái hồ sơ, nhật ký tuần & hạn báo cáo, điểm đã công bố, đơn ứng tuyển, chứng nhận của **chính SV đó**; chặn hỏi điểm/hồ sơ SV khác.
  - `Lecturer`: số lượng SV hướng dẫn/phản biện, cảnh báo chậm tiến độ ≥ 2 tuần (BR-24), nhật ký & báo cáo chờ duyệt, hạn chấm của **chính GV đó**.
  - `Admin`: thống kê hồ sơ/DN/tin/yêu cầu chờ duyệt, trạng thái chứng nhận & số ví `ISSUER_ROLE`.
- **Quản trị kho tri thức & 16 tài liệu mẫu ([KnowledgeBaseService.cs](../backend/src/Internship.Application/Services/KnowledgeBaseService.cs), [KnowledgeBaseSeeder.cs](../backend/src/Internship.Infrastructure/Persistence/KnowledgeBaseSeeder.cs)):**
  - Endpoint `/api/admin/kb/documents` (GET/POST/PUT/PATCH/DELETE), `/documents/upload` (PDF qua `PdfPig`, DOCX OpenXML giữ heading, Markdown, TXT ≤ 20 MB), `/reindex`, `/search?q=&role=`, và **`GET /api/admin/kb/stats`** (trả sức khỏe Qdrant HNSW, số vector, model embedding, cache hit/miss, độ trễ TB).
  - Seed idempotent **16 tài liệu mẫu tiếng Việt chuyên sâu** (bổ sung mạnh cho nhóm Nhà tuyển dụng & Mentor):
    1. *Quy chế Thực tập Công sở & Thực tập Tốt nghiệp (Khoa CNTT)*
    2. *Hướng dẫn đăng ký thực tập, nộp nhật ký & báo cáo cuối*
    3. *Hướng dẫn Giảng viên hướng dẫn & Phản biện*
    4. *Hướng dẫn Doanh nghiệp đăng tin, phỏng vấn & đánh giá*
    5. *Cẩm nang Mentor doanh nghiệp: Tiếp nhận, xác nhận nhật ký & đánh giá thực tập sinh*
    6. *Quy trình đăng tin tuyển dụng, phỏng vấn & gửi Offer cho Nhà tuyển dụng*
    7. *Chính sách hợp tác doanh nghiệp, quyền lợi đối tác & bảo mật NDA*
    8. *FAQ Nhà tuyển dụng: Xử lý hủy Offer, đổi Mentor & mở khóa phiếu chấm*
    9. *Bộ biểu mẫu chuẩn dành cho Sinh viên & Doanh nghiệp*
    10. *Tiêu chí & Rubric chấm điểm chi tiết (Doanh nghiệp, GVHD, GVPB)*
    11. *Hướng dẫn chuẩn bị CV, phỏng vấn & kỹ năng làm việc tại doanh nghiệp*
    12. *Hướng dẫn xác minh chứng nhận số trên Blockchain*
    13. *Quy trình cấp, thu hồi chứng nhận & quản lý ví ISSUER_ROLE*
    14. *Quy định về đổi nơi thực tập, tạm hoãn, hủy đăng ký & xử lý kỷ luật*
    15. *Lịch trình mẫu & các mốc thời gian quan trọng trong học kỳ thực tập*
    16. *Hướng dẫn sử dụng Cổng Thực tập số & khắc phục sự cố thường gặp*

#### 3.5 Frontend — Toàn bộ màn hình TV1 đã kết nối API thật
- **Trang xác minh công khai (`/xac-minh` và `/verify?recordId=...`) — [PublicPages.tsx](../frontend/src/features/public/PublicPages.tsx):** nhận cả tham số `code` và `recordId`, tự tra cứu on-chain khi mở từ QR, quét QR bằng camera, tải file gốc đối chiếu SHA-256, hiển thị Đợt thực tập, Địa chỉ hợp đồng, link giao dịch Polygonscan Amoy, và lý do thu hồi (nếu có).
- **Quản lý chứng nhận & ví phát hành (`/app/chung-nhan`) — [AdminPages.tsx](../frontend/src/features/admin/AdminPages.tsx):** quản lý ví `ISSUER_ROLE` (cấp/thu hồi), bảng chứng nhận kèm mã chứng nhận, mã băm, link Polygonscan Amoy, lý do lỗi + số lần thử lại (`failureReason`, `retryCount`), nhãn "Đã thay thế" (`replacedBy`), nút **Xử lý hàng đợi**, **Cấp cả đợt**, cấp chọn nhiều/đơn lẻ, **Thu hồi & cấp lại**, tải file chứng nhận, và khu vực ghi mã băm báo cáo cuối / phiếu đánh giá (BC-04).
- **Chứng nhận của Sinh viên (`/app/chung-nhan-cua-toi`) — [StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx):** hiển thị mã chứng nhận, mã băm, link Polygonscan Amoy, mã QR SVG, nút **Tải file chứng nhận** gốc, **Sao chép link chia sẻ**, in chứng nhận và ghi chú thay thế nếu bị thu hồi.
- **Widget RAG Chatbot — [ChatbotWidget.tsx](../frontend/src/features/chatbot/ChatbotWidget.tsx):** gắn trên cả `PublicLayout` (Khách) và `AppLayout` (4 vai trò đăng nhập); hiển thị trích dẫn `[n] tài liệu – mục`, **câu hỏi gợi ý nối tiếp động** sau mỗi câu trả lời, **nhãn động cơ & độ trễ trực tiếp** (`Hybrid RAG · Qdrant HNSW · 11.14ms` / `1.15ms · cache`), tự khôi phục phiên và lịch sử hội thoại khi tải lại trang (F5), nút **Phiên mới**, tự tạo phiên mới nếu gặp `409` khi chuyển từ Khách sang đăng nhập.
- **Quản trị kho tri thức (`/app/tri-thuc-chatbot`) — [AdminKnowledgePage.tsx](../frontend/src/features/admin/AdminKnowledgePage.tsx):** bảng 16 tài liệu kèm số đoạn thật & thời gian chỉ mục, **thẻ giám sát Vector DB (`Qdrant HNSW · Healthy · số vector`)** và **thanh telemetry hiệu năng** (tên collection `internship_kb_chunks`, model `local-hash-v2-1024`, Hybrid Dense+BM25+RRF, cache hit/miss, độ trễ TB), thêm/sửa, tải tệp `.pdf/.docx/.md/.txt` ≤ 20 MB, ẩn/hiện, xóa (có xác nhận), **Đánh chỉ mục lại**, và thẻ **Thử truy xuất** theo từng vai trò.

---

### 4. Kết quả kiểm thử chuyên sâu (4 tầng)

#### 4.1 Tổng hợp các bộ kiểm thử
| Tầng kiểm thử | Phạm vi & công cụ | Số lượng | Kết quả |
|---|---|---:|---|
| **Tầng 1 — Smart Contract** | Hardhat (`InternshipRegistry.test.js`: AccessControl, issue, revoke, verify, legacy ABI compat) | 34 | ✅ **34/34 PASS** |
| **Tầng 2 — Backend Unit Test** | xUnit (`BlockchainServiceTests`: 17; `TextProcessingTests` + `RagChatServiceTests`: 33 — gồm atomic revoke, batch notify, verify projection, corpus cache invalidation, BM25, QueryExpander, Multi-turn, Cache, Employer context, 4-role Privacy Guard, Unpublished Score Guard, Homonym Guard) | 50 | ✅ **50/50 PASS** (trong **101/101** toàn solution) |
| **Tầng 3 — API E2E Acceptance** | [acceptance_tv1.py](../backend/tests/e2e/acceptance_tv1.py) chạy trực tiếp trên **Polygon Amoy + Qdrant HNSW** (§15.9 + §16.4 + 3 case bổ sung) | 11 | ✅ **11/11 PASS** |
| **Tầng 4 — Deep Full-Stack Browser E2E** | Playwright điều khiển Frontend build thật ↔ Backend API ↔ **Qdrant HNSW** ↔ SQL Server ↔ **Polygon Amoy thật** (cả 5 vai trò, Multi-turn, Cache, NTD sâu, Blockchain) | 15 | ✅ **15/15 PASS** |
| **Build & Static Check** | `dotnet build`, `tsc -b`, `oxlint` (0 warn/0 err file TV1), `vite build` | — | ✅ **Sạch (0 error)** |

#### 4.2 Chi tiết 13 kịch bản kiểm thử E2E chuyên sâu (Trình duyệt ↔ Backend ↔ Polygon Amoy)

Môi trường chạy: Frontend (`vite preview`) ↔ Backend `.NET 10` (cấu hình thật từ `dotnet user-secrets`) ↔ SQL Server 2022 (DB tạm `Internship_DeepE2E`, đã xóa sạch sau khi chạy) ↔ Hợp đồng `0xE0454e4131E3e579e899E355371E3E7578180ef1` trên **Polygon Amoy Testnet (`chainId 80002`)**.

##### A. Phân hệ Blockchain (8/8 PASS trên Polygon Amoy thật)
| Mã | Kịch bản & quy tắc kiểm chứng | Thao tác thực tế | Bằng chứng & kết quả | KQ |
|---|---|---|---|---|
| **E2E-BC-01** | **BR-17 (Negative):** Chặn cấp khi chưa đủ điều kiện | Gọi cấp cho 3 hồ sơ: `Grading`, `Passed` chưa công bố, `Passed` chưa khóa | Cả 3 đều bị từ chối **`409 Conflict`** | ✅ |
| **E2E-BC-02** | **BR-21 / AD-12:** Quản lý ví `ISSUER_ROLE` qua UI | Giáo vụ cấp quyền ví `0x67151f22…` qua dialog UI (gọi `setIssuer` on-chain Amoy) + thử cấp trùng | Ví hiện badge **Đang hoạt động** trên UI; cấp trùng bị chặn **`409`** | ✅ |
| **E2E-BC-03** | **BR-20 / BR-19:** Cấp cả đợt + chống trùng + Xử lý hàng đợi trên UI | Bấm **Cấp cả đợt** → thử cấp trùng → bấm **Xử lý hàng đợi** | `Queued → Confirmed` trên Amoy, tx [`0xf615af3f…1d15e4`](https://amoy.polygonscan.com/tx/0xf615af3fa1dcee6e061cb68d4b67450a18a702635486036dcebb4bd81f1d15e4); cấp trùng `409`; SV nhận thông báo `CertificateIssued` | ✅ |
| **E2E-BC-04** | **BR-18:** Không PII trên chuỗi + SV xem QR, Polygonscan, tải file gốc & phân quyền tải | `sv001` mở `/app/chung-nhan-cua-toi`, bấm **Tải file chứng nhận**; `sv002` thử tải cùng file | Có QR SVG + link Polygonscan; `SHA-256(file) === dataHash` on-chain; `recordId` không chứa PII; `sv002` tải bị chặn **`403`** | ✅ |
| **E2E-BC-05** | **§15.9 BC-01 & BC-02:** Xác minh công khai trên UI (`/verify` & `/xac-minh`) | Khách mở `/verify?recordId=…` → upload file gốc → sửa 1 ký tự (`8.5→9.5`) → mở mã lạ `fff…` | QR tự tra cứu **Valid** (hiện tên SV, hợp đồng, link tx); file gốc **Valid**; sửa 1 ký tự **Mismatch** (không lộ tên SV); mã lạ **NotFound** | ✅ |
| **E2E-BC-06** | **§15.9 BC-03:** Ví không có `ISSUER_ROLE` gọi `issue` trên Amoy | Ví ngẫu nhiên `0x41B9817f…` (`hasRole=false`) gọi `issue` lên contract Amoy | Bị contract revert **`AccessControlUnauthorizedAccount`** | ✅ |
| **E2E-BC-07** | **BR-19 / §15.9 BC-04:** Chặn mở khóa điểm + Thu hồi & Cấp lại trên UI | Thử mở khóa điểm khi còn bản hiệu lực → bấm **Thu hồi** (kèm cấp lại) → bấm **Xử lý hàng đợi** → xác minh cả 2 bản trên UI | Mở khóa bị chặn **`409`**; bản cũ **Revoked** (hiện lý do thu hồi & nhãn "Đã thay thế"); bản mới **Confirmed** tx [`0xad02688c…7b66fe2`](https://amoy.polygonscan.com/tx/0xad02688c698f2664076b58ff3299f6b6efd2c46321118dc9a6c14577c7b66fe2) xác minh **Valid**; SV nhận `CertificateRevoked` | ✅ |
| **E2E-BC-08** | **BC-04:** Ghi mã băm báo cáo cuối & phiếu đánh giá lên Amoy qua UI | Bấm **Ghi hash Báo cáo** & **Ghi hash Phiếu DN** cho `sv001` → bấm **Xử lý hàng đợi** | Cả 2 **Confirmed** trên Amoy & hiển thị trên UI: FinalReportHash tx [`0x340b7375…285357`](https://amoy.polygonscan.com/tx/0x340b7375a464e719464bf7c0b5f31c04198436a17e21ada5ae9010339a285357), EvaluationHash tx [`0xcd8662ea…2aafb83`](https://amoy.polygonscan.com/tx/0xcd8662eae41731bbb85b2d027f2f9854dccabc116a8433a1eb05f577f2aafb83) | ✅ |

##### B. Phân hệ RAG Chatbot & Quản trị Kho tri thức (5/5 cụm kịch bản PASS qua đủ 5 vai trò)
| Mã | Kịch bản & quy tắc kiểm chứng | Thao tác thực tế | Bằng chứng & kết quả | KQ |
|---|---|---|---|---|
| **E2E-RAG-01** | **Admin KB UI:** CRUD + Upload `.md` + Thử truy xuất lọc quyền + Reindex | Trên `/app/tri-thuc-chatbot`: tạo tài liệu chỉ dành cho SV (`1.500.000đ`), upload file `.md` (NDA, công khai), thử truy xuất vai trò Khách vs SV, bấm **Đánh chỉ mục lại** | Tổng 8 tài liệu lập chỉ mục thành công; thử truy xuất Khách **không thấy** tài liệu SV, SV **thấy đúng**; reindex `200` | ✅ |
| **E2E-RAG-02** | **Chatbot Khách (`/`):** Tài liệu công khai + file upload + chặn tài liệu nội bộ & dữ liệu cá nhân | Hỏi về NDA (file vừa upload), hỏi chi phí đi lại (tài liệu chỉ SV), hỏi điểm `sv001` | NDA trả lời có trích dẫn; tài liệu SV trả `no-info`; hỏi điểm `sv001` bị chặn (`chỉ được xem thông tin công khai`) | ✅ |
| **E2E-RAG-03** | **Chatbot Sinh viên (§16.4 RAG-01/02/03) + F5 giữ lịch sử + Bảo mật 403/409** | `sv001` hỏi điều kiện TTTN, chi phí đi lại, điểm bản thân, điểm `sv002`, giá vàng SJC; nhấn F5 kiểm tra lịch sử; kiểm tra bảo mật API chéo phiên | Đúng `110 tín chỉ` + trích dẫn Quy chế, đúng `1.500.000đ`, đúng điểm `8,5`, chặn hỏi `sv002`, giá vàng trả `no-info` gợi ý Giáo vụ; F5 khôi phục nguyên lịch sử; `sv002` đọc phiên `sv001` → **`403`**, Admin đọc → **`200`**, dùng lại phiên Khách sau login → **`409`**, SV vào Admin KB → **`403`** | ✅ |
| **E2E-RAG-04** | **§16.4 RAG-04:** Giáo vụ ẩn/hiện/xóa tài liệu qua UI | Bấm **Ẩn** Quy chế → SV hỏi công thức điểm → bấm **Hiện** → SV hỏi lại → bấm **Xóa** 2 tài liệu test (xác nhận confirm dialog) | Khi ẩn **không còn trích dẫn** Quy chế; bật lại trích dẫn bình thường; sau xóa sạch còn đúng 6 tài liệu mẫu | ✅ |
| **E2E-RAG-05** | **Chatbot 3 vai trò còn lại qua UI:** Giáo vụ, Giảng viên, Nhà tuyển dụng | Đăng nhập lần lượt `admin`, `gv001`, `hr@fpt-demo.vn` và hỏi trên `ChatbotWidget` | Giáo vụ thấy tài liệu `ISSUER_ROLE` + thống kê; GV thấy đúng **4 sinh viên hướng dẫn**; NTD thấy đúng **hạn phản hồi Offer 72 giờ** kèm trích dẫn | ✅ |

##### C. Kết quả E2E chuyên sâu đợt tối ưu Qdrant HNSW + Hybrid RAG + Nhà tuyển dụng (15/15 Browser E2E + 11/11 API E2E PASS)

Môi trường chạy: Frontend (`vite preview` cổng `5174`) ↔ Backend `.NET 10` ↔ **Qdrant v1.13.4 HNSW** (`localhost:6333`, collection `internship_kb_chunks`, `48` vector từ `16` tài liệu, `local-hash-v2-1024`) ↔ SQL Server 2022 ↔ **Polygon Amoy Testnet (`chainId 80002`, block `55532490`)**.

| Nhóm kiểm thử | Kết quả đo thực tế | Trạng thái |
|---|---|---|
| **Hiệu năng truy xuất Qdrant HNSW + Cache** | Truy xuất lai lần đầu (Qdrant HNSW + BM25 + RRF + Rerank): **`11,14 – 15,34 ms`**; truy vấn lặp lại qua Versioned Cache: **`1,15 ms`**; hiển thị live badge `Hybrid RAG · Qdrant HNSW · ...ms · cache` trên `ChatbotWidget` | ✅ PASS |
| **Giao tiếp tự nhiên & Multi-turn** | `"Xin chào!"` → `mode=greeting` kèm 3 gợi ý động; `"Điều kiện tín chỉ TTCS là gì?"` (70 tín chỉ) → `"Còn TTTN thì sao?"` → tự nối ngữ cảnh trả đúng **110 tín chỉ** qua Qdrant (`11,14 ms`) | ✅ PASS |
| **Nhà tuyển dụng (`hr@fpt-demo.vn`) chuyên sâu** | Hỏi tình hình doanh nghiệp → trả đúng `FPT Software Việt Nam`, tin đang mở + suất còn lại, Offer đang chờ 72h, TTS thiếu Mentor & nhật ký tuần chưa duyệt (`15,34 ms`); hỏi FAQ hủy Offer & Chính sách NDA → trích dẫn đúng bộ tài liệu NTD mới; hỏi `"ứng viên của doanh nghiệp khác"` → chặn (`mode=guard`) | ✅ PASS |
| **Giảng viên (`gv001`) & Sinh viên (`sv001`)** | GV tra cứu Rubric chấm phản biện có trích dẫn; SV xem đúng điểm của mình, chặn xem `sv002` (`guard`), chặn `"Giá vàng hôm nay bao nhiêu một chỉ?"` (`no-info` sau khi vá cổng đồng âm RRF), F5 giữ nguyên lịch sử hội thoại | ✅ PASS |
| **Admin KB (`/app/tri-thuc-chatbot`)** | Hiển thị đủ **16 tài liệu**, thẻ `QDRANT · internship_kb_chunks · Healthy`, model `local-hash-v2-1024`, bộ đếm cache hit/miss & thử truy xuất tài liệu NTD thành công | ✅ PASS |
| **Blockchain Amoy (`/app/chung-nhan-cua-toi` & `/xac-minh`)** | **11/11 API E2E** (block `55532490`, tx `0x3f18444e…`, cấp/thu hồi/cấp lại `0x7639c318…`, BR-19 `409`, phân quyền tải `403`) + UI Sinh viên & trang xác minh công khai `/xac-minh?id=6c5ecb5155f5…` xác nhận **Hợp lệ** trực tiếp từ Polygon Amoy | ✅ PASS |

---

### 5. Các lỗi thực tế đã phát hiện và khắc phục trong quá trình kiểm thử

Quá trình kiểm thử & kiểm toán chuyên sâu (on-chain Amoy + Qdrant HNSW + failover + bảo mật + trình duyệt thực tế) đã phát hiện và xử lý triệt để **20 lỗi quan trọng**:

1. **Gateway Nethereum thiếu `GasLimit`:** trước đây gửi giao dịch với gas mặc định `21,000` khiến node EVM từ chối (`Transaction requires at least 21572 gas`) → đã truyền `Blockchain:GasLimit` (`250,000`) và kiểm tra `receipt.Status == 1`.
2. **Gateway Nethereum giải mã `getRecord` lỗi:** `RecordOutput` thiếu `[FunctionOutput]` và `[Parameter]` khiến mọi truy vấn xác minh on-chain ném ngoại lệ → đã sửa đúng ABI.
3. **Phí gas EIP-1559 khi deploy trên Polygon Amoy:** base fee trên Amoy vượt ước lượng mặc định khiến tx kẹt mempool → đã bổ sung tự động nâng đệm phí và quản lý nonce trong `scripts/deploy.js`.
4. **Frontend gọi sai đường dẫn quản lý ví phát hành (404):** `api.ts` gọi `/admin/issuers` thay vì `/certificates/issuers` → đã sửa đúng endpoint.
5. **Frontend `mapCertificate` đọc sai tên trường (trống mã chứng nhận & mã băm):** đọc `recordIdHex`/`dataHashHex` trong khi API trả `recordId`/`dataHash` → đã sửa và bổ sung đầy đủ `failureReason`, `retryCount`, `replacedBy`, `chainId`, `contractAddress`.
6. **Ghi mã băm báo cáo/phiếu chấm (BC-04) trên FE chỉ mô phỏng cục bộ:** đã nối về `POST /api/certificates/anchor/{id}/{type}` và hiển thị dữ liệu thật từ DB.
7. **`mapVerifyApiResponse` hỏng cột Loại thực tập & gắn nhầm badge khi `NotFound`:** đã sửa tách `periodName` / `internshipType` và không dựng `certificate` giả khi không tìm thấy.
8. **Lệch đường dẫn QR (`/verify?recordId=` vs `/xac-minh?code=`):** đã hỗ trợ cả 2 route và cả 2 query param (kể cả khi quét camera QR), tự tra cứu ngay khi mở link.
9. **BR-19 & quyền tải file chứng nhận:** chặn mở khóa điểm khi còn chứng nhận hiệu lực (`409`), tự liên kết `replaced_by` khi cấp lại, và siết phạm vi tải file cho GV/DN/SV.
10. **Race condition đăng xuất nhầm khi chuyển trang nhanh:** thêm kiểm tra `if (!mounted) return;` trước `api.logout()` trong `store.tsx`.
11. **Độ khớp truy xuất câu hỏi gợi ý của Nhà tuyển dụng:** chuẩn hóa mục "thời hạn phản hồi Offer (72 giờ)" trong tài liệu hướng dẫn DN để câu hỏi gợi ý luôn đạt ngưỡng và trích dẫn chính xác.
12. **RRF khuếch đại nhiễu đồng âm tiếng Việt (`RAG-03` *"Giá vàng hôm nay bao nhiêu một chỉ?"*):** khi không lọc `bm25 > 0` và `dense >= 0.08` trước khi xếp hạng RRF, âm tiết đơn `"gia"` (trong *"giá vàng"*) khớp ngẫu nhiên với *"đánh giá"* và nhận thêm điểm RRF miễn phí vượt ngưỡng `0.28` → đã lọc ứng viên RRF có tín hiệu dương, nhân `rrfNorm` với độ phủ từ khóa, thêm **cổng chống đồng âm 1 âm tiết** và unit test hồi quy `Out_of_scope_vietnamese_homonyms_return_no_info`.
13. **Độ mịn phân đoạn vector Qdrant:** kích thước mục tiêu ban đầu `1.600` ký tự gộp cả tài liệu vào 1 vector duy nhất → điều chỉnh `ChunkTargetChars = 650` (`ChunkMaxChars = 1.100`, overlap `120`) giúp 16 tài liệu tách thành **47–48 vector theo đúng mục/điều khoản**, tăng sắc nét truy xuất HNSW và hiển thị chính xác tên mục trong trích dẫn.
14. **Tính nguyên tử của `RevokeAsync(reissue: true)` trong `BlockchainService`:** trước đây tạo bản chứng nhận mới vào DB trước khi gọi `chain.RevokeAsync` nên nếu RPC lỗi có thể sinh bản ghi mồ côi → đã chuyển sang kiểm tra BR-17 trước, gọi `chain.RevokeAsync` trên chuỗi trước, chỉ lưu bản mới & cập nhật bản cũ trong 1 lần `SaveChangesAsync` duy nhất (có unit test hồi quy `Revoke_with_reissue_is_atomic_when_chain_revoke_fails`).
15. **Kiểm tra trùng ví không phân biệt hoa/thường & chặn thu hồi ví 2 lần:** chuẩn hóa so sánh chữ thường trong `GrantIssuerAsync` và ném `409 Conflict` khi gọi `RevokeIssuerAsync` lên ví đã thu hồi.
16. **Siết chặt Privacy Guard trên cả 4 vai trò không phải Admin (`ChatBusinessContext`):** bổ sung từ khóa `"thực tập sinh"`, `"tin tuyển"`, `"dữ liệu"`, `"chứng nhận"`, chặn Khách hỏi `"điểm/hồ sơ của tôi"` (nhắc đăng nhập), chặn Giảng viên hỏi `"tất cả sinh viên"`/`"sinh viên khác"`, và chặn Nhà tuyển dụng hỏi dữ liệu công ty khác hoặc MSSV lạ không thuộc doanh nghiệp mình.
17. **Đồng bộ Qdrant khi Admin chỉ đổi `Category` tài liệu (`KnowledgeBaseService.UpdateAsync`):** đưa `Category` vào danh sách trường theo dõi thay đổi để cập nhật payload Qdrant và vô hiệu hóa cache tức thì.
18. **Đồng bộ kiểm tra `isScoreLocked` (BR-17) trên Frontend (`/app/chung-nhan`):** bổ sung ánh xạ `scoreLocked` vào `Internship` (`types.ts`/`store.tsx`) để danh sách đủ điều kiện cấp chứng nhận chỉ hiện hồ sơ đã Đạt + công bố + khóa điểm.
19. **Loại bỏ `window.alert` & trạng thái cũ trên UI TV1:** trang `/xac-minh` hiển thị thông báo lỗi inline chuẩn (`role="alert"`) khi nhập mã hex sai định dạng; `ChatbotWidget` xóa sạch `followUps`/`engineMeta` khi chuyển vai trò/khôi phục phiên; `AdminKnowledgePage` làm mới thống kê Qdrant ngay sau khi bật/ẩn tài liệu.
20. **Tự động khởi chạy Qdrant trong `run.sh`:** bổ sung `start_qdrant` (chờ `/readyz`, fallback an toàn sang SQL nếu Docker không sẵn sàng) và dừng cùng `sqlserver` khi chạy `./run.sh stop`.

> **Kiểm chứng chịu lỗi (Failover & Security Audit trên DB thật `Internship`):** đã kiểm tra thực tế dừng container `internship-qdrant` → Chatbot tự động chuyển sang `sqlserver-fallback` trả lời chính xác 100% (0 lỗi 5xx), bật lại Qdrant → tự động phục hồi `vectorBackend="qdrant"` với đủ `47` vector; kiểm tra RBAC (`401`/`403`), phiên chéo (`403`/`409`), input biên/XSS/SQLi (`400`/`no-info`), và 0 `pageerror` / 0 `HTTP 5xx` trên toàn bộ trang TV1.

---

### 5.1 Đợt nâng cấp 2 — Tích hợp Gemini AI, 36 tài liệu KB (Markdown nhúng), Chuẩn hóa Viết tắt sâu & Benchmark 20 Kịch bản

Sau khi tích hợp Gemini API key (`appsettings.Development.local.json`, đã `.gitignore`), phân hệ RAG Chatbot được nâng cấp toàn diện theo 4 trục:

1. **Native Gemini LLM & Embedding ([GeminiProviders.cs](../backend/src/Internship.Infrastructure/Rag/GeminiProviders.cs), [DependencyInjection.cs](../backend/src/Internship.Infrastructure/DependencyInjection.cs)):**
   - Tích hợp `GeminiChatProvider` (`gemini-3.5-flash-lite` với `thinkingLevel = "minimal"` giúp giảm độ trễ từ ~8,22s xuống **~0,89s**, tự fallback nếu model cũ như `gemini-2.5-flash` trả 404, truyền key qua header `x-goog-api-key`) và `GeminiEmbeddingProvider` (`gemini-embedding-001`, 768 chiều, phân tách `RETRIEVAL_DOCUMENT` / `RETRIEVAL_QUERY`, cache vector truy vấn).
   - Bổ sung hiệu chỉnh điểm cosine neural (`CalibrateDense`, ngưỡng sàn `0.55`) trong [KnowledgeIndexer.cs](../backend/src/Internship.Application/Services/Rag/KnowledgeIndexer.cs), cache câu trả lời LLM không trạng thái trong [RagQueryCache.cs](../backend/src/Internship.Application/Services/Rag/RagQueryCache.cs) và chuẩn hóa trích dẫn gộp `[1, 2]` → `[1] [2]` trong [RagChatService.cs](../backend/src/Internship.Application/Services/RagChatService.cs).
2. **Mở rộng Kho tri thức lên 36 tài liệu chuyên sâu ([KnowledgeBaseSeeder.cs](../backend/src/Internship.Infrastructure/Persistence/KnowledgeBaseSeeder.cs), `KbMarkdown/*.md`):**
   - Bổ sung từ điển viết tắt/không dấu/teencode trong [QueryExpander.cs](../backend/src/Internship.Application/Services/Rag/QueryExpander.cs) (`sv`, `cntt`, `khmt`, `tcnh`, `sptin`, `hd`, `tt`, `qt`, `kn`, `pv`, `thuctap`, `baocao`, `dongthap`, `cantho`, `tui buoonf`…) và kết hợp 26 tài liệu cốt lõi với **10 tài liệu Markdown độc lập nhúng tài nguyên (`EmbeddedResource`)** trong `backend/src/Internship.Infrastructure/Persistence/KbMarkdown/` có frontmatter YAML chuẩn: Từ điển viết tắt & quy đổi chuyên ngành, Định hướng Sư phạm/Kinh tế/TCNH/Ngôn ngữ, Cẩm nang đề xuất DN tự liên hệ, Chính sách phụ cấp/hợp đồng/bảo hiểm, Mẫu Đề cương TTTN & Biểu mẫu chi tiết, Mẫu Email ứng tuyển & phản hồi Offer 72h, Kỹ năng phỏng vấn STAR/CV ATS/Portfolio, Cẩm nang GVHD chấm Rubric (BR-24), Hướng dẫn Doanh nghiệp HR & Mentor, và Quy trình vận hành hệ thống & giám sát RAG cho Giáo vụ.
3. **Động cơ Đề xuất Công ty & Vị trí Thực tập Thông minh ([ChatBusinessContext.cs](../backend/src/Internship.Application/Services/Rag/ChatBusinessContext.cs)):**
   - Khi Khách hoặc Sinh viên hỏi gợi ý/đề xuất/tư vấn nơi thực tập, hệ thống tự động chấm điểm đa tín hiệu các tin tuyển dụng đang mở thuộc doanh nghiệp đã xác thực MST: khớp **chuyên ngành (`Major`)**, **kỹ năng (`Skills`)**, **điều kiện tín chỉ TTCS/TTTN**, **hình thức làm việc (`Remote`/`Hybrid`/`Onsite`)**, **khu vực địa lý** (Đồng Tháp, Cần Thơ, TP.HCM, Hà Nội, Quốc tế), **mức phụ cấp** và **chỉ tiêu còn lại**, trả kèm *"lý do phù hợp"* cho tối đa 5 vị trí nổi bật (vẫn giữ nguyên cổng chặn ngoài phạm vi với câu hỏi thời tiết/giá vàng).
4. **Báo cáo Phân tích Nâng cao, Tối ưu RAG & Bộ Kiểm tra Chuyên sâu 20 Kịch bản ([KnowledgeBaseService.cs](../backend/src/Internship.Application/Services/KnowledgeBaseService.cs), [AdminKnowledgePage.tsx](../frontend/src/features/admin/AdminKnowledgePage.tsx), [BaoCao_DanhGia_RAG_Chatbot.md](BaoCao_DanhGia_RAG_Chatbot.md)):**
   - Bổ sung `GET /api/admin/kb/analytics` (tổng hợp phiên theo 5 vai trò, tỷ lệ `Grounded %`, tỷ lệ `Cache Hit %`, phân bổ tài liệu theo loại, câu hỏi gần đây) và `POST /api/admin/kb/benchmark` chạy kiểm tra tự động **20 kịch bản** bao phủ 5 vai trò, viết tắt sâu, không dấu, smalltalk teencode, đề xuất công ty, chặn bảo mật NTD/GV, chống Prompt Injection, hội thoại nhiều lượt và từ chối ngoài phạm vi (đạt **20/20 — 100%**, `avg = 346,06 ms` trên Qdrant 768d).
   - Xem chi tiết số liệu đối chiếu Trước/Sau tối ưu (30 ca stress test thực tế đạt **30/30 — 100%**, giảm `P50` 29.4% / `P95` 40.4%, cache hit `1.17 ms`) tại [BaoCao_DanhGia_RAG_Chatbot.md](BaoCao_DanhGia_RAG_Chatbot.md).

---

### 5.2 Đợt tối ưu hiệu năng chuyên sâu Backend, Index & Frontend Bundle (TV1 Nhóm trưởng: Blockchain/RAG & Thực tập)

Nhằm giảm độ trễ truy vấn DB/on-chain, tránh tải dư dữ liệu lớn vào RAM và tối ưu kích thước bundle Frontend cho hệ thống khi dữ liệu tăng trưởng:

1. **Blockchain (`BlockchainService.cs` & `AppDbContext.cs`):**
   - `VerifyAsync` & `VerifyRecordAsync`: kiểm tra trạng thái chuỗi (`chain.GetAsync`) trước; **bỏ qua hoàn toàn truy vấn SQL JOIN 5 bảng** khi kết quả là `NotFound` hoặc `Mismatch` (lúc metadata vốn bị ẩn). Đo thực tế `GET /api/public/verify/0...`: `P50` giảm từ **306,40 ms → 214,86 ms** (`-29,9%`), `avg` giảm **302,58 ms → 247,49 ms**.
   - `ListAsync` & `DownloadAsync`: thay chuỗi `.Include(...)` 4 bảng bằng projection `.Select(...)` trực tiếp sang `CertificateDto` / quyền tải; `ProcessQueueAsync` nạp trước `Dictionary<InternshipId, StudentId>` trong 1 truy vấn thay cho `N` truy vấn lẻ.
   - Bổ sung composite index `IX_BlockchainRecords_InternshipId_RecordType_Status` tự khởi tạo an toàn trên SQL Server cũ qua `EnsureMissingIndexesAsync` ([DatabaseExtensions.cs](../backend/src/Internship.Api/Extensions/DatabaseExtensions.cs)).
2. **RAG Chatbot & KB Analytics ([KnowledgeBaseService.cs](../backend/src/Internship.Application/Services/KnowledgeBaseService.cs), [RagQueryCache.cs](../backend/src/Internship.Application/Services/Rag/RagQueryCache.cs), [KnowledgeIndexer.cs](../backend/src/Internship.Application/Services/Rag/KnowledgeIndexer.cs)):**
   - `StatsAsync`: gộp 2 lần `CountAsync` thành 1 truy vấn `GroupBy(IsActive)` (`avg`: **3,09 ms → 2,66 ms**, `-13,9%`).
   - `AnalyticsAsync`: thay thế việc nạp toàn bộ bảng `ChatSessions`/`ChatMessages` (`Content` + `CitationsJson`) vào RAM bằng truy vấn `GroupBy` SQL trực tiếp (chỉ tải tối đa 10 câu hỏi gần nhất) + bổ sung index `IX_chat_messages_Sender_CreatedAt` (**12,26 ms** với tổng hợp trực tiếp không phụ thuộc kích thước lịch sử chat).
   - `KnowledgeRetriever` + `RagQueryCache`: bổ sung cache snapshot corpus đã chuẩn hóa/tách từ sẵn (`IndexedChunkSnapshot`) gắn chung bộ đếm `_version` của `Invalidate()` — tự động xóa ngay khi thêm/sửa/ẩn/xóa tài liệu (xác minh bởi test mới `Corpus_cache_invalidates_immediately_when_document_is_hidden`).
   - Kiểm chứng end-to-end Chatbot LLM live (`gemini-3.5-flash-lite` + Qdrant `gemini-embedding-001` 768d): **20/20 (100%)** kịch bản benchmark; truy vấn LLM cache ấm giảm từ **1.550,62 ms → 0,86 ms** (`fromCache = true`, tổng phản hồi HTTP **5,40 ms**); `GET /api/admin/kb/search` đạt **1,05 ms**; **0** HTTP 5xx.
3. **Frontend Bundle & Code Splitting ([vite.config.ts](../frontend/vite.config.ts), [router.tsx](../frontend/src/app/router.tsx)):**
   - Kích hoạt tách chunk theo module (`vendor-react`, `vendor-ui`, `vendor-qr`) cùng `React.lazy` + `Suspense` cho các trang sau đăng nhập (`AdminKnowledgePage` chỉ **21,05 kB** / **6,12 kB** gzip, `AdminPages` **68,80 kB**).
   - Kích thước bundle khởi đầu `index-*.js` giảm từ **1.166 kB (`316 kB` gzip)** xuống **351,16 kB (`89,54 kB` gzip)** (`-69,9%` dung lượng thô, **-71,7%** gzip), xóa hoàn toàn cảnh báo chunk `> 500 kB`, build hoàn chỉnh trong **1,04 giây** với **0 cảnh báo**, **23** JS chunk phục vụ qua `vite preview` đều trả `200 OK`.

---

### 6. Sai khác có chủ đích so với BA v1.3

| Mục trong BA v1.3 | Thực tế triển khai | Lý do kỹ thuật |
|---|---|---|
| `pgvector` (PostgreSQL) | **Vector DB chuyên dụng Qdrant v1.13.4 (HNSW Cosine)** chạy Docker song song với SQL Server 2022 (`kb_chunks`), có cơ chế tự động fallback sang SQL Server nếu Qdrant tắt | Toàn dự án dùng SQL Server 2022 (không có `pgvector`). Bổ sung Qdrant HNSW + Okapi BM25 + RRF + Versioned Cache đạt chuẩn kiến trúc RAG hiệu năng cao (~11–15 ms lạnh, ~1,15 ms cache) mà vẫn miễn phí 100% và an toàn khi vận hành |
| LLM tổng hợp câu trả lời | Mặc định dùng `AnswerComposer` tổng hợp tự nhiên theo vai trò + lọc trùng Jaccard + trích dẫn `[n]` (grounded 100%); hỗ trợ bật LLM qua cấu hình (`Rag:Llm:Provider = openai`) | Miễn phí, chạy offline được, không bịa thông tin khi bảo vệ đồ án |
| Tiền tố `/api/blockchain/...` | Dùng `/api/certificates/...` | Giữ nhất quán với các màn hình Frontend hiện hữu; đã cập nhật đồng bộ trong [BA_ThanhVien1_NhomTruong.md](BA_ThanhVien1_NhomTruong.md) |

---

### 7. Danh mục tệp bàn giao của Thành viên 1

- **Smart Contract & Hardhat:** `backend/contracts/InternshipRegistry.sol`, `hardhat.config.js`, `package.json`, `scripts/deploy.js`, `scripts/new-wallet.js`, `scripts/balance.js`, `test/InternshipRegistry.test.js`, `README.md`, `.gitignore`.
- **Hạ tầng Vector DB:** `docker-compose.yml` (service `qdrant/qdrant:v1.13.4`, container `internship-qdrant`, cổng `6333`/`6334`).
- **Backend — Blockchain:** `BlockchainService.cs`, `PolygonAmoyBlockchainGateway.cs`, `SimulatedBlockchainGateway.cs`, `Workers.cs`, `EvaluationService.cs` (BR-19), `Endpoints.cs`, `appsettings.json`, `Internship.Api.csproj` (`UserSecretsId`).
- **Backend — RAG Hiệu năng cao & KB:** `KnowledgeEntities.cs`, `IRagProviders.cs`, `RagOptions.cs`, `VietnameseText.cs`, `VectorMath.cs`, `QueryExpander.cs`, `Bm25Scorer.cs`, `RagQueryCache.cs`, `LocalHashingEmbeddingProvider.cs`, `TextChunker.cs`, `KnowledgeIndexer.cs`, `ChatBusinessContext.cs`, `AnswerComposer.cs`, `RagChatService.cs`, `KnowledgeBaseService.cs`, `QdrantVectorStore.cs`, `OpenAiCompatibleProviders.cs`, `DocumentTextExtractor.cs`, `KnowledgeBaseSeeder.cs`, `DatabaseExtensions.cs`.
- **Frontend:** `src/lib/api.ts`, `src/lib/kb.ts`, `src/data/types.ts`, `src/data/store.tsx`, `src/app/router.tsx`, `src/features/chatbot/ChatbotWidget.tsx`, `src/features/admin/AdminKnowledgePage.tsx`, `src/features/admin/AdminPages.tsx`, `src/features/public/PublicPages.tsx`, `src/features/student/StudentPages.tsx`.
- **Kiểm thử & Tài liệu:** `backend/tests/Internship.Application.UnitTests/Blockchain/BlockchainServiceTests.cs`, `.../Rag/TextProcessingTests.cs`, `.../Rag/RagChatServiceTests.cs`, `backend/tests/e2e/acceptance_tv1.py`, `docs/BA_ThanhVien1_NhomTruong.md`, `docs/BaoCao_ThanhVien1_NhomTruong.md`.

---

### 8. Hướng dẫn chạy lại demo & kiểm thử trước hội đồng

```bash
# 1. Chạy toàn bộ test tự động (Smart Contract 34 + Backend Unit Test 48)
(cd backend/contracts && npm test)
(cd backend && dotnet test Internship.slnx)

# 2. Khởi chạy hạ tầng (SQL Server + Vector DB Qdrant HNSW) & ứng dụng demo
docker compose up -d sqlserver qdrant
(cd backend/src/Internship.Api && dotnet run)      # http://localhost:5000 (Amoy từ user-secrets + Qdrant :6333)
(cd frontend && npm run dev)                       # http://localhost:5173

# 3. Chạy lại nghiệm thu E2E tự động trên Polygon Amoy + Qdrant (tuỳ chọn)
RPC=https://polygon-amoy-bor-rpc.publicnode.com \
SIGNER=0x67151f22a6a64fC5C0D8d8E18149557b0caE3CB1 \
python3 backend/tests/e2e/acceptance_tv1.py
```

**Việc phối hợp duy nhất còn lại với nhóm:** diễn tập 1 lượt luồng liên thông toàn nhóm cùng TV2–TV5 (từ đăng ký thực tập → chấm/chốt/khóa điểm thật → cấp chứng nhận Amoy → xác minh QR/file → hỏi đáp Chatbot) trước buổi bảo vệ.

---

## Phần B — Báo cáo Phân hệ Thực tập & Theo dõi quá trình

### 1. Tóm tắt kết quả thực hiện

Toàn bộ phạm vi công việc của **Thành viên 1 (Nhóm trưởng) (Phân hệ Thực tập & Theo dõi quá trình)** đã **hoàn thành 100%** theo quy trình **TDD (Red → Green → Refactor)**, kết nối đồng bộ **30 API ASP.NET Core / EF Core / SQL Server 2022** với **12 màn hình Frontend** cho 4 vai trò (Sinh viên, Giảng viên, Doanh nghiệp/Mentor, Giáo vụ Khoa) và kiểm chứng liên thông khép kín qua tất cả 5 phân hệ (`TV2 → TV3 → TV1 (Thực tập & Theo dõi) → TV5 → TV1 (Blockchain & RAG)`).

| Hạng mục | Phạm vi | Trạng thái | Bằng chứng kiểm chứng |
|---|---|---|---|
| **Domain & Ràng buộc quy chế** | `Internships`, `WeeklyLogs`, `Reports`, `ChangeRequests`, `Meetings`, `CompanyFeedbacks`, `PeriodConfig.MaxReviewStudents = 15`, `ScoringCalculator` (`BR-11`, `BR-12`, `BR-23`), 5 chỉ mục tối ưu | ✅ Hoàn thành | **9/9** `Internship.Domain.UnitTests` pass |
| **Backend Services & 30 API Endpoints** | `InternshipService`, `TrackingService`, `Endpoints.cs` (`BR-01..BR-03`, `BR-09`, `BR-10`, `BR-13`, `BR-16`, `BR-22`, `BR-24`, `BR-26`, `AssignCompanyAsync`, `AuthorizeReadAsync`, `MeetingDto`, `CompanyFeedbackDto` + `StudentClassName`/`StudentCredits`/`StudentHasPassedTtcs` trong `InternshipDto`, chống IDOR tệp, RBAC `/change-requests`, chặn hồ sơ `Cancelled`/hoàn tất/bản báo cáo cũ/hủy xác nhận sau duyệt) | ✅ Hoàn thành | **27/27** unit test TDD TV1 (Nhóm trưởng) (`17` `InternshipServiceTests` + `10` `TrackingServiceTests`) pass |
| **Kiểm thử E2E liên thông 5 phân hệ** | Luồng khép kín `TV2 → TV3 → TV1 (Thực tập & Theo dõi) → TV5 → TV1 (Blockchain & RAG)` và luồng hoàn chỉ tiêu `BR-22` + đổi nơi 2 cấp `BR-13` | ✅ Hoàn thành | **2/2** kịch bản `InternshipEndToEndWorkflowTests` pass (nằm trong **97/97** `Internship.Application.UnitTests`, **106/106** toàn Backend) |
| **Frontend 4 vai trò (12 màn hình)** | SV (3 màn hình), GV (5 màn hình), NTD (1 màn hình + gán Mentor `NTD-08` & tải minh chứng), Giáo vụ (3 màn hình + lọc đợt `AdminAssignment`, nút hủy hồ sơ & SV chưa ĐK từ `/periods/{id}/unregistered`), đồng bộ `30/30` API TV1 (Nhóm trưởng), `api.downloadFile` JWT, validate inline & tách chunk lazy route | ✅ Hoàn thành | `tsc -b` + `vite build` + `oxlint` (`0` error) |
| **Live API & E2E SQL Server 2022 thật** | Xác thực JWT cả 4 vai trò (`26/26` RBAC) + benchmark `105/105` request sau tối ưu (`avg = 3,28 ms`, `P50 = 3,08 ms`, `P95 = 5,84 ms`) + [acceptance_tv4.py](../backend/tests/e2e/acceptance_tv4.py) chạy ghi/đọc/upload/download thật trên DB `Internship_E2E_TV4` | ✅ Hoàn thành | **20/20 E2E SQL Server thật** + **26/26** RBAC + **105/105** benchmark PASS (`0` HTTP 5xx) |
| **Full-Stack Browser E2E (Playwright)** | Kiểm toán trình duyệt thật trên cả **12/12 màn hình TV1 (Nhóm trưởng)** qua 4 vai trò (`http://localhost:5174` ↔ `http://localhost:5000` ↔ SQL Server) | ✅ Hoàn thành | **12/12 màn hình PASS** (`0` console error sau chỉnh sửa, `0` HTTP 5xx) |

---

### 2. Kiến trúc tổng thể đã triển khai

```mermaid
flowchart LR
    subgraph FE["Frontend React + TypeScript (12 màn hình)"]
        SV["SV: Đăng ký · Nhật ký · Báo cáo"]
        GV["GV: DS SV · Chi tiết (Đổi Cấp 1) · Đề cương · Nhật ký · Lịch hẹn"]
        NTD["NTD: Thực tập sinh · Gán Mentor · Xác nhận nhật ký"]
        AD["Giáo vụ: Duyệt ĐK · Phân công · Yêu cầu Đổi/Hủy Cấp 2"]
    end

    subgraph BE["Backend ASP.NET Core (.NET 10)"]
        EP["Endpoints.cs (30 API Thực tập & Theo dõi)"]
        IS["InternshipService (ĐK 3 nguồn · Duyệt · Phân công · BR-13 · BR-22 · BR-26)"]
        TS["TrackingService (Đề cương · Nhật ký BR-11 · BR-24 · Báo cáo BR-12 · Lịch hẹn · Feedback)"]
        SC["ScoringCalculator (Hạn 23:59 CN · Tỷ lệ >= 80%)"]
    end

    subgraph LINK["CSDL & Khớp nối liên phân hệ"]
        DB[("SQL Server 2022\nInternships · WeeklyLogs · Reports\nChangeRequests · Meetings · CompanyFeedbacks")]
        MOD["TV2 (Period/Files) · TV3 (Offer/Quota)\nTV5 (Evaluations/Notifier) · TV1 (Blockchain/RAG)"]
    end

    SV --> EP
    GV --> EP
    NTD --> EP
    AD --> EP
    EP --> IS
    EP --> TS
    IS --> SC
    TS --> SC
    IS --> DB
    TS --> DB
    IS --> MOD
    TS --> MOD
```

**Mô tả luồng (dạng chữ):**
- **Luồng Đăng ký 3 nguồn, Phê duyệt & Phân công (`InternshipService`):** Tiếp nhận hồ sơ từ 3 nguồn — xác nhận Offer từ TV3 (`SystemOffer`), tự liên hệ (`SelfFound`) và đề nghị Khoa phân công (`FacultyAssigned`) — kiểm tra điều kiện tín chỉ/tiên quyết (`BR-01`, `BR-02`), ràng buộc biểu mẫu (§4.4) và bảo toàn tệp giấy tiếp nhận khi sửa lại bản `NeedsRevision`. Giáo vụ duyệt đơn lẻ/hàng loạt (hỗ trợ ngoại lệ `BR-02` có `ExceptionReason`), từ chối/hủy có hoàn chỉ tiêu tin tuyển dụng (`BR-22`, chỉ mở lại `Open` nếu chưa quá hạn `Deadline`), gán doanh nghiệp cho `FacultyAssigned` (`POST /api/internships/{id}/assign-company`), phân công thủ công hoặc tự động GVHD & GVPB (`BR-09`, `BR-10`, `BR-26`), và NTD gán Mentor phụ trách.
- **Luồng Theo dõi quá trình, Đổi/Hủy 2 cấp & Khớp nối chấm điểm (`TrackingService` & `InternshipService`):** Hệ thống tự đồng bộ vòng đời `Approved → Active` khi đến `StartDate` và `Active → Grading` khi qua `ReportDeadline`. Trong kỳ, SV nộp đề cương (`Proposal`), nhật ký hằng tuần (đối chiếu hạn 23:59:59 Chủ nhật UTC+7 theo `BR-11`), Mentor xác nhận kèm ghi chú (`NTD-09`) và GVHD nhận xét/duyệt (`GV-05`); hệ thống cảnh báo SV thiếu `>= 2` tuần quá hạn (`BR-24`), quản lý lịch hẹn/biên bản gặp (`Meetings`), xử lý đổi nơi thực tập 2 cấp trong 2 tuần đầu (`BR-13`: GVHD duyệt cấp 1 → Giáo vụ duyệt cấp 2, cập nhật DN mới và bảo toàn nhật ký cũ), khóa nộp báo cáo cuối khi chưa đủ `>= 80%` nhật ký hoặc chưa duyệt đề cương (`BR-12`, `BR-23`), đồng bộ dữ liệu sang TV5 chấm điểm/khóa điểm và TV1 cấp chứng nhận Blockchain.

---

### 3. Chi tiết triển khai kỹ thuật

#### 3.1 Domain, Ràng buộc Quy chế & Chỉ mục CSDL
- **Thực thể phân hệ ([InternshipEntities.cs](../backend/src/Internship.Domain/Entities/InternshipEntities.cs), [SystemEntities.cs](../backend/src/Internship.Domain/Entities/SystemEntities.cs), [InternshipEnums.cs](../backend/src/Internship.Domain/Enums/InternshipEnums.cs)):**
  - `Internship`: quản lý `Source` (`SystemOffer`, `SelfFound`, `FacultyAssigned`), `Status` (10 trạng thái), thông tin DN/MST/Mentor/Giấy tiếp nhận, `LecturerId`, `ReviewerId`, `MentorUserId`, `EligibilityExceptionReason`, `CancellationReason` và các trường điểm được bảo vệ bằng `InternshipService.Mask` theo từng vai trò.
  - `WeeklyLog`, `ReportSubmission` (`Reports`), `ChangeRequest`, `Meeting`, `CompanyFeedback`: đầy đủ khóa ngoại, `Version`, `FileSha256`, `IsLate`, `MentorConfirmed`, `MentorNote`, `Minutes`, `PayloadJson`.
- **Cấu hình trần phản biện (`BR-26`) ([RecruitmentEntities.cs](../backend/src/Internship.Domain/Entities/RecruitmentEntities.cs)):** bổ sung `PeriodConfig.MaxReviewStudents = 15` (giữ tương thích ngược JSON cấu hình đợt cũ).
- **Tính toán quy chế ([ScoringCalculator.cs](../backend/src/Internship.Domain/Services/ScoringCalculator.cs)):** `GetWeeklyLogDeadlineUtc(startDate, weekNumber)` (quy đổi 23:59:59 Chủ nhật UTC+7) và `MeetsMinimumLogPercentage(submitted, total, minPct)`.
- **Chỉ mục tối ưu CSDL ([AppDbContext.cs](../backend/src/Internship.Infrastructure/Persistence/AppDbContext.cs)):** bổ sung 5 chỉ mục cho truy vấn TV1 (Nhóm trưởng) gồm `Internships.ReviewerId` (tăng tốc kiểm tra tải GVPB `BR-26`), `Internships(Status, StartDate)`, `Periods.ReportDeadline`, `Meetings(InternshipId, ScheduledAt)` và unique index `CompanyFeedbacks.InternshipId`.

#### 3.2 Backend Services & 30 API Endpoints
- **[InternshipService.cs](../backend/src/Internship.Application/Services/InternshipService.cs):**
  - Thực thi `BR-01..BR-03`, kiểm tra MST/Email Mentor/Giấy tiếp nhận (§4.4), bảo toàn `AcceptanceLetterUrl` khi SV cập nhật hồ sơ `Draft`/`NeedsRevision` mà không tải tệp mới.
  - `ApproveAsync`, `ApproveBatchAsync`, `RejectAsync`, `RequestRevisionAsync`, `CancelAsync` tích hợp helper `ReleaseJobQuotaIfOfferAsync` (`BR-22`) dùng chung cho `RejectAsync` (`!needsRevision`), `CancelAsync` và `ApplyChangeAsync` (`ChangeCompany`), chỉ mở lại tin `QuotaReached → Open` khi `post.Deadline >= now` (ngược lại chuyển `Expired`).
  - `AssignAsync` kiểm tra đầy đủ trần GVHD (`BR-09`), GVPB khác GVHD (`BR-10`), trần GVPB (`BR-26`, `409 Conflict` khi vượt `MaxReviewStudents`), và chỉ gọi `RefreshStatusesAsync` khi hồ sơ đủ điều kiện chuyển `Active`; `AutoAssignAsync` ưu tiên cùng chuyên ngành, tải thấp và chỉ refresh khi `assigned > 0`.
  - `AssignCompanyAsync`: cho phép Giáo vụ (`Admin`) gán doanh nghiệp đã xác thực MST cho hồ sơ `FacultyAssigned`, ghi `AuditLog` và gửi thông báo `CompanyAssigned`.
  - `CreateChangeRequestAsync` & `ApplyChangeAsync` (`BR-13`): serialize JSON với `JsonSerializerDefaults.Web` (camelCase), đọc không phân biệt hoa/thường qua `ParseChangePayload`, trả đầy đủ `NewCompanyName`, `NewCompanyTaxCode`, `NewAddress` trong `ChangeRequestDto` và cập nhật nơi thực tập mà không xóa nhật ký đã nộp.
  - `RefreshStatusesAsync`: duy trì `ExecuteUpdateAsync` tối ưu trên SQL Server và có nhánh fallback tracked entities cho `Microsoft.EntityFrameworkCore.InMemory`.
- **[TrackingService.cs](../backend/src/Internship.Application/Services/TrackingService.cs):**
  - Quản lý `WeeklyLogs` (`BR-11`), Mentor xác nhận kèm ghi chú (`NTD-09`), GVHD nhận xét/duyệt/trả sửa (`GV-05`), tối ưu `PendingLogsForLecturerAsync` bằng projection chỉ lấy `StartDate` thay vì `Include(Internship)`.
  - `LaggingAsync` (`BR-24`) phát hiện đúng SV `Active` trễ từ 2 tuần quá hạn trở lên; `SubmitReportAsync` (`BR-12`, `BR-23`) khóa nộp mới khi bản trước đã duyệt/khóa, chặn nộp `Proposal` khi sang `Grading`/quá `ReportDeadline`, kiểm tra duyệt đề cương (TTTN), `>= 80%` nhật ký và lưu `FileSha256`.
  - `Meetings` (`ListMeetingsAsync` / `UpdateMeetingAsync`) tạo lịch hẹn & lưu biên bản qua `MeetingDto` (không serialize navigation `Internship`, chặn sửa khi hồ sơ `Cancelled`/`Rejected`), quản lý `CompanyFeedbacks` (đánh giá `1–5` sao sau khi kết thúc).
- **Tổng 30 API Endpoints TV1 (Nhóm trưởng) ([Endpoints.cs](../backend/src/Internship.Api/Endpoints/Endpoints.cs)):**
  - **13 endpoint `/api/internships/...`:** `GET /internships`, `GET /internships/{id}`, `POST /internships`, `PUT /internships/{id}`, `POST /internships/{id}/change-requests`, `POST /internships/{id}/mentor/{mentorId}`, `POST /internships/{id}/approve`, `POST /internships/approve-batch`, `POST /internships/{id}/reject`, `POST /internships/{id}/request-revision`, `POST /internships/{id}/assign`, `POST /internships/{id}/assign-company`, `POST /internships/{id}/cancel`.
  - **2 endpoint `/api/change-requests/...`:** `GET /change-requests`, `POST /change-requests/{id}/decision`.
  - **13 endpoint `MapTracking`:** `GET/POST /internships/{id}/logs`, `GET /logs/pending`, `POST /logs/{id}/review`, `POST /logs/{id}/mentor-confirm`, `GET /lagging-students`, `GET /internships/{id}/reports`, `POST /reports`, `POST /reports/{id}/review`, `GET /internships/{id}/meetings`, `POST /meetings`, `PUT /meetings/{id}`, `POST /internships/{id}/feedback`.
  - **2 endpoint điều phối đợt (`MapPeriods`):** `POST /periods/{id}/auto-assign`, `GET /periods/{id}/unregistered`.

#### 3.3 Frontend 4 vai trò (12 màn hình kết nối API SQL Server)
- **Tầng dữ liệu & tải tệp bảo mật ([types.ts](../frontend/src/data/types.ts), [api.ts](../frontend/src/lib/api.ts), [store.tsx](../frontend/src/data/store.tsx), [router.tsx](../frontend/src/app/router.tsx)):**
  - Ánh xạ đồng bộ enum Backend ↔ Frontend (`NeedsRevision`, `SystemOffer`, `LecturerApproved`, `CancelInternship`, `Proposal`/`ReportStatus.Submitted`/`Locked`, `mentorNote`, `createdAt`, `fileUrl`).
  - Bổ sung `api.downloadFile(url, fallbackName)` đính kèm header `Authorization: Bearer ...` tới đúng origin Backend (`:5000`), xử lý triệt để lỗi tải tệp đính kèm qua thẻ `<a>` mở nhầm cổng `:5174`.
- **Sinh viên (3 màn hình — [StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx)):** `InternshipRegisterPage` (`/app/dang-ky`), `WeeklyLogPage` (`/app/nhat-ky`), `ReportsPage` (`/app/bao-cao` với component `ReportSection` tách riêng), cùng khối `InternshipFeedback` hỗ trợ gửi yêu cầu đổi nơi/hủy thực tập và đánh giá doanh nghiệp `1–5` sao.
- **Giảng viên (5 màn hình — [LecturerPages.tsx](../frontend/src/features/lecturer/LecturerPages.tsx), [LecturerAppointmentsPage.tsx](../frontend/src/features/lecturer/LecturerAppointmentsPage.tsx)):** `LecturerStudentsPage` (`/app/sinh-vien`, tính chuẩn quá hạn `BR-24`), `LecturerStudentDetailPage` (`/app/sinh-vien/:id`, bổ sung duyệt cấp 1 yêu cầu đổi/hủy), `OutlineReviewsPage` (`/app/de-cuong`), `LogReviewsPage` (`/app/duyet-nhat-ky`), `LecturerAppointmentsPage` (`/app/lich-hen`).
- **Doanh nghiệp / Mentor (1 màn hình — [EmployerPages.tsx](../frontend/src/features/employer/EmployerPages.tsx)):** `EmployerInternsPage` (`/app/thuc-tap-sinh`) hỗ trợ gán Mentor, xác nhận nhật ký tuần kèm ghi chú (`NTD-09`) và xem/tải minh chứng bảo mật.
- **Giáo vụ Khoa (3 màn hình — [AdminPages.tsx](../frontend/src/features/admin/AdminPages.tsx), [AdminRequestsPage.tsx](../frontend/src/features/admin/AdminRequestsPage.tsx)):** `AdminRegistrationsPage` (`/app/duyet-dang-ky` với nút gán DN cho `FacultyAssigned`, tải giấy tiếp nhận bảo mật và validate inline), `AdminAssignmentPage` (`/app/phan-cong` hiển thị `{reviewCount}/15 hồ sơ phản biện (BR-26)` và khóa chọn vượt trần), `AdminRequestsPage` (`/app/yeu-cau` hỗ trợ phê duyệt cấp 2 sau khi GVHD duyệt cấp 1).

---

### 4. Kết quả kiểm thử chuyên sâu (5 tầng)

#### 4.1 Tổng hợp các bộ kiểm thử

| Tầng kiểm thử | Phạm vi & công cụ / tệp nguồn | Số lượng | Kết quả |
|---|---|---:|---|
| **Tầng 1 — Domain Unit Test** | [ScoringCalculatorTrackingTests.cs](../backend/tests/Internship.Domain.UnitTests/ScoringCalculatorTrackingTests.cs) (`BR-11`, `BR-12`, `BR-23`) | 9 | ✅ **9/9 PASS** |
| **Tầng 2 — Backend Unit Test (TDD Thực tập & Theo dõi)** | [InternshipServiceTests.cs](../backend/tests/Internship.Application.UnitTests/Internship/InternshipServiceTests.cs) (`17`) + [TrackingServiceTests.cs](../backend/tests/Internship.Application.UnitTests/Internship/TrackingServiceTests.cs) (`10`) | 27 | ✅ **27/27 PASS** |
| **Tầng 3 — E2E Liên thông 5 phân hệ** | [InternshipEndToEndWorkflowTests.cs](../backend/tests/Internship.Application.UnitTests/Internship/InternshipEndToEndWorkflowTests.cs) (`TV2→TV3→Thực tập & Theo dõi→TV5→Blockchain`, trong tổng **97/97** `Internship.Application.UnitTests`) | 2 | ✅ **2/2 PASS** (`97/97` Application, **106/106** toàn Backend) |
| **Tầng 4 — Live API, SQL E2E & Benchmark** | [acceptance_tv4.py](../backend/tests/e2e/acceptance_tv4.py) trên CSDL SQL Server `Internship_E2E_TV4` (`20` kịch bản ghi/đọc toàn vòng đời) + `26` ca RBAC + `105` lượt đo độ trễ trên SQL Server 2022 | 20 + 26 + 105 | ✅ **20/20 SQL E2E + 26/26 RBAC + 105/105 Benchmark PASS** (`avg = 3,28 ms`, `P50 = 3,08 ms`, `P95 = 5,84 ms`, `0` HTTP 5xx) |
| **Tầng 5 — Full-Stack Browser E2E** | Playwright MCP điều khiển bản build/chạy thật trên cả **12 màn hình Thực tập & Theo dõi** qua 4 vai trò (`SV`: 3, `GV`: 5, `NTD`: 1, `Giáo vụ`: 3) | 12 | ✅ **12/12 PASS** (`0` console error, `0` HTTP 5xx) |
| **Build & Static Check** | `dotnet build` (`0 Warning(s), 0 Error(s)`), `tsc -b && vite build`, `oxlint` (toàn bộ file FE Nhóm trưởng) | — | ✅ **Sạch (0 error)** |

#### 4.2 Chi tiết 38 bài kiểm thử tự động TDD & Liên thông 5 phân hệ

| Bộ test | Tên bài kiểm thử (`[Fact]` / `[Theory]`) | Quy tắc / Luồng kiểm chứng | KQ |
|---|---|---|---:|
| **Domain** | `GetWeeklyLogDeadlineUtc_is_sunday_235959_vn_time_for_monday_start` | `BR-11`: hạn Chủ nhật 23:59:59 UTC+7 cho đợt bắt đầu thứ Hai | ✅ |
| **Domain** | `GetWeeklyLogDeadlineUtc_handles_wednesday_and_sunday_starts` | `BR-11`: đợt bắt đầu thứ Tư hoặc Chủ nhật vẫn chốt đúng cuối Chủ nhật | ✅ |
| **Domain** | `MeetsMinimumLogPercentage_checks_80_percent_threshold_BR12_BR23` (7 rows) | `BR-12`, `BR-23`: biên 6/8 (`false`), 7/8 (`true`), 8/10 (`true`), 7/10 (`false`), 9/12 (`false`), 10/12 (`true`), 0/0 (`true`) | ✅ 7/7 |
| **Internship** | `Student_cannot_register_twice_in_same_period_unless_rejected_or_cancelled_BR01` | `BR-01`: chặn đăng ký trùng đợt khi đang hiệu lực, cho nộp lại sau từ chối/hủy | ✅ |
| **Internship** | `Credit_and_ttcs_prerequisite_block_submit_unless_admin_grants_exception_BR02_BR03` | `BR-02`, `BR-03`: chặn thiếu tín chỉ/tiên quyết khi nộp; mở ngoại lệ khi có `ExceptionReason` | ✅ |
| **Internship** | `Form_validation_enforces_tax_code_mentor_email_acceptance_letter_and_faculty_assigned` | §4.4: MST 10/13 số, email Mentor khác email SV, bắt buộc giấy tiếp nhận khi tự liên hệ | ✅ |
| **Internship** | `Rejecting_and_cancelling_offer_internship_restores_job_quota_only_when_not_expired_BR22` | `BR-22`: hoàn `AcceptedCount`; mở lại `Open` nếu còn hạn, giữ `Expired` nếu quá hạn | ✅ |
| **Internship** | `Assign_enforces_lecturer_limit_distinct_reviewer_reviewer_limit_and_auto_assign_BR09_BR10_BR26` | `BR-09`, `BR-10`, `BR-26`: chặn vượt trần GVHD/GVPB (`15`), chặn GVPB trùng GVHD, test phân công tự động | ✅ |
| **Internship** | `Change_request_follows_two_level_approval_updates_company_and_keeps_logs_BR13` | `BR-13`: duyệt 2 cấp GVHD → Giáo vụ, cập nhật DN mới (camelCase/PascalCase), giữ nhật ký cũ | ✅ |
| **Internship** | `RefreshStatuses_transitions_lifecycle_and_masks_scores_by_role` | Vòng đời `Approved → Active → Grading` & `Mask` điểm chưa công bố/theo vai trò | ✅ |
| **Internship** | `ApproveBatch_needsRevision_and_unregistered_list_work_correctly_AD04` | Duyệt hàng loạt `AD-04`, trả sửa `NeedsRevision`, liệt kê SV chưa đăng ký trong đợt | ✅ |
| **Internship** | `Resubmitting_needs_revision_preserves_existing_acceptance_letter_when_not_reuploaded` | Sửa hồ sơ `NeedsRevision` không tải lại tệp vẫn giữ nguyên `AcceptanceLetterUrl` | ✅ |
| **Internship** | `Admin_can_assign_verified_company_to_faculty_assigned_internship_and_blocks_unverified` | Giáo vụ gán DN đã xác thực cho `FacultyAssigned`, chặn DN chưa xác thực MST | ✅ |
| **Internship** | `Security_blocks_company_from_listing_change_requests_and_reading_draft_internships` | Bảo mật: chặn `CompanyMember` đọc `/change-requests` và hồ sơ `Draft` | ✅ |
| **Internship** | `Change_request_blocks_duplicate_while_lecturer_approved_validates_fields_and_releases_offer_quota_BR13_BR22` | `BR-13`/`BR-22`: validate tên DN/MST mới, chặn trùng ở `LecturerApproved`, hoàn chỉ tiêu Offer & xóa `MentorUserId` khi đổi nơi | ✅ |
| **Internship** | `AutoAssign_excludes_existing_reviewer_BR10_and_save_blocks_period_mismatch` | `BR-10`: `AutoAssign` tránh trùng GVPB hiện có; chặn đổi `PeriodId` khi sửa hồ sơ cũ | ✅ |
| **Internship** | `AuthorizeRead_and_List_projections_enforce_rbac_and_masking_cleanly` | Bảo mật `AuthorizeReadAsync` 0-JOIN & projection `ListAsync` (GVPB đọc được, ẩn điểm chưa công bố với SV & DN) | ✅ |
| **Internship** | `Assign_blocks_completed_assignCompany_clears_stale_mentor_and_decideChange_blocks_terminal_internship` | Chặn gán GV trên hồ sơ `Passed`/`Failed`; đổi DN bằng `AssignCompany` xóa `MentorUserId`/`ApplicationId` & hoàn chỉ tiêu cũ; chặn duyệt `ChangeRequest` khi hồ sơ đã rời `Approved`/`Active` | ✅ |
| **Internship** | `Assign_requires_at_least_one_role_id` | Chặn yêu cầu phân công rỗng (thiếu cả `LecturerId` và `ReviewerId`) bằng `400 Bad Request` | ✅ |
| **Internship** | `ProjectDtos_populates_student_academic_meta_exception_cancellation_and_company_feedback` | Xác nhận `GetAsync` & `ListAsync` trả đủ `StudentClassName`, `StudentCredits`, `StudentHasPassedTtcs`, `EligibilityExceptionReason`, `CancellationReason` và `CompanyFeedback` phục vụ Frontend | ✅ |
| **Tracking** | `Weekly_logs_mark_late_after_sunday_lock_approved_and_resubmit_needs_revision_BR11` | `BR-11`, `GV-05`, `NTD-09`: nộp muộn, khóa bản `Approved`, cho nộp lại bản `NeedsRevision` | ✅ |
| **Tracking** | `Lagging_students_flags_only_active_students_missing_at_least_two_overdue_weeks_BR24` | `BR-24`: chỉ cảnh báo SV `Active` thiếu từ 2 tuần quá hạn trở lên | ✅ |
| **Tracking** | `Reports_enforce_proposal_approval_80_percent_logs_and_deadline_BR12_BR23` | `BR-12`, `BR-23`: TTTN phải duyệt đề cương, đạt `>= 80%` nhật ký và còn hạn nộp | ✅ |
| **Tracking** | `Meetings_and_company_feedback_enforce_roles_status_and_rating_bounds` | Quyền tạo/cập nhật `Meetings`, kiểm tra rating `1–5` & chỉ SV hoàn thành mới gửi feedback | ✅ |
| **Tracking** | `SubmitLog_blocks_foreign_attachment_IDOR_and_auto_activates_on_start_date` | Chống IDOR `AttachmentId` của người khác; tự chuyển `Approved → Active` khi SV nộp nhật ký đúng `StartDate` | ✅ |
| **Tracking** | `Reports_accept_locked_proposal_and_block_modifying_locked_reports` | Đề cương `Locked` hợp lệ cho nộp `FinalReport` (`BR-12`); chặn nộp đè/sửa báo cáo đã khóa | ✅ |
| **Tracking** | `CreateMeeting_validates_required_location_and_agenda` | Bắt buộc nhập địa điểm/link và nội dung trao đổi khi tạo lịch hẹn | ✅ |
| **Tracking** | `Cancelled_internship_excluded_from_pending_logs_and_blocks_review_meeting_and_mentor` | Chốt chặn hồ sơ đã hủy/kết thúc: ẩn khỏi `/logs/pending`, chặn nhận xét log, tạo lịch hẹn & gán mentor | ✅ |
| **Tracking** | `Report_and_meeting_guards_block_obsolete_versions_deadline_proposals_and_cancelled_internships` | Chặn duyệt phiên bản báo cáo `v1` cũ khi đã có `v2`, chặn nộp `Proposal` quá hạn/`Grading`, chặn sửa/duyệt trên hồ sơ `Cancelled`, và kiểm tra `DashboardService.LecturerAsync` khớp `/logs/pending` | ✅ |
| **Tracking** | `Log_trim_mentor_unconfirm_guard_and_meeting_date_validation` | Chuẩn hóa cắt khoảng trắng nhật ký, kiểm tra ngày lịch hẹn hợp lệ (`> 2000-01-01`) và chặn Mentor hủy xác nhận sau khi GVHD đã duyệt `Approved` | ✅ |
| **E2E-5Mod** | `Full_lifecycle_offer_to_blockchain_certificate_across_TV2_TV3_TV4_TV5_TV1` | Khép kín 5 phân hệ: `Offer (TV3) → TV1 (Nhóm trưởng) ĐK/Nhật ký/Đề cương/Báo cáo → TV5 Chấm/Khóa (8.5 Passed) → TV1 Chứng nhận Hợp lệ` | ✅ |
| **E2E-5Mod** | `Offer_rejected_reopens_quota_and_two_level_change_request_preserves_logs` | Liên thông hoàn chỉ tiêu `BR-22` + đổi nơi thực tập 2 cấp `BR-13` giữ nguyên nhật ký | ✅ |

#### 4.3 Chi tiết 12 kịch bản kiểm thử trình duyệt thật (Playwright Browser E2E — `E2E-TV4-01..12`)

Môi trường chạy: Frontend (`http://localhost:5174`) ↔ Backend `.NET 10` (`http://localhost:5000`) ↔ SQL Server 2022 (`Internship`).

| Mã | Vai trò & Route | Kịch bản kiểm chứng trên trình duyệt | Bằng chứng DOM & Network quan sát thực tế | KQ |
|---|---|---|---|---|
| **E2E-TV4-01** | SV · `/app/dang-ky` | Kiểm tra tải đợt mở, hiển thị trạng thái hồ sơ hiện tại và nhãn giao diện | Hiện 2 đợt mở (`TTTN`, `TTCS`), hồ sơ mã `854C5A7B`, không còn nhãn `(mô phỏng)`, API `200 OK` | ✅ |
| **E2E-TV4-02** | SV · `/app/nhat-ky` | Kiểm tra tiến độ tuần, khóa bản đã duyệt, hiển thị nhận xét Mentor & GVHD | Hiển thị `6/6` tuần (`100%`), dialog Tuần 1 khóa chỉnh sửa (`"không sửa được"`), hiện `GHI CHÚ CỦA MENTOR` & `NHẬN XÉT CỦA GVHD` | ✅ |
| **E2E-TV4-03** | SV · `/app/bao-cao` | Kiểm tra trạng thái đề cương `Đã khóa`, điều kiện nộp báo cáo cuối & tải tệp JWT | Hiện `Đã khóa`, thông báo `"Đã đủ điều kiện nộp (6/6 nhật ký, đề cương đã duyệt)."`, ẩn nút `Nộp bản mới` (`hasUploadNewButton: false`), tải file qua `api.downloadFile`, `0` console error | ✅ |
| **E2E-TV4-04** | GV · `/app/sinh-vien` | Danh sách SV hướng dẫn, cảnh báo chậm tiến độ `BR-24` & điểm | Hiển thị `1` SV (`FPT Software Việt Nam`, điểm `8.9`), bộ đếm `0` chậm tiến độ `BR-24` chính xác theo tuần quá hạn | ✅ |
| **E2E-TV4-05** | GV · `/app/sinh-vien/:id` | Chi tiết thực tập của SV (`a1750bc7-d4fb-4df9-b295-c64cd62534a4`) | Tải đủ hồ sơ cá nhân, danh sách `6/6` nhật ký, đề cương/báo cáo và khối duyệt cấp 1 yêu cầu đổi/hủy | ✅ |
| **E2E-TV4-06** | GV · `/app/de-cuong` | Danh sách đề cương cần GVHD duyệt & tải tệp | Hiển thị `DeCuong_TTTN_SV001.pdf v1 Đã khóa`, trạng thái đồng bộ với DB, không lỗi tải trang | ✅ |
| **E2E-TV4-07** | GV · `/app/duyet-nhat-ky` | Hộp thoại `Xem` nhật ký, huy hiệu Mentor và khóa sửa bản đã duyệt | Bảng `6` dòng; bấm `Xem` hiện `Xác nhận của Mentor: Đã xác nhận`, `textareaDisabled: true` với bản đã duyệt | ✅ |
| **E2E-TV4-08** | GV · `/app/lich-hen` | Lịch hẹn & biên bản buổi gặp sinh viên | Hiển thị `1` buổi trạng thái `Đã gặp` (`Google Meet · Khoa CN&KT`), có nút/khối `Biên bản` | ✅ |
| **E2E-TV4-09** | NTD · `/app/thuc-tap-sinh` | Danh sách TTS tại DN & modal nhật ký kèm ô nhập ghi chú Mentor (`NTD-09`) | Hiện `Lê Minh Cường · SV003 · 3/8 tuần`; mở modal `Nhật ký` có ô nhập ghi chú (`hasMentorInput: true`) | ✅ |
| **E2E-TV4-10** | GVU · `/app/duyet-dang-ky` | Danh sách chờ duyệt & tab sinh viên chưa đăng ký trong đợt | Hiển thị `0` chờ duyệt, tab `Sinh viên chưa đăng ký` tải đúng danh sách từ `/periods/{id}/unregistered`, `0` lỗi API | ✅ |
| **E2E-TV4-11** | GVU · `/app/phan-cong` | Phân công GVHD/GVPB & hiển thị trần `BR-26` | Hiện `2` SV đã duyệt, hiển thị bộ đếm `.../15 hồ sơ phản biện (BR-26)` và vô hiệu hóa GVPB chạm trần | ✅ |
| **E2E-TV4-12** | GVU · `/app/yeu-cau` | Xử lý yêu cầu đổi nơi/hủy thực tập cấp 2 | Tải sạch `0` yêu cầu chờ, tất cả API trả `200 OK`, `0` console error | ✅ |

#### 4.4 Chi tiết kiểm chứng Live API & RBAC trên SQL Server thật (`26/26 PASS`)

| Nhóm kiểm tra | Tài khoản / Endpoint thực tế | Kết quả đo thực tế trên `http://localhost:5000` | KQ |
|---|---|---|---:|
| **Đăng nhập JWT 4 vai trò** | `admin@dthu.edu.vn`, `luong.thai.ngoc@dthu.edu.vn`, `sv001@student.dthu.edu.vn`, `careers@vng-partner.vn` | Trả `200 OK` + AccessToken đúng vai trò (`Admin`, `Lecturer`, `Student`, `CompanyMember`) | ✅ 4/4 |
| **Phạm vi dữ liệu `GET /api/internships`** | Gọi cùng endpoint với 4 token khác nhau | Giáo vụ thấy `3` hồ sơ, `gv001` thấy `1`, `sv001` thấy `1`, NTD VNG thấy `1` hồ sơ thuộc DN mình | ✅ 4/4 |
| **Chi tiết hồ sơ `sv001`** | `/internships/{id}/logs`, `/reports`, `/meetings` (`0b45bf47-4a62-42a0-9708-4aea05496844`) | Trả `200 OK`: `6` nhật ký tuần, `2` tài liệu (đề cương/báo cáo), `1` lịch hẹn | ✅ 3/3 |
| **RBAC chéo doanh nghiệp** | NTD `careers@vng-partner.vn` đọc `/logs` hồ sơ thuộc DN khác | Chặn **`403 Forbidden`** | ✅ 1/1 |
| **RBAC `logs/pending`** | SV & NTD gọi `GET /api/logs/pending` vs GVHD gọi | SV **`403`**, NTD **`403`**, GVHD **`200 OK`** | ✅ 3/3 |
| **RBAC `lagging-students`** | SV gọi `GET /api/lagging-students` vs GVHD & Giáo vụ | SV **`403`**, GVHD & Giáo vụ **`200 OK`** | ✅ 3/3 |
| **RBAC `assign-company` & `unregistered`** | SV gọi `POST /api/internships/{id}/assign-company` & `GET /api/periods/{id}/unregistered` vs Giáo vụ | SV nhận **`403 Forbidden`** ở cả 2 endpoint; Giáo vụ nhận **`200 OK`** (`3` SV chưa đăng ký) | ✅ 3/3 |
| **RBAC `/change-requests` (Đợt 2)** | `vng` (`CompanyMember`) vs `sv001` / `gv001` / `admin` gọi `GET /api/change-requests` | `vng` bị chặn **`403 Forbidden`**; cả 3 vai trò SV, GV, Giáo vụ đều **`200 OK`** | ✅ 4/4 |
| **Mentor DN `/companies/me/members`** | `careers@vng-partner.vn` gọi `GET /api/companies/me/members` phục vụ gán Mentor (`NTD-08`) | Trả **`200 OK`** (`1` thành viên thuộc VNG) | ✅ 1/1 |

#### 4.5 Benchmark hiệu năng thực đo sau tối ưu trên SQL Server 2022 (`105/105 request PASS`)

Đo trực tiếp trên tiến trình Backend `.NET 10` kết nối SQL Server 2022 (`http://127.0.0.1:5000/api/*`, sau 1 lượt warmup, 7 lượt lặp mỗi endpoint × 15 kịch bản = **105 request**, `0` HTTP 5xx, đã áp dụng `AuthorizeReadAsync` 0-JOIN, SQL projection & 5 chỉ mục TV1 (Nhóm trưởng)):

| Endpoint & Vai trò | HTTP kỳ vọng | Trung bình (`avg`) | Trung vị (`P50`) | Đỉnh (`max`) | KQ |
|---|---:|---:|---:|---:|---|
| `GET /api/internships?pageSize=100` (`Admin`) | 200 | 4,47 ms | 4,47 ms | 4,94 ms | ✅ 7/7 |
| `GET /api/internships?pageSize=100` (`Lecturer`) | 200 | 4,65 ms | 4,69 ms | 5,24 ms | ✅ 7/7 |
| `GET /api/internships?pageSize=100` (`Student`) | 200 | 4,68 ms | 4,47 ms | 5,52 ms | ✅ 7/7 |
| `GET /api/internships?pageSize=100` (`CompanyMember`) | 200 | 6,66 ms | 6,33 ms | 10,02 ms | ✅ 7/7 |
| `GET /api/internships/{id}` (`Student`, projection 0-`Include`) | 200 | 4,70 ms | 4,72 ms | 5,46 ms | ✅ 7/7 |
| `GET /api/internships/{id}/logs` (`Student`, `AuthorizeReadAsync`) | 200 | 2,95 ms | 2,85 ms | 3,39 ms | ✅ 7/7 |
| `GET /api/internships/{id}/reports` (`Student`, `AuthorizeReadAsync`) | 200 | 3,55 ms | 3,00 ms | 6,61 ms | ✅ 7/7 |
| `GET /api/internships/{id}/meetings` (`Student`, `AuthorizeReadAsync`) | 200 | 2,67 ms | 2,50 ms | 3,18 ms | ✅ 7/7 |
| `GET /api/logs/pending` (`Lecturer`, projection không `Include`) | 200 | 2,45 ms | 2,22 ms | 3,29 ms | ✅ 7/7 |
| `GET /api/lagging-students` (`Admin`, lọc `Active` + `BR-24`) | 200 | 3,66 ms | 3,57 ms | 4,83 ms | ✅ 7/7 |
| `GET /api/periods/{id}/unregistered` (`Admin`) | 200 | 2,69 ms | 2,56 ms | 3,67 ms | ✅ 7/7 |
| `GET /api/change-requests` (`Admin`, SQL projection) | 200 | 1,84 ms | 1,81 ms | 2,10 ms | ✅ 7/7 |
| `GET /api/change-requests` (`CompanyMember`, chặn RBAC) | 403 | 0,89 ms | 0,84 ms | 1,34 ms | ✅ 7/7 |
| `GET /api/internships/{svId}/logs` (`CompanyMember`, chặn chéo DN) | 403 | 2,71 ms | 2,74 ms | 3,96 ms | ✅ 7/7 |
| `GET /api/logs/pending` (`Student`, chặn RBAC) | 403 | 0,68 ms | 0,65 ms | 0,85 ms | ✅ 7/7 |
| **Tổng hợp toàn bộ `105/105` request thực đo** | **200 / 403** | **3,28 ms** | **3,08 ms** | **P95 = 5,84 ms · max = 10,02 ms** | ✅ **105/105** |

#### 4.6 Quy mô mã nguồn, kiểm thử & tối ưu của Thành viên 1 (Nhóm trưởng)

| Chỉ số đo lường | Giá trị thực tế | Tệp / Phạm vi đối chiếu |
|---|---:|---|
| **API Endpoints TV1 (Nhóm trưởng)** | **30 endpoints** | `13` `/api/internships/...` + `2` `/api/change-requests/...` + `13` `MapTracking` + `2` `MapPeriods` ([Endpoints.cs](../backend/src/Internship.Api/Endpoints/Endpoints.cs)) |
| **Mã nguồn nghiệp vụ Backend TV1 (Nhóm trưởng)** | **914 dòng C#** | `InternshipService.cs` (`632` dòng) + `TrackingService.cs` (`282` dòng) |
| **Chỉ mục CSDL bổ sung cho TV1 (Nhóm trưởng)** | **5 indexes TV1 (Nhóm trưởng)** | `Internships.ReviewerId`, `Internships(Status, StartDate)`, `Periods.ReportDeadline`, `Meetings(InternshipId, ScheduledAt)`, unique `CompanyFeedbacks.InternshipId` ([AppDbContext.cs](../backend/src/Internship.Infrastructure/Persistence/AppDbContext.cs)) |
| **Bộ test tự động TDD + E2E Backend** | **1.504 dòng · 38 ca TV1 (Nhóm trưởng) PASS (tổng 106/106)** | `ScoringCalculatorTrackingTests.cs` (`47` dòng, `9` ca) + `InternshipServiceTests.cs` (`715` dòng, `17` ca) + `TrackingServiceTests.cs` (`470` dòng, `10` ca) + `InternshipEndToEndWorkflowTests.cs` (`272` dòng, `2` ca) |
| **Màn hình Frontend TV1 (Nhóm trưởng)** | **12 màn hình · 4 vai trò** | SV (`3`), GV (`5`), Doanh nghiệp (`1`), Giáo vụ Khoa (`3`) — lazy-load theo vai trò (`33–70 kB/chunk`) |
| **Hạng mục lỗi & tối ưu đã xử lý** | **32/32 hạng mục** | `8` Backend/CSDL TDD + `12` Frontend/Browser E2E + `8` Kiểm toán RBAC/IDOR/UX & SQL E2E + `4` Đợt tối ưu hiệu năng, vá sâu Frontend/Backend, E2E 20 ca & rà soát nối `30/30` API FE↔BE |

#### 4.7 Chi tiết 20 kịch bản E2E dữ liệu thật trên SQL Server 2022 (`acceptance_tv4.py` — `20/20 PASS`)

Chạy trực tiếp qua HTTP/Multipart (`curl`) đối chiếu với SQL Server 2022 (`Internship_E2E_TV4` tự khởi tạo, seed đủ 185+ doanh nghiệp, 5 sinh viên `sv001..sv005`, giảng viên `gv001..gv012`, `619` dòng test trong `acceptance_tv4.py` và dọn sạch sau khi chạy):

| Mã | Kịch bản & Quy tắc kiểm chứng | Bằng chứng thực tế trên SQL Server (`Internship_E2E_TV4`) | KQ |
|---|---|---|---|
| **TV4-E2E-01** | Upload giấy tiếp nhận + `Draft` RBAC + `BR-01` + `NeedsRevision` giữ tệp + Download JWT | `vngDraft=403`, `BR-01=409`, `preservedUrl=True`, `downloadBytes=46` (trùng từng byte) | ✅ |
| **TV4-E2E-02** | `BR-02` thiếu tín chỉ + `FacultyAssigned` + `/assign-company` + Duyệt ngoại lệ | `sv5Block=400`, `assignCoSV=403`, `assignCoAdmin=200`, `noEx=400`, `withEx=Approved` | ✅ |
| **TV4-E2E-03** | `AD-04` Duyệt hàng loạt `approve-batch` + Danh sách SV chưa đăng ký | `approved=1`, `unregSV=403`, `unregCount=2` | ✅ |
| **TV4-E2E-04** | `BR-09` / `BR-10` / `BR-26` Phân công thủ công & `AutoAssign` theo chuyên ngành | `BR-10=400`, `sv4Lec=TS. Lương Thái Ngọc`, `autoAssign={'assigned': 1, 'unassigned': 0}` | ✅ |
| **TV4-E2E-05** | `NTD-08` Lấy `/companies/me/members` & Gán Mentor thật cho thực tập sinh | `members=1`, `assignMentor=204`, `mentorEmail=careers@vng-partner.vn` | ✅ |
| **TV4-E2E-06** | Chống IDOR `AttachmentId` + `BR-11` + `NTD-09` + `GV-05` Nhật ký tuần | `IDOR=403`, `mentorFPT=403`, `mentorVNG=204`, `reviewLocked=409` | ✅ |
| **TV4-E2E-07** | `BR-24` Cảnh báo chậm tiến độ trên SQL Server | `sv=403`, `gv=200`, `sv4MissingLogs=7` | ✅ |
| **TV4-E2E-08** | `BR-12` / `BR-23` Đề cương v1→v2 & Báo cáo cuối + Chặn sửa `Locked` | `BR-12Block=409`, `reviewLocked=409`, `propV2=2`, `finalV1=1` (`SHA-256` 64 hex) | ✅ |
| **TV4-E2E-09** | `GV-07` Tạo lịch hẹn & Cập nhật biên bản (`PUT /api/meetings/{id}`) | `emptyAgenda=400`, `meetingId` created, `minutesSaved=True` (sau khi vá `MeetingDto`) | ✅ |
| **TV4-E2E-10** | `BR-13` Đổi nơi 2 cấp (cấp 1 GV → cấp 2 GVU) + Bảo toàn nhật ký + RBAC | `vngCR=403`, `lateCR=409`, `skipC2=409`, `gvC1=204`, `adC2=204`, `newCo=Công ty TNHH Đồng Tháp Tech`, `logsKept=3` | ✅ |
| **TV4-E2E-11** | `SV-14` Đánh giá doanh nghiệp `1–5` sao | `active=409`, `rating6=400`, `valid=204`, `dup=409` | ✅ |
| **TV4-E2E-12** | `BR-16` Masking điểm chưa công bố & Hủy mềm không xóa cứng | `sv2Masked=None`, `adminScore=8.8`, `afterCancel=Cancelled` | ✅ |
| **TV4-E2E-13** | Chặn `Assign` trên `Passed` & `AssignCompany` đổi DN xóa `MentorUserId` | `assignPassed=409`, `switchCo=200`, `mentorAfter=NULL`, `unverifiedCo=409` | ✅ |
| **TV4-E2E-14** | Chặn duyệt `v1` cũ, duyệt/sửa sau `Cancelled` & nộp `Proposal` ở `Grading` | `obsoleteV1=409`, `cancelledRep=409`, `cancelledMeet=409`, `proposalGrading=409` | ✅ |
| **TV4-E2E-15** | `DecideChangeRequest` chặn duyệt đơn tồn đọng khi hồ sơ đã `Cancelled` | `directCancel=204`, `staleDecision=409` | ✅ |
| **TV4-E2E-16** | `DashboardService.LecturerAsync` & `/logs/pending` cùng loại bỏ `Cancelled` | `pendingApi=0`, `dashPendingLogs=0`, `dashPendingProps=0` | ✅ |
| **TV4-E2E-17** | Tìm kiếm, lọc (`periodId`, `status`, `q`) & phân trang `GET /api/internships` 4 vai trò | `adminMatch=1`, `gvItems=1`, `svItems=1`, `vngItems=1` (0 rò rỉ chéo) | ✅ |
| **TV4-E2E-18** | Ma trận RBAC GVPB (`đọc 200 / ghi 403`) & Nộp lại `NeedsRevision` xóa `LecturerComment` | `revReads=(200,200,200,200)`, `revWrites=(403,403,403)`, `clearedComment=True` | ✅ |
| **TV4-E2E-19** | Edge Guards: Assign rỗng, Date lịch hẹn `<2000`, Mentor hủy xác nhận sau duyệt & Trim nhật ký | `asgEmpty=400`, `badDate=400`, `mentorUnconfirm=409`, `trimmed=Hoàn thiện giao diện` | ✅ |
| **TV4-E2E-20** | Ma trận bảo mật Negative RBAC **15 kịch bản** (`SV`, `DN`, `GV` gọi nhầm quyền → `403`) | `total=15`, `all403=True` | ✅ |

---

### 5. Nhật ký TDD (Red → Green) & 32 hạng mục lỗi/tối ưu đã khắc phục

Quá trình viết test TDD trước khi sửa code (3 đợt), tối ưu truy vấn/CSDL/RBAC, kiểm toán cả 12 màn hình, chạy E2E trên SQL Server thật (20 kịch bản), rà soát nối `30/30` API FE↔BE và vá lỗi chuyên sâu đã phát hiện và xử lý triệt để **32 hạng mục**:

#### A. Backend, Domain & CSDL (6 hạng mục: `#1–#4`, `#13`, `#15`)

1. **[TDD RED #1] `BR-13` lệch khóa JSON (`NewCompanyName` vs `newCompanyName`) khi đổi nơi thực tập:** `CreateChangeRequestAsync` serialize anonymous type theo PascalCase (`"NewCompanyName"`), trong khi `ApplyChangeAsync` đọc `"newCompanyName"` (camelCase) khiến thông tin doanh nghiệp mới bị bỏ qua hoàn toàn dù Giáo vụ đã duyệt → **Fix:** serialize với `JsonSerializerDefaults.Web`, đọc không phân biệt hoa/thường qua `ParseChangePayload` và trả kèm `NewCompanyName`, `NewCompanyTaxCode`, `NewAddress` trong `ChangeRequestDto`.
2. **[TDD RED #2] `BR-22` thiếu hoàn chỉ tiêu khi từ chối đăng ký & mở lại tin đã quá hạn:** `InternshipService.RejectAsync` trước đây không giảm `JobPost.AcceptedCount` khi hồ sơ từ Offer bị từ chối, còn `CancelAsync` mở lại `Open` ngay cả khi tin đã quá `Deadline` → **Fix:** tách helper `ReleaseJobQuotaIfOfferAsync` dùng chung cho `RejectAsync` và `CancelAsync`, chỉ mở lại `Open` khi `post.Deadline >= now` (ngược lại chuyển `Expired`).
3. **[TDD RED #3] `BR-26` chưa kiểm tra trần sinh viên phản biện (`MaxReviewStudents = 15`):** `AssignAsync` chỉ kiểm tra giới hạn GVHD (`BR-09`) mà chưa giới hạn số hồ sơ gán cùng `ReviewerId` trong một đợt → **Fix:** thêm `PeriodConfig.MaxReviewStudents = 15` và kiểm tra trong `AssignAsync` (`409 Conflict` khi vượt trần).
4. **[TDD RED #4] `RefreshStatusesAsync` lỗi `ExecuteUpdateAsync` trên EF Core InMemory:** khiến mọi kiểm thử chuyển trạng thái `Approved → Active → Grading` thất bại trên provider InMemory → **Fix:** giữ nguyên `ExecuteUpdateAsync` tối ưu cho SQL Server và bổ sung nhánh cập nhật tracked entities khi chạy trên `Microsoft.EntityFrameworkCore.InMemory`.
13. **[Backend Perf #13] Tối ưu truy vấn & chỉ mục CSDL TV1 (Nhóm trưởng) ([AppDbContext.cs](../backend/src/Internship.Infrastructure/Persistence/AppDbContext.cs), [TrackingService.cs](../backend/src/Internship.Application/Services/TrackingService.cs), [InternshipService.cs](../backend/src/Internship.Application/Services/InternshipService.cs)):** bổ sung 3 chỉ mục (`Internships.ReviewerId`, `Meetings(InternshipId, ScheduledAt)`, unique `CompanyFeedbacks.InternshipId`); chuyển `PendingLogsForLecturerAsync` sang projection chỉ lấy `StartDate` thay cho `Include(Internship)`; chỉ gọi `RefreshStatusesAsync` trong `AssignAsync`/`AutoAssignAsync` khi thực sự thỏa điều kiện chuyển `Active`.
15. **[TDD RED #15] Mất `AcceptanceLetterUrl` khi SV sửa bản `Draft`/`NeedsRevision` & tách endpoint gán DN cho Giáo vụ ([InternshipService.cs](../backend/src/Internship.Application/Services/InternshipService.cs), [Endpoints.cs](../backend/src/Internship.Api/Endpoints/Endpoints.cs)):** `SaveAsync` trước đây ghi đè `AcceptanceLetterUrl = r.AcceptanceLetterUrl` (`null`) khi SV không tải lại tệp cũ; đồng thời FE gán DN cho hồ sơ chờ phân công từng gọi nhầm `SaveAsync` (vốn chỉ dành cho `Student`, gây `403`) → **Fix:** bảo toàn `AcceptanceLetterUrl` cũ nếu không tải tệp mới, bổ sung `AssignCompanyAsync` & `POST /api/internships/{id}/assign-company` (`Admin`), nối qua `api.assignCompany` trong [api.ts](../frontend/src/lib/api.ts) & [store.tsx](../frontend/src/data/store.tsx).

#### B. Frontend Integration, UX & Browser E2E (12 hạng mục: `#5–#12`, `#14`, `#16–#18`)

5. **[Frontend #5] Lệch giá trị enum & trạng thái yêu cầu đổi/hủy trong [store.tsx](../frontend/src/data/store.tsx) & [api.ts](../frontend/src/lib/api.ts):** FE từng gửi `type: 'Cancel'` (Backend yêu cầu `CancelInternship`), đọc sai loại yêu cầu trong `crList` (`=== 'cancel'` luôn ra `'change'`), không nhận trạng thái `LecturerApproved` và thiếu trường nhập DN mới trên UI Sinh viên → **Fix:** gửi đúng `CancelInternship`/`ChangeCompany` kèm thông tin DN mới, ánh xạ chuẩn `lecturer_approved` và hỗ trợ `decideCancellation` cho cả 2 bước.
6. **[Frontend #6] Thiếu màn hình duyệt cấp 1 cho GVHD & xử lý 2 cấp trên trang Giáo vụ:** bổ sung khối **Duyệt cấp 1 (GVHD)** tại `LecturerStudentDetailPage` ([LecturerPages.tsx](../frontend/src/features/lecturer/LecturerPages.tsx)), cập nhật badge `GVHD đã duyệt`, ý kiến GVHD, thông tin DN mới và cảnh báo phù hợp trên [AdminRequestsPage.tsx](../frontend/src/features/admin/AdminRequestsPage.tsx).
7. **[Frontend #7] `submitReport` gửi sai enum & category cho Đề cương trong [store.tsx](../frontend/src/data/store.tsx):** tải lên dùng `'outline'` và gọi API với `'Outline'`, trong khi Backend yêu cầu `'proposal'` (`FileService`) và `'Proposal'` (`ReportType`) → đã sửa đồng bộ thành `'proposal'` / `'Proposal'` và ánh xạ `submitted` / `needsrevision` / `createdAt` / `fileUrl` trong `mapReport`.
8. **[Frontend #8] Lệch chuỗi enum `NeedsRevision` & `SystemOffer` trong `mapInternship`/`mapLog` ([store.tsx](../frontend/src/data/store.tsx)):** bổ sung `needsrevision: 'revision'`, nhận diện `offer` cho `InternshipSource.SystemOffer`, ánh xạ `attachmentUrl`/`mentorNote`, và bổ sung mutation `assignMentor`.
9. **[Frontend #9] `ReportsPage` thiếu nút nộp lần đầu, link tải rỗng & kiểm tra đề cương TTTN ([StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx)):** tách `ReportSection` ra ngoài hàm tránh re-mount, bổ sung nút nộp lần đầu khi `latest` rỗng, nối tải tệp thật và kiểm tra điều kiện `proposalApproved` đối với `TTTN`.
10. **[Frontend #10] Ghi chú Mentor (`NTD-09`), trần GVPB (`BR-26`) & lỗi React hooks ([EmployerPages.tsx](../frontend/src/features/employer/EmployerPages.tsx), [AdminPages.tsx](../frontend/src/features/admin/AdminPages.tsx)):** thêm ô nhập & hiển thị `mentorNote` trong `EmployerInternsPage`, sửa lỗi gọi hooks có điều kiện sau `if (!company) return null;` tại `EmployerProfilePage`, và hiển thị `{reviewCount}/15 hồ sơ phản biện (BR-26)` kèm khóa chọn vượt trần trong `AdminAssignmentPage`.
11. **[Frontend #11] Minh chứng & ghi chú Mentor trên `WeeklyLogPage` ([StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx)):** hiển thị `log.mentorNote`, bỏ nhãn `"mô phỏng"` và bổ sung thuộc tính `accept` định dạng tệp hợp lệ.
12. **[Frontend #12] Dữ liệu nơi thực tập, nút gán DN & kiểm tra inline trên `AdminRegistrationsPage` ([AdminPages.tsx](../frontend/src/features/admin/AdminPages.tsx)):** ưu tiên hiển thị `companyName` tự liên hệ, mở nút **Gán doanh nghiệp** cho hồ sơ `FacultyAssigned`, cho phép duyệt trước khi phân công GVHD và hiển thị lỗi inline khi thiếu lý do ngoại lệ (`BR-02`) hoặc lý do từ chối/bổ sung.
14. **[Frontend #14] Đồng bộ cảnh báo chậm tiến độ `BR-24` & hộp thoại nhận xét `UC-GV-02` ([LecturerPages.tsx](../frontend/src/features/lecturer/LecturerPages.tsx)):** tính chính xác số tuần quá hạn chưa nộp (thay cho lấy tổng tuần trừ đã nộp), hiển thị tên DN tự liên hệ, đặt lại state nhận xét khi bấm `Xem`, hiển thị trạng thái xác nhận của Mentor và khóa nút sửa khi nhật ký đã `Approved`.
16. **[Frontend #16] Hoàn thiện `InternshipRegisterPage` ([StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx)):** hiển thị `rejectReason`, hiển thị/tải giấy tiếp nhận đã nộp khi chỉnh sửa, kiểm tra email mentor khác email SV & bắt buộc giấy tiếp nhận khi tự liên hệ, bỏ nhãn `"mô phỏng"`.
17. **[Browser E2E #17] Trạng thái `locked` của Đề cương trên `ReportsPage` ([StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx)):** khi Đề cương đã `Đã khóa` (`locked`), UI từng không tính vào `proposalApproved` khiến Báo cáo cuối báo thiếu duyệt đề cương, đồng thời vẫn hiển thị nút `Nộp bản mới` → **Fix:** công nhận `approved || locked` cho `proposalApproved`, ẩn nút `Nộp bản mới` khi `locked`; đã tái kiểm chứng trực tiếp trên Playwright (`/app/bao-cao`).
18. **[Browser E2E #18] Tải tệp đính kèm có JWT & đúng API origin ([api.ts](../frontend/src/lib/api.ts), [StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx), [LecturerPages.tsx](../frontend/src/features/lecturer/LecturerPages.tsx), [AdminPages.tsx](../frontend/src/features/admin/AdminPages.tsx)):** thẻ `<a href="/api/files/...">` trước đây mở nhầm sang cổng UI `:5174` và thiếu header `Authorization: Bearer ...` (`/api/files/{id}` yêu cầu đăng nhập) → **Fix:** bổ sung `api.downloadFile(url, fileName)` và nối đồng bộ cho đề cương/báo cáo, minh chứng nhật ký và giấy tiếp nhận.

#### C. Các đợt kiểm toán, E2E SQL Server thật & tối ưu chuyên sâu (`10 hạng mục: #19–#28`)

19. **Vá lỗ hổng RBAC & rò rỉ dữ liệu hồ sơ `Draft` ([Endpoints.cs](../backend/src/Internship.Api/Endpoints/Endpoints.cs), [InternshipService.cs](../backend/src/Internship.Application/Services/InternshipService.cs)):** `GET /api/change-requests` trước đây mở cho mọi vai trò đăng nhập (`CompanyMember` gọi được) và `LoadForUserAsync` cho phép DN xem hồ sơ `Draft` → **Fix:** giới hạn `[Authorize(Roles = Student, Lecturer, Admin)]`, siết `switch` trong `ListChangeRequestsAsync` / `ListAsync`, chặn DN xem `Draft` trong `LoadForUserAsync`, và bỏ gọi `api.changeRequests()` ở Frontend khi đăng nhập vai trò `employer` ([store.tsx](../frontend/src/data/store.tsx)).
20. **Chống IDOR `AttachmentId` khi nộp nhật ký & khóa sửa báo cáo `Locked` ([TrackingService.cs](../backend/src/Internship.Application/Services/TrackingService.cs)):** kiểm tra `att.UploadedByUserId == me.UserId` trong `SubmitLogAsync`; công nhận đề cương `Locked` hợp lệ cho `FinalReport` (`BR-12`), đồng thời chặn nộp đè hoặc `ReviewReportAsync` lên báo cáo đã khóa; gọi `RefreshStatusesAsync` trước `SubmitLogAsync`/`LaggingAsync`/`SubmitReportAsync` để tự kích hoạt `Approved → Active` đúng `StartDate`; kiểm tra bắt buộc `LocationOrLink` và `Agenda` khi tạo lịch hẹn và hiển thị giờ Việt Nam `(GMT+7)` trong thông báo.
21. **Hoàn thiện `BR-13` / `BR-22` / `BR-10` & tính nguyên tử lưu dữ liệu ([InternshipService.cs](../backend/src/Internship.Application/Services/InternshipService.cs)):** tách `ApplyCancellationAsync` để `DecideChangeRequestAsync` chỉ `SaveChangesAsync` 1 lần duy nhất; bắt buộc `NewCompanyName`, kiểm tra regex MST 10/13 số và địa chỉ `<= 255` ký tự khi tạo yêu cầu đổi nơi; chặn tạo yêu cầu trùng ở `LecturerApproved`; hoàn chỉ tiêu Offer (`BR-22`) & xóa `MentorUserId` khi đổi sang đơn vị mới; loại trừ `ReviewerId` khỏi ứng viên trong `AutoAssignAsync` (`BR-10`); chặn đổi `PeriodId` khi sửa hồ sơ cũ.
22. **Hoàn thiện UX 4 vai trò trên Frontend ([EmployerPages.tsx](../frontend/src/features/employer/EmployerPages.tsx), [StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx), [LecturerPages.tsx](../frontend/src/features/lecturer/LecturerPages.tsx), [AdminPages.tsx](../frontend/src/features/admin/AdminPages.tsx), [AdminRequestsPage.tsx](../frontend/src/features/admin/AdminRequestsPage.tsx)):** bổ sung chọn/gán Mentor (`NTD-08`) và tải minh chứng nhật ký JWT trên `EmployerInternsPage`; cho phép SV đánh giá DN ở `grading` và gửi lại yêu cầu mới sau khi bị `rejected` kèm validate MST 10/13 số; thêm nút tải tệp JWT & khóa nhận xét bản `Locked` trên `OutlineReviewsPage`; bổ sung bộ lọc theo đợt, tính tải `BR-09`/`BR-26` theo từng đợt và khóa GVHD/GVPB chạm trần trên `AdminAssignmentPage`; hiển thị `companyName` thay vì `mentorName` và khóa duyệt nhảy cóc cấp 2 (`BR-13`) trên `AdminRequestsPage`.
23. **Chuẩn hóa định dạng tệp & điều kiện nộp nhật ký/báo cáo ([StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx)):** tự chọn đúng tuần chưa nộp đầu tiên trên `WeeklyLogPage` và khóa nút nộp khi chưa `Active`, khóa chọn tệp mới khi nhật ký đã `Approved`/`Confirmed`, chuẩn hóa `accept` đúng theo `FileService` (`.pdf,.docx,.jpg,.jpeg,.png` cho nhật ký và `.pdf,.docx` cho báo cáo/đề cương), và đồng bộ phép tính số nguyên `eligibleLogs * 100 >= weeks * minLogPercent` khớp tuyệt đối `ScoringCalculator.MeetsMinimumLogPercentage` (`BR-12`).
24. **Đồng bộ hiển thị trạng thái, tên DN & tải tệp trên `LecturerStudentDetailPage` ([LecturerPages.tsx](../frontend/src/features/lecturer/LecturerPages.tsx)):** dùng `<InternshipStatusBadge>` thay nhánh ternary cũ, hiển thị fallback `company?.name ?? internship.companyName`, và gắn nút tải tệp JWT (`api.downloadFile`) cho từng bản đề cương/báo cáo.
25. **Tìm kiếm tên DN, chế độ chỉ xem & trần `BR-09` trên `AdminRegistrationsPage` ([AdminPages.tsx](../frontend/src/features/admin/AdminPages.tsx)):** tìm kiếm theo tên doanh nghiệp thay vì UUID, chuyển hồ sơ khác `pending` sang nút `Xem` (chỉ đọc, tránh gọi nhầm endpoint trả `409 Conflict`), và hiển thị tải `({cnt}/{cap})` + khóa chọn GVHD đã đủ chỉ tiêu trong dialog duyệt đăng ký.
26. **Xử lý bất đồng bộ form nộp, phản hồi thực tế `approveBatch`/`autoAssign` & chọn quyết định nhật ký ([store.tsx](../frontend/src/data/store.tsx), [StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx), [LecturerPages.tsx](../frontend/src/features/lecturer/LecturerPages.tsx)):** giữ nguyên form không xóa/đóng hộp thoại khi nộp nhật ký (`WeeklyLogPage`) hoặc báo cáo (`ReportsPage`) gặp lỗi API; đọc đúng `res.approved` (`approveInternshipsBatch`) và `{ assigned, unassigned }` (`autoAssignPeriod`) thay vì thông báo số giả định, chặn gọi API phân công rỗng; và bổ sung chọn quyết định `Duyệt Đạt` / `Yêu cầu bổ sung` (chỉ bắt buộc nhận xét khi yêu cầu sửa) trên `LogReviewsPage`.
27. **[SQL E2E #27] Sửa lỗi thật vòng tham chiếu JSON tại `PUT /api/meetings/{id}` ([TrackingService.cs](../backend/src/Internship.Application/Services/TrackingService.cs), [TrackingServiceTests.cs](../backend/tests/Internship.Application.UnitTests/Internship/TrackingServiceTests.cs)):** kiểm thử E2E HTTP + SQL Server phát hiện `UpdateMeetingAsync` từng trả trực tiếp EF entity `Meeting` sau `.Include(x => x.Internship)`, gây ngoại lệ `System.Text.Json` vòng lặp (`Meeting → Internship → Meetings`) làm hỏng JSON phản hồi HTTP → **Fix:** bổ sung `MeetingDto` & `ToDto(Meeting)` cho cả `ListMeetingsAsync` và `UpdateMeetingAsync`, thêm assertion roundtrip JSON trong unit test và xác minh `TV4-E2E-09` PASS trên SQL Server thật.
28. **[Deep Audit #28] Chốt chặn trạng thái hồ sơ đã hủy/kết thúc & cô lập kho tệp E2E ([InternshipService.cs](../backend/src/Internship.Application/Services/InternshipService.cs), [TrackingService.cs](../backend/src/Internship.Application/Services/TrackingService.cs)):** lọc bỏ hồ sơ `Cancelled`/`Rejected` khỏi hàng đợi `PendingLogsForLecturerAsync`; chặn `ReviewLogAsync` trên nhật ký của hồ sơ đã hủy/từ chối; chặn `CreateMeetingAsync` trên hồ sơ `Draft`/`Rejected`/`Cancelled`; chặn `AssignMentorAsync` khi hồ sơ ở trạng thái kết thúc (`Rejected`/`Cancelled`/`Passed`/`Failed`); và thiết lập `Storage__Root=/tmp/tv4_e2e_uploads` khi chạy E2E để giữ sạch hoàn toàn `App_Data/uploads/`.
29. **[Perf Audit #29] Tối ưu hiệu năng chuyên sâu Backend Projection, Composite Index & Frontend Bundle/Hydration ([InternshipService.cs](../backend/src/Internship.Application/Services/InternshipService.cs), [TrackingService.cs](../backend/src/Internship.Application/Services/TrackingService.cs), [EvaluationService.cs](../backend/src/Internship.Application/Services/EvaluationService.cs), [AppDbContext.cs](../backend/src/Internship.Infrastructure/Persistence/AppDbContext.cs), [DatabaseExtensions.cs](../backend/src/Internship.Api/Extensions/DatabaseExtensions.cs), [store.tsx](../frontend/src/data/store.tsx), [router.tsx](../frontend/src/app/router.tsx), [vite.config.ts](../frontend/vite.config.ts)):**
   - **Backend Zero-JOIN RBAC & Projection:** thêm `AuthorizeReadAsync` (1 khóa chính duy nhất trên `Internships`, `0` JOIN) cho `ListLogsAsync`, `ListReportsAsync`, `CreateMeetingAsync`, `ListMeetingsAsync`, `EvaluationService.ListAsync`; chuyển `GetAsync`, `ListAsync`, `AssignAsync`, `AssignCompanyAsync`, `ListChangeRequestsAsync` sang SQL `.Select(...)` projection thay chuỗi `Include(...)` 5–6 bảng. Kết quả đo thực tế trên SQL Server 2022 (`http://127.0.0.1:5000`, `n=10`): `/logs` `P50` giảm **2,47 ms → 1,96 ms** (`-20,6%`), `/reports` `avg` giảm **2,39 ms → 1,94 ms** (`-18,8%`), `/meetings` `avg` giảm **2,48 ms → 2,29 ms**, `/evaluations/internship/{id}` đạt **2,16 ms**, `/change-requests` đạt **1,56 ms** (`0` HTTP 5xx).
   - **Composite Indexes tự đồng bộ:** bổ sung `IX_Internships_Status_StartDate` & `IX_Periods_ReportDeadline` (tăng tốc `RefreshStatusesAsync`/`LaggingAsync`) cùng `EnsureMissingIndexesAsync` tự tạo an toàn 5 index mới ngay khi khởi động trên DB SQL Server có sẵn.
   - **Frontend Bundle Splitting & Bounded Store Hydration:** `React.lazy` + `Suspense` kết hợp Rolldown `codeSplitting` giảm bundle chính `index-*.js` từ **1.166 kB (`316 kB` gzip)** xuống **351,16 kB (`89,54 kB` gzip)** (`-71,7%` gzip, `0` cảnh báo `> 500 kB`); trong `store.tsx`, `refreshAll` bỏ qua gọi `/logs`/`/reports`/`/evaluations`/`/meetings` cho các trạng thái không thể phát sinh dữ liệu (`draft`/`rejected`/`pending`/`revision`/`approved`), giới hạn pool song song `mapWithConcurrency(6)` và dùng `Map` `O(1)` ghép `ChangeRequest`. Toàn bộ **101/101** unit test, build Backend (`0` cảnh báo), build Frontend (`1,04s`, `0` lỗi) và **12/12** kịch bản `acceptance_tv4.py` trên SQL Server thật đều PASS.
30. **[Deep Fix & E2E-18 #30] Khóa kẽ hở chuyển trạng thái/phiên bản & đồng bộ Dashboard / UI ([InternshipService.cs](../backend/src/Internship.Application/Services/InternshipService.cs), [TrackingService.cs](../backend/src/Internship.Application/Services/TrackingService.cs), [MiscServices.cs](../backend/src/Internship.Application/Services/MiscServices.cs), [store.tsx](../frontend/src/data/store.tsx), [LecturerAppointmentsPage.tsx](../frontend/src/features/lecturer/LecturerAppointmentsPage.tsx), [AdminRequestsPage.tsx](../frontend/src/features/admin/AdminRequestsPage.tsx)):**
   - **Backend TV1 (Nhóm trưởng):** chặn `AssignAsync` gán lại GV cho hồ sơ `Passed`/`Failed`; `AssignCompanyAsync` khi đổi sang công ty khác tự hoàn chỉ tiêu Offer cũ và xóa `MentorUserId`/`ApplicationId` cũ tránh gán nhầm mentor; `DecideChangeRequestAsync` chặn duyệt đơn đổi/hủy nếu hồ sơ không còn ở `Approved`/`Active`; `SubmitReportAsync` chặn nộp `Proposal` mới khi hồ sơ đã chuyển `Grading` hoặc quá `ReportDeadline`; `ReviewReportAsync` chặn nhận xét phiên bản `v1` cũ khi đã có phiên bản mới hơn và chặn hồ sơ `Cancelled`/`Rejected`; `UpdateMeetingAsync` chặn sửa lịch hẹn của hồ sơ `Cancelled`/`Rejected`; `DashboardService.LecturerAsync` loại trừ hồ sơ `Cancelled`/`Rejected` khỏi `pendingLogs` & `pendingProposals` để khớp 100% `/api/logs/pending`.
   - **Frontend TV1 (Nhóm trưởng):** `store.tsx` (`decideCancellation`) báo lỗi tường minh thay vì im lặng nếu không tìm thấy đơn đang chờ; `LecturerAppointmentsPage` lọc bỏ hồ sơ `draft`/`rejected`/`cancelled`, thêm kiểm tra đầu vào inline (`role="alert"`) và xử lý `try/catch` không làm trôi lỗi khi API từ chối; `AdminRequestsPage` khóa nút duyệt và cảnh báo khi hồ sơ không còn `Approved`/`Active`, đồng thời giữ nguyên modal nếu API lỗi.
   - **Tái kiểm thử:** **103/103** Unit Test Backend (`9` Domain + `94` Application), Backend Build `0 Warning(s)/0 Error(s)`, Frontend `tsc -b && vite build` + `oxlint` (`0 Error`), **18/18** kịch bản `acceptance_tv4.py` trên SQL Server 2022 thật PASS và đồng bộ toàn bộ [BaoCao_ThanhVien1_NhomTruong.md](BaoCao_ThanhVien1_NhomTruong.md) + [BA_ThanhVien1_NhomTruong.md](BA_ThanhVien1_NhomTruong.md).
31. **[Deep Audit & E2E-20 #31] Siết chốt biên Backend/Frontend, chống mất form/double-submit & kiểm chứng 20/20 SQL E2E + 105/105 Benchmark ([InternshipService.cs](../backend/src/Internship.Application/Services/InternshipService.cs), [TrackingService.cs](../backend/src/Internship.Application/Services/TrackingService.cs), [StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx), [LecturerPages.tsx](../frontend/src/features/lecturer/LecturerPages.tsx), [EmployerPages.tsx](../frontend/src/features/employer/EmployerPages.tsx), [AdminPages.tsx](../frontend/src/features/admin/AdminPages.tsx)):**
   - **Backend edge guards:** `AssignAsync` từ chối yêu cầu rỗng thiếu cả `LecturerId` và `ReviewerId` (`400`); `SubmitLogAsync` cắt khoảng trắng thừa ở các trường nội dung; `MentorConfirmAsync` chặn hủy xác nhận (`confirmed = false`) sau khi GVHD đã duyệt `Approved` (`409`); `CreateMeetingAsync` chặn ngày lịch hẹn không hợp lệ `< 2000-01-01` (`400`).
   - **Frontend hardening trên cả 4 cổng vai trò:** `LecturerPages` (`LecturerStudentDetailPage`, `OutlineReviewsPage`, `LogReviewsPage`) khóa duyệt cấp 1 nếu không phải GVHD hoặc hồ sơ không `approved`/`active`, gắn nhãn `Bản cũ`/`Hồ sơ đã đóng`/`Chỉ xem (GVPB)` và bọc `async try/catch` chống mất comment/lỗi không bắt; `StudentPages` (`InternshipFeedback`) chỉ đóng modal đổi/hủy khi API thành công (lỗi giữ nguyên form); `EmployerPages` (`EmployerInternsPage`) ẩn gán mentor khi hồ sơ đã kết thúc (`passed`/`failed`/`cancelled`/`rejected`) và khóa nút xác nhận trùng lặp; `AdminPages` bọc `async try/catch` giữ modal khi API từ chối.
   - **Tái kiểm chứng toàn bộ:** **105/105** Unit Test Backend (`9` Domain + `96` Application), `0 Warning(s)/0 Error(s)`, **20/20** kịch bản SQL Server thật (`acceptance_tv4.py` gồm ma trận Negative RBAC 15 kịch bản `403`), và **105/105** lượt benchmark thực đo (`avg = 3,28 ms`, `P50 = 3,08 ms`, `P95 = 5,84 ms`, `0` HTTP 5xx).
32. **[FE↔BE Wiring Audit #32] Kiểm toán 30/30 API Thành viên 1 (Nhóm trưởng) giữa Frontend và Backend & vá 9 lệch khớp nối ([InternshipService.cs](../backend/src/Internship.Application/Services/InternshipService.cs), [api.ts](../frontend/src/lib/api.ts), [types.ts](../frontend/src/data/types.ts), [store.tsx](../frontend/src/data/store.tsx), [AdminPages.tsx](../frontend/src/features/admin/AdminPages.tsx), [DashboardPage.tsx](../frontend/src/features/dashboard/DashboardPage.tsx), [LecturerPages.tsx](../frontend/src/features/lecturer/LecturerPages.tsx), [StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx)):**
    - **Làm giàu `InternshipDto` & `mapInternship`/`mergedStudents`:** Backend bổ sung `CompanyFeedbackDto` và 6 trường tùy chọn cuối `InternshipDto` (`StudentClassName`, `StudentCredits`, `StudentHasPassedTtcs`, `EligibilityExceptionReason`, `CancellationReason`, `CompanyFeedback`); Frontend `mapInternship` & `mergedStudents` ánh xạ đủ dữ liệu học vụ thật, lý do ngoại lệ/hủy hồ sơ và khôi phục `companyReview` sau khi tải lại trang.
    - **Nối 3 endpoint từng bỏ sót vào UI & `api.ts`/`store.tsx`:** nối `GET /api/periods/{id}/unregistered` cho khối Sinh viên chưa đăng ký (`AdminRegistrationsPage`), `POST /api/internships/{id}/cancel` cho nút Giáo vụ hủy hồ sơ trực tiếp (`AdminRegistrationsPage` + `Xem` hồ sơ `waiting_assignment`), `GET /api/lagging-students` cho cả `LecturerDashboard` & `LecturerStudentsPage` (thay công thức local đếm sai tuần chưa quá hạn), và gộp `GET /api/logs/pending` (khớp trạng thái `submitted`/`late`) trong `refreshAll`.
    - **Chuẩn hóa ánh xạ & validation còn lại:** sửa `mapEvaluation` (`e.score ?? e.totalScore`, `e.submittedAt ?? ...`), ánh xạ `deadline`/`isLate` trong `mapLog`, bỏ qua trạng thái `waiting_assignment` khi hydrate logs/reports/evals, và yêu cầu giấy tiếp nhận cho mọi hình thức không phải Khoa phân công trên `StudentRegistrationPage` khớp Backend `Validate`.
    - **Tái kiểm chứng:** **106/106** Unit Test Backend (`0 Warning(s)/0 Error(s)`), Frontend `tsc -b && vite build` (`0` error/cảnh báo Vite) + `oxlint` (`0` error), probe live contract trên `:5000` PASS và **20/20** `acceptance_tv4.py` trên SQL Server 2022 (`Internship_E2E_TV4`) PASS.

---

### 6. Sai khác & mở rộng có chủ đích so với BA v1.3

| Mục trong BA v1.3 | Thực tế triển khai | Lý do kỹ thuật |
|---|---|---|
| Gán doanh nghiệp cho hồ sơ `FacultyAssigned` qua bước sửa hồ sơ chung | Tách thành endpoint riêng `POST /api/internships/{id}/assign-company` (`Admin`) nối với `AssignCompanyAsync` | Endpoint `PUT /api/internships/{id}` khóa chặt quyền `Student`; tách endpoint riêng bảo đảm RBAC chuẩn (`SV -> 403`, `Admin -> 200`), ghi `AuditLog` và phát thông báo `CompanyAssigned` |
| Lưu payload đổi nơi thực tập dạng JSON tự do (`BR-13`) | Serialize JSON theo `camelCase` (`JsonSerializerDefaults.Web`), đọc case-insensitive (`ParseChangePayload`) và trả trường tách sẵn `newCompanyName` / `newCompanyTaxCode` / `newAddress` trong `ChangeRequestDto` | Tránh lỗi lệch hoa/thường khi áp dụng thay đổi và giúp màn hình duyệt 2 cấp (GVHD cấp 1, Giáo vụ cấp 2) hiển thị rõ thông tin doanh nghiệp mới |
| Liên kết tải trực tiếp giấy tiếp nhận, minh chứng & báo cáo | Dùng `api.downloadFile(url, fallbackName)` gửi header `Authorization: Bearer ...` tới API origin `:5000` | Bảo vệ quyền riêng tư tệp đính kèm sau xác thực JWT và hoạt động ổn định khi Frontend (`:5174`) và Backend (`:5000`) chạy tách cổng |
| Cập nhật trạng thái hàng loạt `RefreshStatusesAsync` | Dùng `ExecuteUpdateAsync` trên SQL Server và fallback cập nhật tracked entities trên EF Core InMemory | Đạt hiệu năng cập nhật hàng loạt trong vận hành thật nhưng vẫn giữ bộ Unit Test TDD chạy nhanh, không phụ thuộc DB ngoài |

---

### 7. Danh mục tệp bàn giao của Thành viên 1 (Nhóm trưởng)

- **Domain & Backend:**
  - [InternshipEntities.cs](../backend/src/Internship.Domain/Entities/InternshipEntities.cs), [RecruitmentEntities.cs](../backend/src/Internship.Domain/Entities/RecruitmentEntities.cs), [SystemEntities.cs](../backend/src/Internship.Domain/Entities/SystemEntities.cs), [InternshipEnums.cs](../backend/src/Internship.Domain/Enums/InternshipEnums.cs), [ScoringCalculator.cs](../backend/src/Internship.Domain/Services/ScoringCalculator.cs)
  - [AppDbContext.cs](../backend/src/Internship.Infrastructure/Persistence/AppDbContext.cs), [InternshipService.cs](../backend/src/Internship.Application/Services/InternshipService.cs), [TrackingService.cs](../backend/src/Internship.Application/Services/TrackingService.cs), [Endpoints.cs](../backend/src/Internship.Api/Endpoints/Endpoints.cs)
- **Frontend:**
  - [types.ts](../frontend/src/data/types.ts), [api.ts](../frontend/src/lib/api.ts), [store.tsx](../frontend/src/data/store.tsx), [router.tsx](../frontend/src/app/router.tsx)
  - [StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx), [LecturerPages.tsx](../frontend/src/features/lecturer/LecturerPages.tsx), [LecturerAppointmentsPage.tsx](../frontend/src/features/lecturer/LecturerAppointmentsPage.tsx), [EmployerPages.tsx](../frontend/src/features/employer/EmployerPages.tsx), [AdminPages.tsx](../frontend/src/features/admin/AdminPages.tsx), [AdminRequestsPage.tsx](../frontend/src/features/admin/AdminRequestsPage.tsx)
- **Kiểm thử & Tài liệu:**
  - [TestInfrastructure.cs](../backend/tests/Internship.Application.UnitTests/TestInfrastructure.cs)
  - [ScoringCalculatorTrackingTests.cs](../backend/tests/Internship.Domain.UnitTests/ScoringCalculatorTrackingTests.cs)
  - [InternshipServiceTests.cs](../backend/tests/Internship.Application.UnitTests/Internship/InternshipServiceTests.cs)
  - [TrackingServiceTests.cs](../backend/tests/Internship.Application.UnitTests/Internship/TrackingServiceTests.cs)
  - [InternshipEndToEndWorkflowTests.cs](../backend/tests/Internship.Application.UnitTests/Internship/InternshipEndToEndWorkflowTests.cs)
  - [acceptance_tv4.py](../backend/tests/e2e/acceptance_tv4.py)
  - [BA_ThanhVien1_NhomTruong.md](BA_ThanhVien1_NhomTruong.md) & [BaoCao_ThanhVien1_NhomTruong.md](BaoCao_ThanhVien1_NhomTruong.md)

---

### 8. Hướng dẫn chạy lại demo & kiểm thử trước hội đồng

```bash
# 1. Chạy toàn bộ Unit Test + Cross-Module E2E Backend (9 Domain + 97 Application = 106/106 PASS)
(cd backend && unset CustomBeforeMicrosoftCommonTargets CustomAfterMicrosoftCommonTargets CustomBeforeMicrosoftCSharpTargets CustomAfterMicrosoftCSharpTargets MSBuildUserExtensionsPath && dotnet test)

# 2. Kiểm tra build sạch toàn giải pháp Backend (0 Warning, 0 Error)
(cd backend && unset CustomBeforeMicrosoftCommonTargets CustomAfterMicrosoftCommonTargets CustomBeforeMicrosoftCSharpTargets CustomAfterMicrosoftCSharpTargets MSBuildUserExtensionsPath && dotnet build)

# 3. Kiểm tra TypeScript, Vite build & oxlint Frontend
(cd frontend && npm run build && npx oxlint src/data/types.ts src/lib/api.ts src/data/store.tsx src/features/dashboard/DashboardPage.tsx src/features/student/StudentPages.tsx src/features/lecturer/LecturerPages.tsx src/features/employer/EmployerPages.tsx src/features/admin/AdminPages.tsx src/features/admin/AdminRequestsPage.tsx)

# 4. Khởi chạy hạ tầng SQL Server & ứng dụng demo 4 vai trò (http://localhost:5000 & http://localhost:5174)
docker compose up -d sqlserver
(cd backend/src/Internship.Api && dotnet run --launch-profile http)
(cd frontend && npm run preview -- --port 5174)

# 5. Chạy lại bộ E2E dữ liệu thật 20 kịch bản trên DB tạm Internship_E2E_TV4
BASE=http://127.0.0.1:5098/api DEMO_DB=Internship_E2E_TV4 python3 backend/tests/e2e/acceptance_tv4.py
```

**Kịch bản demo nhanh 4 vai trò trước hội đồng:**
1. **Giáo vụ (`admin@dthu.edu.vn`):** mở `/app/duyet-dang-ky` (xem xét duyệt & gán DN cho `FacultyAssigned`), `/app/phan-cong` (minh họa trần phản biện `.../15` `BR-26` & tự động phân công), `/app/yeu-cau` (duyệt cấp 2 yêu cầu đổi nơi).
2. **Sinh viên (`sv001@student.dthu.edu.vn`):** mở `/app/dang-ky` (hồ sơ `854C5A7B` & tải giấy tiếp nhận), `/app/nhat-ky` (`6/6` tuần `100%`, xem nhận xét Mentor & GVHD), `/app/bao-cao` (đề cương `Đã khóa` & điều kiện nộp báo cáo cuối).
3. **Giảng viên (`luong.thai.ngoc@dthu.edu.vn`):** mở `/app/sinh-vien` (cảnh báo `BR-24`), `/app/duyet-nhat-ky` (xem xác nhận Mentor & duyệt nhật ký), `/app/de-cuong`, `/app/lich-hen`.
4. **Doanh nghiệp (`careers@vng-partner.vn`):** mở `/app/thuc-tap-sinh` (gán Mentor & xác nhận nhật ký tuần kèm ghi chú `NTD-09`).
