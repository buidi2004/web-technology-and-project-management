# BÁO CÁO NGHIỆM THU — THÀNH VIÊN 1 (NHÓM TRƯỞNG)
## Phân hệ Blockchain, Trợ lý ảo RAG Chatbot, Thực tập & Theo dõi quá trình

> **Dự án:** Hệ thống Quản lý Thực tập — Trường Đại học Đồng Tháp (DThU)  
> **Ngày hoàn thiện & nghiệm thu:** 16/12/2026 (cập nhật live production 02/01/2027) · **Trạng thái:** ✅ **Hoàn thành 100%**  
> **Thành viên phụ trách:** Thành viên 1 (Nhóm trưởng) — **Bùi Dĩ**  
> **Đặc tả đối chiếu:** [BA_ThanhVien1_NhomTruong.md](../ba/BA_ThanhVien1_NhomTruong.md) · [BA_He_thong_Quan_ly_Thuc_tap.md](../../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.6)  
> **Bổ sung live production (02/01/2027):** xem **Phần D** — **OCR Modal GPU (`OCR_PROVIDER=modal`)**, **RAG Chatbot live VPS (`Gemini + Qdrant 105 vector`)**, **Blockchain Hardhat EVM thật (`chainId: 31337`, `15` bản ghi on-chain)**, security `14/14`, tải `5.000` request, CI/CD `11 tầng / 22 job`, vá lỗi BE↔FE.

---

## 0. Tổng hợp nghiệm thu toàn diện

| Lớp kiểm chứng | Phạm vi & Công cụ | Kết quả | Điểm nhấn kỹ thuật |
|---|---|---|---|
| **Backend Unit & Cross-Module E2E** | `Internship.Domain.UnitTests` (`9`) + `Internship.Application.UnitTests` (`97`) | ✅ **106/106 PASS** | `dotnet build` & `dotnet test`: **0 Warning, 0 Error** |
| **Smart Contract Hardhat** | `InternshipRegistry.sol` (Polygon Amoy `ChainId 80002`) | ✅ **34/34 PASS** | OpenZeppelin `AccessControl`, không PII (`BR-18`) |
| **Frontend Build & Lint** | `tsc -b && vite build` + `oxlint` | ✅ **0 Error / 0 Cảnh báo** | Bundle chính giảm **-71,7%** gzip (`316 kB → 89,54 kB`) |
| **RAG Qdrant HNSW + Gemini AI** | Qdrant `v1.13.4` (`768d`), `gemini-3.5-flash-lite`, `36` tài liệu (`104` vector) | ✅ **20/20 Benchmark · 30/30 Live** | Avg Benchmark `334,47 ms`; Cache hit `0,86–1,17 ms`; `0` HTTP 5xx |
| **E2E SQL Server 2022 (Thực tập)** | [acceptance_tv4.py](../../backend/tests/e2e/acceptance_tv4.py) trên `Internship_E2E_TV4` | ✅ **20/20 PASS** | Bao gồm `15` ca Negative RBAC `403`, chống IDOR, `BR-01..26` |
| **Benchmark SQL Thực tập & Theo dõi** | `15` kịch bản × `7` lượt trên SQL Server 2022 (`60/60` API đồng bộ) | ✅ **105/105 PASS** | `avg = 3,28 ms`, `P50 = 3,08 ms`, `P95 = 5,84 ms` |
| **Full-Stack Browser E2E** | Playwright (`http://localhost:5174` ↔ `:5000` ↔ Amoy/Qdrant/SQL) | ✅ **27/27 ca PASS (5 vai trò)** | `15` ca Blockchain/RAG + `12` màn hình Thực tập (`0` console error) |

> **Lưu ý:** Các định danh kiểm thử gốc trong mã nguồn (`acceptance_tv4.py`, `Internship_E2E_TV4`, `E2E-TV4-xx`, `TV4-E2E-xx`) được giữ nguyên để không ảnh hưởng bộ test tự động.

---

## Phần A — Blockchain (Chứng nhận số) & Trợ lý ảo RAG Chatbot

### 1. Kiến trúc & Thông số triển khai

```mermaid
flowchart LR
    FE["Frontend React: /xac-minh · /app/chung-nhan · ChatbotWidget · /app/tri-thuc-chatbot"] --> API["ASP.NET Core Minimal API (:5000)"]
    API --> SQL[("SQL Server 2022")]
    API --> QD["Qdrant v1.13.4 HNSW (768d / 1024d) + Fallback SQL"]
    API --> GEM["Gemini API (gemini-3.5-flash-lite + gemini-embedding-001)"]
    API --> BC["Polygon Amoy Testnet (ChainId 80002)"]
```

