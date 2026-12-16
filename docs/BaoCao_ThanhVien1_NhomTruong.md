# BÁO CÁO NGHIỆM THU — THÀNH VIÊN 1 (NHÓM TRƯỞNG)
## Phân hệ Blockchain, Trợ lý ảo RAG Chatbot, Thực tập & Theo dõi quá trình

> **Dự án:** Hệ thống Quản lý Thực tập — Trường Đại học Đồng Tháp (DThU)  
> **Ngày hoàn thiện & nghiệm thu:** 16/12/2026 · **Trạng thái:** ✅ **Hoàn thành 100%**  
> **Đặc tả đối chiếu:** [BA_ThanhVien1_NhomTruong.md](BA_ThanhVien1_NhomTruong.md) · [BA_He_thong_Quan_ly_Thuc_tap.md](../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.4)

---

## 0. Tổng hợp nghiệm thu toàn diện

| Lớp kiểm chứng | Phạm vi & Công cụ | Kết quả | Điểm nhấn kỹ thuật |
|---|---|---|---|
| **Backend Unit & Cross-Module E2E** | `Internship.Domain.UnitTests` (`9`) + `Internship.Application.UnitTests` (`97`) | ✅ **106/106 PASS** | `dotnet build` & `dotnet test`: **0 Warning, 0 Error** |
| **Smart Contract Hardhat** | `InternshipRegistry.sol` (Polygon Amoy `ChainId 80002`) | ✅ **34/34 PASS** | OpenZeppelin `AccessControl`, không PII (`BR-18`) |
| **Frontend Build & Lint** | `tsc -b && vite build` + `oxlint` | ✅ **0 Error / 0 Cảnh báo** | Bundle chính giảm **-71,7%** gzip (`316 kB → 89,54 kB`) |
| **RAG Qdrant HNSW + Gemini AI** | Qdrant `v1.13.4` (`768d`), `gemini-3.5-flash-lite`, `36` tài liệu (`104` vector) | ✅ **20/20 Benchmark · 30/30 Live** | Avg Benchmark `334,47 ms`; Cache hit `0,86–1,17 ms`; `0` HTTP 5xx |
| **E2E SQL Server 2022 (Thực tập)** | [acceptance_tv4.py](../backend/tests/e2e/acceptance_tv4.py) trên `Internship_E2E_TV4` | ✅ **20/20 PASS** | Bao gồm `15` ca Negative RBAC `403`, chống IDOR, `BR-01..26` |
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
| **Smart Contract** | [InternshipRegistry.sol](../backend/contracts/InternshipRegistry.sol) tại `0xE0454e4131E3e579e899E355371E3E7578180ef1` (Polygon Amoy, tx deploy `0x3291ebf6...489b8694`, ví `ISSUER_ROLE`: `0x67151f22a6a64fC5C0D8d8E18149557b0caE3CB1`). |
| **Backend Blockchain** | `BlockchainService`, `BlockchainWorker` (mỗi 15s), `PolygonAmoyBlockchainGateway` (`GasLimit = 250,000`), atomic `RevokeAsync` (`BR-19`), chặn mở khóa điểm khi còn chứng nhận hiệu lực (`BR-17`, `409 Conflict`), khóa ký qua `user-secrets` (`BR-21`). |
| **Pipeline Hybrid RAG** | Qdrant HNSW + Okapi BM25 (`k1=1.5, b=0.75`) + RRF (`k=60`) + Reranker + Diversity Cap (`maxPerDoc = 2`) + Lazy SQL Embedding Fetching + Pre-Retrieval Prompt-Injection Guard (`0 ms`) + `QueryExpander` (viết tắt/teencode/multi-turn) + Answer Cache theo bản (`0,86–1,17 ms`). |
| **Kho tri thức & Đề xuất DN** | `36` tài liệu chuẩn (`26` cốt lõi + `10` Markdown nhúng `KbMarkdown/27..36_*.md` → `104` vector `768d`), phân quyền 5 vai trò (`Guest`, `Student`, `Lecturer`, `CompanyMember`, `Admin`), đề xuất công ty đa tín hiệu theo ngành/kỹ năng/khu vực/phụ cấp. |
| **Frontend UI** | `/xac-minh` & `/verify`, `/app/chung-nhan`, `/app/chung-nhan-cua-toi`, `/app/tri-thuc-chatbot` (Telemetry + Analytics + Benchmark), `ChatbotWidget` (5 vai trò, mở rộng, trích dẫn bấm được, gợi ý nối tiếp). |

### 2. Kết quả kiểm thử Blockchain & RAG Chatbot

| Hạng mục kiểm thử | Số lượng & Phạm vi | Kết quả thực tế |
|---|---|---|
| **Hardhat Smart Contract** | `34` test (`AccessControl`, `issue`, `revoke`, `verify`, ABI cũ) | ✅ **34/34 PASS** |
| **Unit Test Blockchain & RAG** | `64` xUnit test (`BlockchainServiceTests`: `18`, `TextProcessingTests`: `12`, `RagChatServiceTests`: `34`) | ✅ **64/64 PASS** |
| **API E2E Amoy + Qdrant** | [acceptance_tv1.py](../backend/tests/e2e/acceptance_tv1.py) (§15.9 + §16.4 trên Amoy block `55532490`) | ✅ **11/11 PASS** |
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
| **Domain Unit Test** | [ScoringCalculatorTrackingTests.cs](../backend/tests/Internship.Domain.UnitTests/ScoringCalculatorTrackingTests.cs) (`BR-11`, `BR-12`, `BR-23`) | 9 | ✅ **9/9 PASS** |
| **Application TDD Test** | [InternshipServiceTests.cs](../backend/tests/Internship.Application.UnitTests/Internship/InternshipServiceTests.cs) (`17`) + [TrackingServiceTests.cs](../backend/tests/Internship.Application.UnitTests/Internship/TrackingServiceTests.cs) (`10`) | 27 | ✅ **27/27 PASS** |
| **E2E Liên thông 5 phân hệ** | [InternshipEndToEndWorkflowTests.cs](../backend/tests/Internship.Application.UnitTests/Internship/InternshipEndToEndWorkflowTests.cs) (`TV2 → TV3 → Nhóm trưởng → TV5 → Blockchain`) | 2 | ✅ **2/2 PASS** (`106/106` toàn Backend) |
| **SQL Server Real E2E** | [acceptance_tv4.py](../backend/tests/e2e/acceptance_tv4.py) (`Internship_E2E_TV4`: upload/download JWT, `BR-01..26`, `15` Negative RBAC) | 20 | ✅ **20/20 PASS** |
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
- **Kiểm thử & Tài liệu:** `ScoringCalculatorTrackingTests.cs`, `BlockchainServiceTests.cs`, `TextProcessingTests.cs`, `RagChatServiceTests.cs`, `InternshipServiceTests.cs`, `TrackingServiceTests.cs`, `InternshipEndToEndWorkflowTests.cs`, [acceptance_tv1.py](../backend/tests/e2e/acceptance_tv1.py), [acceptance_tv4.py](../backend/tests/e2e/acceptance_tv4.py), [BA_ThanhVien1_NhomTruong.md](BA_ThanhVien1_NhomTruong.md), [BaoCao_ThanhVien1_NhomTruong.md](BaoCao_ThanhVien1_NhomTruong.md).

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
