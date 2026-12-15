# BÁO CÁO ĐẦY ĐỦ — THÀNH VIÊN 1 (NHÓM TRƯỞNG)
## Phân hệ Blockchain (Chứng nhận số) & Trợ lý ảo RAG Chatbot

> **Dự án:** Hệ thống Quản lý Thực tập — Trường Đại học Đồng Tháp  
> **Ngày hoàn thiện & nghiệm thu:** 15/12/2026 · **Nhánh Git:** `steelhead`  
> **Tài liệu đặc tả đối chiếu:** [BA_ThanhVien1_Blockchain_RAG.md](BA_ThanhVien1_Blockchain_RAG.md) (trích xuất từ [BA_He_thong_Quan_ly_Thuc_tap.md](../BA_He_thong_Quan_ly_Thuc_tap.md) v1.3 — §15 & §16)

---

## 1. Tóm tắt kết quả thực hiện

Toàn bộ phạm vi công việc của Thành viên 1 đã **hoàn thành 100%**, bao gồm Smart Contract đã deploy thật lên **Polygon Amoy Testnet**, toàn bộ Backend (Blockchain + RAG Chatbot + Quản trị kho tri thức), toàn bộ màn hình Frontend kết nối API thật, và kiểm thử đa tầng (Unit Test, Smart Contract Test, API E2E và **Browser E2E chuyên sâu qua cả 5 vai trò**).

| Hạng mục | Phạm vi | Trạng thái | Bằng chứng kiểm chứng |
|---|---|---|---|
| **Smart Contract** (`InternshipRegistry.sol`) | OpenZeppelin 5.x `AccessControl`, `ISSUER_ROLE`, `issue`, `revoke`, `verify`, tương thích ABI cũ | ✅ Hoàn thành | **34/34** test Hardhat pass; đã deploy trên Polygon Amoy (`chainId 80002`) |
| **Backend Blockchain** | `BlockchainService`, `BlockchainWorker`, `PolygonAmoyBlockchainGateway`, `SimulatedBlockchainGateway`, BR-17..BR-21 | ✅ Hoàn thành | **16/16** unit test xUnit (gồm atomic `RevokeAsync`) + **8/8** kịch bản E2E trên Polygon Amoy |
| **Backend RAG Hiệu năng cao & Vector DB** | **Qdrant v1.13.4 (HNSW)** + **Okapi BM25** + **RRF (`k=60`)** + **Reranker đa tín hiệu** + **Query Expansion** + **Multi-turn** + **Versioned Cache** + **16 tài liệu mẫu (trọng tâm NTD/Mentor)** | ✅ Hoàn thành | **32/32** unit test xUnit + **47 vector HNSW** đồng bộ Qdrant + failover/phục hồi SQL tự động + cache hit **1,15 ms** |
| **Frontend (UI & tích hợp API)** | `/xac-minh`, `/verify`, `/app/chung-nhan`, `/app/chung-nhan-cua-toi`, `/app/tri-thuc-chatbot` (Qdrant Telemetry), `ChatbotWidget` (5 vai trò + follow-up động + badge hiệu năng) | ✅ Hoàn thành | `tsc -b` + `oxlint` (0 warn/0 err file TV1) + `vite build` sạch; **15/15** kịch bản Browser E2E mới nhất pass |
| **Chi phí hạ tầng** | Hardhat, OpenZeppelin, Polygon Amoy Testnet, RPC công khai, **Qdrant Docker OSS**, embedding offline đa cấp `local-hash-v2-1024` | ✅ 100% miễn phí | Không phát sinh API key hay chi phí trả phí |

---

## 2. Kiến trúc tổng thể đã triển khai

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

## 3. Chi tiết triển khai kỹ thuật

### 3.1 Smart Contract (`backend/contracts/`)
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

### 3.2 Thông tin Deploy thực tế trên Polygon Amoy Testnet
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

### 3.3 Backend Blockchain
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

### 3.4 Backend RAG Chatbot Hiệu năng cao, Vector DB Qdrant & Quản trị Kho tri thức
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