> **Mô tả kiến trúc (Text fallback):** Frontend React kết nối Backend `.NET 10` qua REST/JWT cho `30` API Blockchain & RAG (`14` Blockchain + `16` Chat/KB). Hệ thống lưu trữ dữ liệu quan hệ trên SQL Server 2022, truy xuất vector qua Qdrant HNSW (tự fallback SQL nếu Qdrant tắt), sinh câu trả lời bằng Gemini API (fallback `AnswerComposer` nếu offline/HTTP `429`), và ghi nhận `recordId` + `SHA-256` lên Smart Contract `InternshipRegistry` trên Polygon Amoy.

| Hạng mục | Kết quả triển khai thực tế |
|---|---|
| **Smart Contract** | [InternshipRegistry.sol](../../backend/contracts/InternshipRegistry.sol) — mốc 16/12: `0xE0454e4131E3e579e899E355371E3E7578180ef1` (Polygon Amoy `80002`, ví `ISSUER_ROLE`: `0x67151f22a6a64fC5C0D8d8E18149557b0caE3CB1`). **Live VPS 02/01/2027:** `0x5FbDB2315678afecb367f032d93F642f64180aa3` (Hardhat EVM `chainId: 31337`, `BLOCKCHAIN_SIM=false`, ví issuer `0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266`, **`15` bản ghi on-chain thật** — xem **Phần D.10**). |
| **Backend Blockchain** | `BlockchainService`, `BlockchainWorker` (mỗi 15s), `PolygonAmoyBlockchainGateway` (`GasLimit = 250,000`), atomic `RevokeAsync` (`BR-19`), chặn mở khóa điểm khi còn chứng nhận hiệu lực (`BR-17`, `409 Conflict`), khóa ký qua `user-secrets` (`BR-21`). |
| **Pipeline Hybrid RAG** | Qdrant HNSW + Okapi BM25 (`k1=1.5, b=0.75`) + RRF (`k=60`) + Reranker + Diversity Cap (`maxPerDoc = 2`) + Lazy SQL Embedding Fetching + Pre-Retrieval Prompt-Injection Guard (`0 ms`) + `QueryExpander` (viết tắt/teencode/multi-turn) + Answer Cache theo bản (`0,86–1,17 ms`). |
| **Kho tri thức & Đề xuất DN** | `36` tài liệu chuẩn (`26` cốt lõi + `10` Markdown nhúng `KbMarkdown/27..36_*.md` → mốc 16/12: `104` vector; **live VPS 02/01/2027: `105` vector `768d`**), phân quyền 5 vai trò (`Guest`, `Student`, `Lecturer`, `CompanyMember`, `Admin`), đề xuất công ty đa tín hiệu theo ngành/kỹ năng/khu vực/phụ cấp. |
| **Frontend UI** | `/xac-minh` & `/verify`, `/app/chung-nhan`, `/app/chung-nhan-cua-toi`, `/app/tri-thuc-chatbot` (Telemetry + Analytics + Benchmark), `ChatbotWidget` (5 vai trò, mở rộng, trích dẫn bấm được, gợi ý nối tiếp). |

### 2. Kết quả kiểm thử Blockchain & RAG Chatbot

| Hạng mục kiểm thử | Số lượng & Phạm vi | Kết quả thực tế |
|---|---|---|
| **Hardhat Smart Contract** | `34` test (`AccessControl`, `issue`, `revoke`, `verify`, ABI cũ) | ✅ **34/34 PASS** |
| **Unit Test Blockchain & RAG** | `64` xUnit test (`BlockchainServiceTests`: `18`, `TextProcessingTests`: `12`, `RagChatServiceTests`: `34`) | ✅ **64/64 PASS** |
| **API E2E Amoy + Qdrant** | [acceptance_tv1.py](../../backend/tests/e2e/acceptance_tv1.py) (§15.9 + §16.4 trên Amoy block `55532490`) | ✅ **11/11 PASS** |
| **Admin KB Benchmark** | `POST /api/admin/kb/benchmark` (`20` kịch bản: 5 vai trò, viết tắt sâu `sv sptin`/`tcnh`/`khmt`, RBAC, Prompt Injection, Multi-turn, ngoài phạm vi) | ✅ **20/20 (100%)** · Avg `334,47 ms` |
| **Stress Live 5 vai trò + Gemini** | `30` câu hỏi thực tế (`A01`–`G01`: Quy chế, Đề xuất DN, RBAC 5 vai trò, Đồng âm, Injection, SmallTalk, Multi-turn, Cache) | ✅ **30/30 (100%)** · `P50 = 1.870,3 ms`, `P95 = 5.428,8 ms`, Cache `0,92–1,17 ms` |
| **Browser E2E (Playwright)** | `8` kịch bản Blockchain trên Amoy + `7` cụm kịch bản RAG/Failover Qdrant/5 vai trò | ✅ **15/15 PASS** (`0` console error, `0` HTTP 5xx) |

### 3. Các lỗi trọng yếu & Tối ưu hiệu năng RAG/Blockchain đã hoàn thành
- **Blockchain:** Bổ sung `GasLimit = 250,000` & `[FunctionOutput]` cho Nethereum; sửa endpoint `/certificates/issuers` & `mapCertificate`; nối ghi hash `BC-04` về API thật; hỗ trợ song song `/verify?recordId=` & `/xac-minh?code=`; bảo đảm atomic `RevokeAsync(reissue: true)` trước khi `SaveChangesAsync`.
- **Bảo mật & Ngữ nghĩa RAG:** Xóa ánh xạ `"ty"`/`"be"` gây hỏng ngữ nghĩa bảo mật NTD (`C08`: FAIL → PASS `guard` `0 ms`); thêm bộ lọc Prompt Injection xác định đầu `CheckPrivacyAsync` (`0 ms`); chặn `isMajorSelfIntro` khi câu hỏi hỏi quy chế (`asksRegulation`); chặn đồng âm RRF ngoài phạm vi (*"giá vàng"* vs *"đánh giá"*); tách `ChunkTargetChars = 650`.
- **Hiệu năng RAG & Cache:** Đưa `TryGetAnswer` lên trước bước retrieval theo khóa chuẩn hóa `ExpandedQuery` (cache hit `0,86–1,17 ms`); áp dụng Lazy SQL Embedding Fetching (giảm ~95–100% tải vector nhị phân khi Qdrant hoạt động); `StatsAsync`/`AnalyticsAsync` dùng `GroupBy` SQL; `VerifyAsync` kiểm tra on-chain trước bỏ qua JOIN 5 bảng khi `NotFound`/`Mismatch` (`P50` giảm `29,9%`).

---

## Phần B — Phân hệ Thực tập & Theo dõi quá trình

### 1. Kiến trúc & Phạm vi đã triển khai

```mermaid
flowchart LR
    UI["Frontend (12 màn hình · 4 vai trò: SV · GV · NTD · Giáo vụ)"] --> API["30 API Endpoints (Endpoints.cs)"]
    API --> SVC["InternshipService (632 dòng) · TrackingService (282 dòng) · ScoringCalculator"]
    SVC --> DB[("SQL Server 2022 + 5 Composite Indexes")]
```

> **Mô tả kiến trúc (Text fallback):** `12` màn hình lazy-loaded cho 4 vai trò kết nối đồng bộ `30/30` API trên `Endpoints.cs` (`13` `/internships`, `2` `/change-requests`, `13` `MapTracking`, `2` `auto-assign`/`unregistered`), xử lý nghiệp vụ qua `InternshipService`, `TrackingService` và `ScoringCalculator`, tối ưu truy vấn bằng SQL projection 0-`Include` và 5 composite index trên SQL Server 2022.

### 2. Tổng hợp kết quả kiểm thử Thực tập & Theo dõi (5 tầng)

| Tầng kiểm thử | Phạm vi & Tệp nguồn | Số lượng | Kết quả |
|---|---|---:|---|
| **Domain Unit Test** | [ScoringCalculatorTrackingTests.cs](../../backend/tests/Internship.Domain.UnitTests/ScoringCalculatorTrackingTests.cs) (`BR-11`, `BR-12`, `BR-23`) | 9 | ✅ **9/9 PASS** |
| **Application TDD Test** | [InternshipServiceTests.cs](../../backend/tests/Internship.Application.UnitTests/Internship/InternshipServiceTests.cs) (`17`) + [TrackingServiceTests.cs](../../backend/tests/Internship.Application.UnitTests/Internship/TrackingServiceTests.cs) (`10`) | 27 | ✅ **27/27 PASS** |
| **E2E Liên thông 5 phân hệ** | [InternshipEndToEndWorkflowTests.cs](../../backend/tests/Internship.Application.UnitTests/Internship/InternshipEndToEndWorkflowTests.cs) (`TV2 → TV3 → Nhóm trưởng → TV5 → Blockchain`) | 2 | ✅ **2/2 PASS** (`106/106` toàn Backend) |
| **SQL Server Real E2E** | [acceptance_tv4.py](../../backend/tests/e2e/acceptance_tv4.py) (`Internship_E2E_TV4`: upload/download JWT, `BR-01..26`, `15` Negative RBAC) | 20 | ✅ **20/20 PASS** |
| **RBAC & SQL Benchmark** | `26` ca RBAC live + `105` lượt đo hiệu năng (`15` kịch bản × `7` lượt trên `:5000`) | 26 + 105 | ✅ **PASS** (`avg = 3,28 ms`, `P50 = 3,08 ms`, `P95 = 5,84 ms`) |
| **Browser E2E (Playwright)** | Toàn bộ `12/12` màn hình Thực tập qua 4 vai trò (`E2E-TV4-01..12` trên `:5174`) | 12 | ✅ **12/12 PASS** (`0` console error, `0` HTTP 5xx) |