### 3.5 Frontend — Toàn bộ màn hình TV1 đã kết nối API thật
- **Trang xác minh công khai (`/xac-minh` và `/verify?recordId=...`) — [PublicPages.tsx](../frontend/src/features/public/PublicPages.tsx):** nhận cả tham số `code` và `recordId`, tự tra cứu on-chain khi mở từ QR, quét QR bằng camera, tải file gốc đối chiếu SHA-256, hiển thị Đợt thực tập, Địa chỉ hợp đồng, link giao dịch Polygonscan Amoy, và lý do thu hồi (nếu có).
- **Quản lý chứng nhận & ví phát hành (`/app/chung-nhan`) — [AdminPages.tsx](../frontend/src/features/admin/AdminPages.tsx):** quản lý ví `ISSUER_ROLE` (cấp/thu hồi), bảng chứng nhận kèm mã chứng nhận, mã băm, link Polygonscan Amoy, lý do lỗi + số lần thử lại (`failureReason`, `retryCount`), nhãn "Đã thay thế" (`replacedBy`), nút **Xử lý hàng đợi**, **Cấp cả đợt**, cấp chọn nhiều/đơn lẻ, **Thu hồi & cấp lại**, tải file chứng nhận, và khu vực ghi mã băm báo cáo cuối / phiếu đánh giá (BC-04).
- **Chứng nhận của Sinh viên (`/app/chung-nhan-cua-toi`) — [StudentPages.tsx](../frontend/src/features/student/StudentPages.tsx):** hiển thị mã chứng nhận, mã băm, link Polygonscan Amoy, mã QR SVG, nút **Tải file chứng nhận** gốc, **Sao chép link chia sẻ**, in chứng nhận và ghi chú thay thế nếu bị thu hồi.
- **Widget RAG Chatbot — [ChatbotWidget.tsx](../frontend/src/features/chatbot/ChatbotWidget.tsx):** gắn trên cả `PublicLayout` (Khách) và `AppLayout` (4 vai trò đăng nhập); hiển thị trích dẫn `[n] tài liệu – mục`, **câu hỏi gợi ý nối tiếp động** sau mỗi câu trả lời, **nhãn động cơ & độ trễ trực tiếp** (`Hybrid RAG · Qdrant HNSW · 11.14ms` / `1.15ms · cache`), tự khôi phục phiên và lịch sử hội thoại khi tải lại trang (F5), nút **Phiên mới**, tự tạo phiên mới nếu gặp `409` khi chuyển từ Khách sang đăng nhập.
- **Quản trị kho tri thức (`/app/tri-thuc-chatbot`) — [AdminKnowledgePage.tsx](../frontend/src/features/admin/AdminKnowledgePage.tsx):** bảng 16 tài liệu kèm số đoạn thật & thời gian chỉ mục, **thẻ giám sát Vector DB (`Qdrant HNSW · Healthy · số vector`)** và **thanh telemetry hiệu năng** (tên collection `internship_kb_chunks`, model `local-hash-v2-1024`, Hybrid Dense+BM25+RRF, cache hit/miss, độ trễ TB), thêm/sửa, tải tệp `.pdf/.docx/.md/.txt` ≤ 20 MB, ẩn/hiện, xóa (có xác nhận), **Đánh chỉ mục lại**, và thẻ **Thử truy xuất** theo từng vai trò.

---

## 4. Kết quả kiểm thử chuyên sâu (4 tầng)

### 4.1 Tổng hợp các bộ kiểm thử
| Tầng kiểm thử | Phạm vi & công cụ | Số lượng | Kết quả |
|---|---|---:|---|
| **Tầng 1 — Smart Contract** | Hardhat (`InternshipRegistry.test.js`: AccessControl, issue, revoke, verify, legacy ABI compat) | 34 | ✅ **34/34 PASS** |
| **Tầng 2 — Backend Unit Test** | xUnit (`BlockchainServiceTests`: 16; `TextProcessingTests` + `RagChatServiceTests`: 32 — gồm atomic revoke, BM25, QueryExpander, Multi-turn, Cache, Employer context, 4-role Privacy Guard, Unpublished Score Guard, Homonym Guard) | 48 | ✅ **48/48 PASS** |
| **Tầng 3 — API E2E Acceptance** | [acceptance_tv1.py](../backend/tests/e2e/acceptance_tv1.py) chạy trực tiếp trên **Polygon Amoy + Qdrant HNSW** (§15.9 + §16.4 + 3 case bổ sung) | 11 | ✅ **11/11 PASS** |
| **Tầng 4 — Deep Full-Stack Browser E2E** | Playwright điều khiển Frontend build thật ↔ Backend API ↔ **Qdrant HNSW** ↔ SQL Server ↔ **Polygon Amoy thật** (cả 5 vai trò, Multi-turn, Cache, NTD sâu, Blockchain) | 15 | ✅ **15/15 PASS** |
| **Build & Static Check** | `dotnet build`, `tsc -b`, `oxlint` (0 warn/0 err file TV1), `vite build` | — | ✅ **Sạch (0 error)** |