### 3. Tổng hợp các tối ưu & Sửa lỗi cốt lõi (4 nhóm)
1. **Bảo mật RBAC & Chống IDOR:** Giới hạn `GET /api/change-requests` không cho `CompanyMember` (`403`); chặn NTD xem hồ sơ `Draft`; kiểm tra quyền sở hữu `AttachmentId` trong `SubmitLogAsync`; dùng `api.downloadFile` kèm JWT cho toàn bộ giấy tiếp nhận, minh chứng, đề cương, báo cáo.
2. **Toàn vẹn nghiệp vụ & Vòng đời trạng thái:** Vá camelCase `PayloadJson` đổi nơi `BR-13` (duyệt 2 cấp GVHD → Giáo vụ, bảo toàn nhật ký); đồng bộ hoàn chỉ tiêu `BR-22` (chỉ mở `Open` khi còn hạn); bổ sung `PeriodConfig.MaxReviewStudents = 15` (`BR-26`); chặn duyệt báo cáo `v1` cũ, chặn thao tác trên hồ sơ `Cancelled`/`Rejected`, chặn Mentor hủy xác nhận sau khi GVHD đã `Approved`.
3. **Hiệu năng Backend, Index & Frontend Bundle:** Dùng `AuthorizeReadAsync` 0-JOIN (`P50` `/logs` giảm `20,6%` xuống `1,96 ms`); chuyển sang SQL `.Select(...)` projection; thêm 5 composite index tự tạo qua `EnsureMissingIndexesAsync`; sửa vòng tham chiếu JSON tại `PUT /api/meetings/{id}` bằng `MeetingDto`; kích hoạt `React.lazy` + code splitting đưa bundle chính từ `316 kB` gzip xuống **`89,54 kB`** (`-71,7%`), `0` cảnh báo Vite.
4. **Đồng bộ `30/30` API FE ↔ BE:** Bổ sung `CompanyFeedbackDto` & metadata học vụ trong `InternshipDto`; nối `GET /api/periods/{id}/unregistered`, `POST /api/internships/{id}/cancel`, `GET /api/lagging-students` (`BR-24`) và giữ form/modal khi API trả lỗi.

### 4. Sai khác có chủ đích so với BA v1.3
- **Vector DB Qdrant + Fallback SQL Server** thay cho `pgvector` vì toàn giải pháp dùng SQL Server 2022; hỗ trợ song song Gemini AI + fallback `AnswerComposer` offline.
- **Tiền tố `/api/certificates/...`** thay `/api/blockchain/...` và tách riêng **`POST /api/internships/{id}/assign-company`** (`Admin`) để bảo toàn RBAC & khớp UI hiện hữu.
- **Tải tệp bằng `api.downloadFile` + `RefreshStatusesAsync` 2 nhánh (SQL `ExecuteUpdateAsync` / InMemory fallback)** nhằm bảo mật JWT đa cổng và giữ tốc độ Unit Test TDD.

---

## Phần C — Danh mục bàn giao & Hướng dẫn kiểm thử thống nhất

### 1. Danh mục tệp bàn giao chính của Nhóm trưởng
- **Smart Contract & Hạ tầng:** `backend/contracts/InternshipRegistry.sol`, `deploy.js`, `test/InternshipRegistry.test.js`, `docker-compose.yml` (`sqlserver` + `qdrant`).
- **Backend Domain & Infrastructure:** `InternshipEntities.cs`, `RecruitmentEntities.cs`, `SystemEntities.cs`, `KnowledgeEntities.cs`, `InternshipEnums.cs`, `ScoringCalculator.cs`, `AppDbContext.cs`, `DatabaseExtensions.cs`, `PolygonAmoyBlockchainGateway.cs`, `QdrantVectorStore.cs`, `GeminiProviders.cs`, `KbMarkdown/27..36_*.md`.
- **Backend Application & API:** `BlockchainService.cs`, `RagChatService.cs`, `KnowledgeBaseService.cs`, `InternshipService.cs`, `TrackingService.cs`, `EvaluationService.cs` (`BR-19`), `Endpoints.cs` (`60` API), `Services/Rag/*`.
- **Frontend:** `types.ts`, `api.ts`, `store.tsx`, `router.tsx`, `ChatbotWidget.tsx`, `AdminKnowledgePage.tsx`, `PublicPages.tsx`, `StudentPages.tsx`, `LecturerPages.tsx`, `LecturerAppointmentsPage.tsx`, `EmployerPages.tsx`, `AdminPages.tsx`, `AdminRequestsPage.tsx`.
- **Kiểm thử & Tài liệu:** `ScoringCalculatorTrackingTests.cs`, `BlockchainServiceTests.cs`, `TextProcessingTests.cs`, `RagChatServiceTests.cs`, `InternshipServiceTests.cs`, `TrackingServiceTests.cs`, `InternshipEndToEndWorkflowTests.cs`, [acceptance_tv1.py](../../backend/tests/e2e/acceptance_tv1.py), [acceptance_tv4.py](../../backend/tests/e2e/acceptance_tv4.py), [BA_ThanhVien1_NhomTruong.md](../ba/BA_ThanhVien1_NhomTruong.md), [BaoCao_ThanhVien1_NhomTruong.md](BaoCao_ThanhVien1_NhomTruong.md).

### 2. Lệnh chạy kiểm thử & Demo hội đồng
```bash
# 1. Smart Contract (34 PASS) & Backend Unit/E2E Tests (106 PASS, 0 Warning)
(cd backend/contracts && npm test)
(cd backend && dotnet build && dotnet test)

# 2. Build & Lint Frontend (0 Error)
(cd frontend && npm run build && npm run lint)

# 3. Khởi chạy hạ tầng & ứng dụng (SQL Server + Qdrant + Backend :5000 + Frontend :5174)
docker compose up -d sqlserver qdrant
(cd backend/src/Internship.Api && dotnet run --launch-profile http)
(cd frontend && npm run preview -- --port 5174)

# 4. Chạy bộ E2E tự động (tùy chọn)
python3 backend/tests/e2e/acceptance_tv1.py
BASE=http://127.0.0.1:5098/api DEMO_DB=Internship_E2E_TV4 python3 backend/tests/e2e/acceptance_tv4.py
```

---

## Phần D — Bổ sung nghiệm thu theo lịch sử commit (26/12/2026 → 02/01/2027)

> **Bổ sung ngày 02/01/2027** theo yêu cầu rà soát `git log` của Thành viên 1 (tác giả `buidi` / `Dĩ Bùi`). Phần A–C phản ánh mốc nghiệm thu 16/12/2026; Phần D tổng hợp các hạng mục TV1 đã hoàn thiện sau mốc đó (kể cả các PR tích hợp do TV1 đứng tên hỗ trợ TV2–TV5).

### D.1. Tổng hợp nghiệm thu cập nhật (đến 02/01/2027)

| Lớp kiểm chứng | Phạm vi & Công cụ | Kết quả | Điểm nhấn |
|---|---|---|---|
| **Backend Unit Test (Release)** | `Internship.Domain.UnitTests` (`20`) + `Internship.Application.UnitTests` (`214`) | ✅ **234/234 PASS** | Gồm `12` test OCR P1 mới; build `0` Warning / `0` Error |
| **Smart Contract Hardhat** | `InternshipRegistry.sol` | ✅ **34/34 PASS** | Không đổi so với mốc 16/12 |
| **RAG Benchmark & Live** | Qdrant HNSW + Gemini | ✅ **20/20** benchmark · **30/30** live | Không đổi |
| **E2E hiện hành (SQL Server thật)** | TV2 `8/8`, TV4 `20/20`, TV5 `15/15`, TV2-TV4-TV5 `5/5`, TV1-TV2-TV4-TV5 `5/5`, Security `SEC-01..14` `14/14`, P1 OCR `11/11` | ✅ **78/78 PASS** | Chưa kể `acceptance_tv1.py` (`11/11` Blockchain/RAG) |
| **Kiểm thử chịu tải** | `load_test_5000req.py` — `5.000` request, `100 CCU`, 9 endpoint | ✅ **5.000/5.000 HTTP 200** | `P95` `710.17 → 356.92 ms` (đạt SLA `< 500 ms`), RPS `+14.4%` |
| **Python Worker OCR** | `ai-worker/test_worker_logic.py` | ✅ **6/6 PASS** | Schema JSON, MST 10/13, chia lô trang, CER |
| **Frontend Build & Lint** | `tsc -b && vite build` + `oxlint` | ✅ **0 Error** | Bundle chính `77.17 kB` gzip |
| **CI/CD** | `.github/workflows/ci.yml` | ✅ **DAG 11 tầng / 22 job** | Build, security/zero-mock scan, E2E matrix, GHCR, deploy VPS, smoke, auto merge/PR, back-sync |
| **Live VPS + Netlify (02/01/2027)** | `OCR_PROVIDER=modal` · `Gemini` Chat + `Qdrant 105` vector · `Hardhat EVM 31337` | ✅ **Live & Verified** | `5` job OCR thật (`11.7 s` avg), `15` bản ghi on-chain thật, `12/12` `Valid`/`Mismatch` |

### D.2. Phân hệ OCR & Trích xuất tài liệu — P1 Zero-Mock (TV1)