### 4.2 Chi tiết 13 kịch bản kiểm thử E2E chuyên sâu (Trình duyệt ↔ Backend ↔ Polygon Amoy)

Môi trường chạy: Frontend (`vite preview`) ↔ Backend `.NET 10` (cấu hình thật từ `dotnet user-secrets`) ↔ SQL Server 2022 (DB tạm `Internship_DeepE2E`, đã xóa sạch sau khi chạy) ↔ Hợp đồng `0xE0454e4131E3e579e899E355371E3E7578180ef1` trên **Polygon Amoy Testnet (`chainId 80002`)**.

#### A. Phân hệ Blockchain (8/8 PASS trên Polygon Amoy thật)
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

#### B. Phân hệ RAG Chatbot & Quản trị Kho tri thức (5/5 cụm kịch bản PASS qua đủ 5 vai trò)
| Mã | Kịch bản & quy tắc kiểm chứng | Thao tác thực tế | Bằng chứng & kết quả | KQ |
|---|---|---|---|---|
| **E2E-RAG-01** | **Admin KB UI:** CRUD + Upload `.md` + Thử truy xuất lọc quyền + Reindex | Trên `/app/tri-thuc-chatbot`: tạo tài liệu chỉ dành cho SV (`1.500.000đ`), upload file `.md` (NDA, công khai), thử truy xuất vai trò Khách vs SV, bấm **Đánh chỉ mục lại** | Tổng 8 tài liệu lập chỉ mục thành công; thử truy xuất Khách **không thấy** tài liệu SV, SV **thấy đúng**; reindex `200` | ✅ |
| **E2E-RAG-02** | **Chatbot Khách (`/`):** Tài liệu công khai + file upload + chặn tài liệu nội bộ & dữ liệu cá nhân | Hỏi về NDA (file vừa upload), hỏi chi phí đi lại (tài liệu chỉ SV), hỏi điểm `sv001` | NDA trả lời có trích dẫn; tài liệu SV trả `no-info`; hỏi điểm `sv001` bị chặn (`chỉ được xem thông tin công khai`) | ✅ |
| **E2E-RAG-03** | **Chatbot Sinh viên (§16.4 RAG-01/02/03) + F5 giữ lịch sử + Bảo mật 403/409** | `sv001` hỏi điều kiện TTTN, chi phí đi lại, điểm bản thân, điểm `sv002`, giá vàng SJC; nhấn F5 kiểm tra lịch sử; kiểm tra bảo mật API chéo phiên | Đúng `110 tín chỉ` + trích dẫn Quy chế, đúng `1.500.000đ`, đúng điểm `8,5`, chặn hỏi `sv002`, giá vàng trả `no-info` gợi ý Giáo vụ; F5 khôi phục nguyên lịch sử; `sv002` đọc phiên `sv001` → **`403`**, Admin đọc → **`200`**, dùng lại phiên Khách sau login → **`409`**, SV vào Admin KB → **`403`** | ✅ |
| **E2E-RAG-04** | **§16.4 RAG-04:** Giáo vụ ẩn/hiện/xóa tài liệu qua UI | Bấm **Ẩn** Quy chế → SV hỏi công thức điểm → bấm **Hiện** → SV hỏi lại → bấm **Xóa** 2 tài liệu test (xác nhận confirm dialog) | Khi ẩn **không còn trích dẫn** Quy chế; bật lại trích dẫn bình thường; sau xóa sạch còn đúng 6 tài liệu mẫu | ✅ |
| **E2E-RAG-05** | **Chatbot 3 vai trò còn lại qua UI:** Giáo vụ, Giảng viên, Nhà tuyển dụng | Đăng nhập lần lượt `admin`, `gv001`, `hr@fpt-demo.vn` và hỏi trên `ChatbotWidget` | Giáo vụ thấy tài liệu `ISSUER_ROLE` + thống kê; GV thấy đúng **4 sinh viên hướng dẫn**; NTD thấy đúng **hạn phản hồi Offer 72 giờ** kèm trích dẫn | ✅ |