| Hạng mục | Kết quả thực tế |
|---|---|
| **Kiến trúc** | 1 bảng mới `document_extraction_jobs` + 2 enum (`ExtractionTaskType`, `ExtractionJobStatus`); `DocumentExtractionService`, `ExtractionValidator`, `DocumentExtractionWorker`, `PdfTextInspector`; provider `disabled` (fail-closed) / `modal` (GPU L4 zero-retention) / `gemini` (Gemini Vision) |
| **API** | 8 endpoint mới: `/api/extractions` (POST, GET stats, GET `{id}`, GET `entity/{type}/{id}`, POST `{id}/final`), `/api/admin/companies/{id}/extract-proof`, `/api/admin/kb/documents/{id}/ocr`, `/api/admin/kb/documents/{id}/approve-ocr` |
| **Frontend** | `ExtractionComparisonPanel` (đối chiếu khai báo vs AI + cờ cảnh báo), OCR GPKD ở Admin, thẻ thống kê OCR theo provider/`byTask`, duyệt nội dung OCR vào Qdrant ở Admin KB, opt-in consent + điền nháp giấy tiếp nhận ở Sinh viên |
| **Kết quả kiểm thử** | `acceptance_p1_ocr.py` **11/11 PASS** (consent `400`, digital PDF + cache SHA-256, 5 cờ mismatch/MST/địa chỉ, 5/5 RBAC/IDOR, Modal contract 6/6 + retry `500`, GPU down vẫn `200`); `0` mock trong `src/`; `0` rò rỉ PII trong log; RAM `internship-api` đỉnh `189.9 MiB` |
| **Tài liệu chi tiết** | [BaoCao_P1_OCR_Vision_TV1.md](../chuyen-de/BaoCao_P1_OCR_Vision_TV1.md) |

### D.3. Đối chiếu BE ↔ FE & vá lỗi audit (02/01/2027)

Các nhóm lỗi audit trong [loi-md-59.md](../chuyen-de/loi-md-59.md) đã được TV1 xử lý trên FE:

- **Endpoint BE chưa có UI:** thêm giao diện Email Outbox thất bại + nút Thử lại; nối `/dashboard/company` cho EmployerDashboard; bổ sung method client cho `companies/{id}`, `kb/documents/{id}`, `extractions/stats`, `extractions/{id}/final`.
- **Field BE bị cắt/hiển thị sai:** bổ sung cấu hình đợt (`maxApplicationsPerStudent`, `offerExpiryDays`, `changeCompanyWindowWeeks`, `evaluationOpenBeforeEndDays`, `passScore`); hiển thị `topCompanies`; hiển thị `revokedAt`/`revokeReason` trang verify; giữ metadata giảng viên cho admin; hiện loại đợt trên dashboard.
- **Dữ liệu bịa/fallback:** bỏ fallback giả trong `recruitment.ts`, bỏ `offerExpiresAt = updatedAt + 72h`, bỏ default portal stats.
- **Lỗi bị nuốt:** báo lỗi khi tải dữ liệu (`loadSessionData`/`hydratePublic`), `companyMembers`, thống kê KB, rubric fallback, polling notifications; bọc try/catch `extractCompanyProof`.
- **Khác:** nhãn EVM chainId động, `contractAddress` trên chứng nhận admin/SV, loading skeleton, sửa đếm điểm khóa chưa công bố, nhãn đợt SV, wrap hash chứng nhận, empty state NTD, mặc định light theme, sửa `daysLeft()` dùng giờ thực.
- **Sản phẩm bàn giao:** `docs/chuyen-de/loi-md-59.md` (commit kèm repo); các bản xuất `.docx` + `.pptx` lưu cục bộ (02/01/2027).

### D.4. Kiểm thử bảo mật, biên dữ liệu & chống IDOR

- `acceptance_security_edge_cases.py` — **`14/14 PASS`**: SQLi/XSS (`SEC-01`), biên đầu vào & pagination (`SEC-02`), upload traversal/magic bytes (`SEC-03`), JWT (`SEC-04`), IDOR chéo doanh nghiệp (`SEC-05`), biên JobPost (`SEC-06`), biên Blockchain (`SEC-07`), publish đồng thời `5×204` + điểm biên (`SEC-08`), tài khoản (`SEC-09`), Portal CMS (`SEC-10`), CORS (`SEC-11`), health (`SEC-12`), ChangeRequest/Report/Meeting (`SEC-13`), Application & Company (`SEC-14`).
- Chi tiết: [BaoCao_KiemThu_E2E_BaoMat_Va_Bien.md](../chuyen-de/BaoCao_KiemThu_E2E_BaoMat_Va_Bien.md).

### D.5. Hiệu năng & chịu tải 5.000 request

- Tối ưu `PublicPortalCache` lưu sẵn `byte[]` UTF-8 JSON cho `/api/public/portal` (`460.574` bytes), gỡ `UseRateLimiter()` trùng, bắt `BadHttpRequestException → 400`.
- Kết quả: `5.000/5.000` HTTP `200`, `0` lỗi 5xx; thời lượng `7.98 s → 6.97 s`; RPS `626.9 → 717.4` (`+14.4%`); `Avg` `139.91 → 137.61 ms`; `P95` `710.17 → 356.92 ms` (`-49.7%`); `P99` `839.11 → 625.14 ms`; `public_portal` nhanh hơn `6.9×` Avg / `-78%` P95.
- Hồi quy: `219/219` unit test Release PASS, E2E TV2 `8/8`, TV5 `15/15`, liên thông `5/5`.
- Chi tiết: [BaoCao_HieuNang_Va_ChiuTai_5000Req.md](../chuyen-de/BaoCao_HieuNang_Va_ChiuTai_5000Req.md).

### D.6. CI/CD & triển khai production

| Hạng mục | Chi tiết |
|---|---|
| **Pipeline** | `.github/workflows/ci.yml`: 11 tầng / 22 job — chuẩn bị scope → build/static song song 6 nhánh (backend, frontend, mobile, contract, ai-worker, docs) → unit + security/zero-mock scan + Docker GHCR → E2E matrix (TV3, TV2/4/5, 3C) → backend gate → CI gate → auto-merge `develop` + auto-PR `main` → deploy VPS → smoke verify VPS/Netlify → back-sync `main → develop` → pipeline report |
| **Container & prod** | `backend/Dockerfile`, `backend/.dockerignore`, `docker-compose.prod.yml` (`env_file: .env`, `DocumentExtraction__Provider`, `DocumentExtraction__ConsentRequired`, persist DataProtection keys), `netlify.toml` proxy `/api` (timeout 26s), CORS `https://dthu-internship.netlify.app` |
| **Kiểm soát** | Quét `0` class mock production, quét secret/private key, xác nhận `appsettings` không chứa `PrivateKey`, kiểm tra Markdown/Mermaid/link, Expo TypeScript check |

### D.7. Tích hợp & ổn định liên module (TV2–TV5) do TV1 thực hiện

- **TV4:** vá `FileService`/`PortalService`, tải tệp JWT, audit/modal, `PublicPortalCache`, tích hợp BA-TV4 + CV guard, chặn rò dữ liệu nháp khi đổi đợt.
- **TV2:** siết đóng đợt/ngày UTC, mở khóa tạm, validate độ dài hồ sơ, CSV BOM, E2E thật `8/8`.
- **TV5:** tối ưu `DashboardService` + E2E `15/15`, chặn ghi điểm đợt `Closed` (`409`) + E2E liên thông `5/5`, đồng bộ seed SV001, E2E phụ thuộc TV1-TV2-TV4-TV5 `5/5`.
- **TV3:** vá CV admin guard, Offer terms UTC, bộ E2E TV3.
- **Khác:** mobile Expo cập nhật + job TypeScript, `run.sh` macOS, sửa đồng hồ `daysLeft()`, ẩn `App_Data/uploads` khỏi git.

### D.8. Danh mục tệp bổ sung bàn giao

- **Backend:** `Services/DocumentExtractionService.cs`, `Services/Extraction/ExtractionModels.cs`, `Services/Extraction/ExtractionValidator.cs`, `Abstractions/IDocumentExtraction.cs`, `Common/Options/DocumentExtractionOptions.cs`, `Domain/Entities/DocumentExtractionEntities.cs`, `BackgroundJobs/DocumentExtractionWorker.cs`, `Infrastructure/Extraction/*` (`Disabled`, `Modal`, `GeminiVision`, `PdfTextInspector`), `Endpoints.cs` (8 endpoint OCR), `docker-compose.prod.yml`, `Dockerfile`.
- **AI Worker:** `ai-worker/modal_worker.py`, `benchmark_models.py`, `test_worker_logic.py`, `README.md`.
- **Frontend:** `components/ExtractionComparisonPanel.tsx`, cập nhật `AdminKnowledgePage.tsx`, `AdminPages.tsx`, `StudentPages.tsx`, `DashboardPage.tsx`, `EmployerPages.tsx`, `PublicPages.tsx`, `store.tsx`, `types.ts`, `recruitment.ts`, `api.ts`, `use-rubric-template.ts`, `format.ts`, `theme.ts`.
- **Kiểm thử:** `Extraction/DocumentExtractionServiceTests.cs`, `Extraction/ExtractionValidatorTests.cs`, `backend/tests/e2e/acceptance_p1_ocr.py`, `acceptance_security_edge_cases.py`, `acceptance_full_tv1_tv2_tv4_tv5.py`, `acceptance_tv2.py`, `acceptance_integration_tv2_tv4_tv5.py`, `backend/tests/load/load_test_5000req.py`.
- **Tài liệu:** [BaoCao_P1_OCR_Vision_TV1.md](../chuyen-de/BaoCao_P1_OCR_Vision_TV1.md), [BaoCao_KiemThu_E2E_BaoMat_Va_Bien.md](../chuyen-de/BaoCao_KiemThu_E2E_BaoMat_Va_Bien.md), [BaoCao_HieuNang_Va_ChiuTai_5000Req.md](../chuyen-de/BaoCao_HieuNang_Va_ChiuTai_5000Req.md), [loi-md-59.md](../chuyen-de/loi-md-59.md) (+ `.docx`, `.pptx`), Phần C trong [BA_ThanhVien1_NhomTruong.md](../ba/BA_ThanhVien1_NhomTruong.md).