#### C. Kết quả E2E chuyên sâu đợt tối ưu Qdrant HNSW + Hybrid RAG + Nhà tuyển dụng (15/15 Browser E2E + 11/11 API E2E PASS)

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

## 5. Các lỗi thực tế đã phát hiện và khắc phục trong quá trình kiểm thử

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

## 6. Sai khác có chủ đích so với BA v1.3

| Mục trong BA v1.3 | Thực tế triển khai | Lý do kỹ thuật |
|---|---|---|
| `pgvector` (PostgreSQL) | **Vector DB chuyên dụng Qdrant v1.13.4 (HNSW Cosine)** chạy Docker song song với SQL Server 2022 (`kb_chunks`), có cơ chế tự động fallback sang SQL Server nếu Qdrant tắt | Toàn dự án dùng SQL Server 2022 (không có `pgvector`). Bổ sung Qdrant HNSW + Okapi BM25 + RRF + Versioned Cache đạt chuẩn kiến trúc RAG hiệu năng cao (~11–15 ms lạnh, ~1,15 ms cache) mà vẫn miễn phí 100% và an toàn khi vận hành |
| LLM tổng hợp câu trả lời | Mặc định dùng `AnswerComposer` tổng hợp tự nhiên theo vai trò + lọc trùng Jaccard + trích dẫn `[n]` (grounded 100%); hỗ trợ bật LLM qua cấu hình (`Rag:Llm:Provider = openai`) | Miễn phí, chạy offline được, không bịa thông tin khi bảo vệ đồ án |
| Tiền tố `/api/blockchain/...` | Dùng `/api/certificates/...` | Giữ nhất quán với các màn hình Frontend hiện hữu; đã cập nhật đồng bộ trong [BA_ThanhVien1_Blockchain_RAG.md](BA_ThanhVien1_Blockchain_RAG.md) |

---

## 7. Danh mục tệp bàn giao của Thành viên 1

- **Smart Contract & Hardhat:** `backend/contracts/InternshipRegistry.sol`, `hardhat.config.js`, `package.json`, `scripts/deploy.js`, `scripts/new-wallet.js`, `scripts/balance.js`, `test/InternshipRegistry.test.js`, `README.md`, `.gitignore`.
- **Hạ tầng Vector DB:** `docker-compose.yml` (service `qdrant/qdrant:v1.13.4`, container `internship-qdrant`, cổng `6333`/`6334`).
- **Backend — Blockchain:** `BlockchainService.cs`, `PolygonAmoyBlockchainGateway.cs`, `SimulatedBlockchainGateway.cs`, `Workers.cs`, `EvaluationService.cs` (BR-19), `Endpoints.cs`, `appsettings.json`, `Internship.Api.csproj` (`UserSecretsId`).
- **Backend — RAG Hiệu năng cao & KB:** `KnowledgeEntities.cs`, `IRagProviders.cs`, `RagOptions.cs`, `VietnameseText.cs`, `VectorMath.cs`, `QueryExpander.cs`, `Bm25Scorer.cs`, `RagQueryCache.cs`, `LocalHashingEmbeddingProvider.cs`, `TextChunker.cs`, `KnowledgeIndexer.cs`, `ChatBusinessContext.cs`, `AnswerComposer.cs`, `RagChatService.cs`, `KnowledgeBaseService.cs`, `QdrantVectorStore.cs`, `OpenAiCompatibleProviders.cs`, `DocumentTextExtractor.cs`, `KnowledgeBaseSeeder.cs`, `DatabaseExtensions.cs`.
- **Frontend:** `src/lib/api.ts`, `src/lib/kb.ts`, `src/data/types.ts`, `src/data/store.tsx`, `src/app/router.tsx`, `src/features/chatbot/ChatbotWidget.tsx`, `src/features/admin/AdminKnowledgePage.tsx`, `src/features/admin/AdminPages.tsx`, `src/features/public/PublicPages.tsx`, `src/features/student/StudentPages.tsx`.
- **Kiểm thử & Tài liệu:** `backend/tests/Internship.Application.UnitTests/Blockchain/BlockchainServiceTests.cs`, `.../Rag/TextProcessingTests.cs`, `.../Rag/RagChatServiceTests.cs`, `backend/tests/e2e/acceptance_tv1.py`, `docs/BA_ThanhVien1_Blockchain_RAG.md`, `docs/BaoCao_ThanhVien1.md`.

---

## 8. Hướng dẫn chạy lại demo & kiểm thử trước hội đồng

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