### D.9. Việc còn lại / khuyến nghị

- Bổ sung E2E giao diện tự động riêng cho OCR & Email Outbox (hiện kiểm qua API + Playwright thủ công).
- Khi có nhu cầu ghi public testnet bên ngoài, chuyển cấu hình từ Hardhat nội bộ `31337` sang Polygon Amoy (`80002`, contract tham chiếu `0xE045...0ef1`).

### D.10. Báo cáo kiểm chứng Live Production (VPS `180.93.154.231` & Netlify — 02/01/2027)

| Hạng mục | Cấu hình live | Kết quả kiểm chứng thực tế |
|---|---|---|
| **Hạ tầng & CI/CD** | FE `https://dthu-internship.netlify.app` (`light mode` mặc định, proxy `/api` `26s`) · BE VPS `180.93.154.231` (4 container `~1.22 GiB / 3.8 GiB`) | PR #11 (`0780b28` → `main` `836c2b2`) đã merge; `298` user thực tế (30 SV, 20 GV, 239 DN, 8 Mentor, 1 Admin) |
| **OCR / Vision (Modal GPU)** | **`OCR_PROVIDER=modal`** (Modal GPU only, **không** dùng Gemini). App `dthu-internship-ocr-p1` (`L4 → T4`, `qwen3.5-4b-bf16`, `min_containers=0`, `scaledown_window=60`, `requires_proxy_auth=True`, `zeroRetention=true`) | **`5` job `BusinessLicense` thật**, `pendingJobs: 0`, `failedJobs: 0`, `avgLatencyMs: 11703.2` (`11.645–11.779 ms`), từ chối bịa `name`/`address`/`rep` (`MISSING_NAME` → `NeedsReview`), bấm `Quét lại` hit **cache SHA-256** tức thời, thẻ thống kê Việt hóa + `byTask` tại `/app/thong-ke` (`0780b28`) |
| **RAG Chatbot (`Trợ lý ảo`)** | **`Gemini gemini-3.5-flash-lite` chỉ dùng cho Chatbot RAG** + **`Qdrant v1.13.4` HNSW** (`internship-qdrant`, `23.63 MiB / 512 MiB`) | **`36` tài liệu / `105` vector**; live E2E trình duyệt qua Netlify HTTPS trên cả 4 vai trò (`admin`, `gv001`, `sv006`, `hr@fpt-demo.vn`): `grounded=true`, `~1.4 s`, `0` console error / `0` HTTP 4xx/5xx |
| **Blockchain (Hardhat EVM)** | **`BLOCKCHAIN_SIM=false`**, node **`internship-hardhat`** (`healthy`, `105.8 MiB / 512 MiB`, mạng nội bộ Docker, không mở cổng `8545`). Contract `0x5FbDB2315678afecb367f032d93F642f64180aa3` (`chainId: 31337`), issuer `0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266` | **`15` bản ghi on-chain thật** (`block: 18`): `12` Certificate Confirmed (`SV001`, `SV006`–`SV014`, `SV015` mới, `SV017`), `1` Revoked (`SV015` cũ), `1` FinalReportHash (`SV012`), `1` EvaluationHash (`SV012`). **`11/11`** EVM receipt (`status=0x1`, `gasUsed: 95.822–95.834`); **`12/12`** file gốc `Valid` / **`12/12`** file sửa đổi (+1 space) `Mismatch`; `5/5` RBAC/IDOR PASS; UI động theo `chainId` + `contractAddress` + skeleton (`fbfb8f0`), `0` link sai `amoy.polygonscan.com` |

> **Kiểm tra trực tuyến `/api/public/verify/...` qua Netlify HTTPS (02/01/2027):**
> - `SV012` (`Valid`): `42f19f7848b583d5af06c17d026fe081eda7541890ed8b8af1c3cef5ddef85a4` → `200`, `chainId: 31337`, `txHash: 0x358995afc98e9c8acac201815829dd1266f874f0aa31412e1b6ea5810b2c38d0`
> - `SV015` cũ (`Revoked`): `4607b2d08283fe2d73adf97622cdf41ee7964378de8654ca1302f84128c1e866` → `200`, `revokedAt: 2027-01-01T19:40:16Z`, kèm `revokeReason`
> - `SV015` cấp lại (`Valid`): `a34cf67d1e41574f1f20b61e596c9981073f98327d225f5b46778ef51677916b` → `txHash: 0xab3cd5a61be25db8e5be8a05e31524bde17d6b2d8b3d6a2fb91bc2f1114f76ef`
