# BÁO CÁO KIỂM TRA, TỐI ƯU CHUYÊN SÂU & NGHIỆM THU PRODUCTION — NHÓM P1 (TV1)
## Phân hệ OCR & Nhận diện Hình ảnh (Zero-Mock · Sẵn sàng Deploy VPS `180.93.154.231` & Netlify)

> **Dự án:** Hệ thống Quản lý & Đăng ký Thực tập Sinh viên — Trường Đại học Đồng Tháp (DThU)  
> **Nhánh hiện tại:** `develop` (`main` đã merge PR #11 tại `836c2b2` gồm `0780b28`)  
> **Hạ tầng live:** VPS `180.93.154.231` (2 Core · 4 GB RAM · 30 GB SSD) · Netlify `https://dthu-internship.netlify.app` (timeout proxy `26s`, `light mode` mặc định) · Modal Starter GPU **`L4 → T4`** (`min_containers=0`, `scaledown_window=60`)  
> **Cập nhật live production:** 02/01/2027 · **Trạng thái:** ✅ **Đang chạy live (`OCR_PROVIDER=modal`, `0` Mock trong `src/`)**

---

## 1. Bảng tổng hợp thông số & kết quả kiểm thử (Release / Production)

| Hạng mục kiểm chứng | Môi trường | Kết quả thực tế | Thông số đo |
|---|---|---|---|
| **Loại bỏ Mock khỏi production** | Quét toàn bộ `*.cs`, `*.ts`, `*.tsx`, `*.py` trong `backend/src/`, `frontend/src/`, `ai-worker/` | ✅ **`0` class mock** | Đã xóa `MockDocumentExtractionProvider.cs` khỏi `src/` (chỉ giữ `FakeExtractionProvider` trong unit test) |
| **Build `.NET 10` (`Release`)** | `mcr.microsoft.com/dotnet/sdk:10.0` (`Internship.slnx`) | ✅ **PASS** | **`0` Warning, `0` Error** (`13.53 s`) |
| **Domain Unit Test (`Release`)** | `Internship.Domain.UnitTests` | ✅ **20/20 PASS** | `65 ms` |
| **Application Unit Test (`Release`)** | `Internship.Application.UnitTests` (gồm 12 test OCR P1 mới) | ✅ **214/214 PASS** | `7 s` (**tổng: `234/234` PASS**) |
| **Python Worker Logic Test** | `ai-worker/test_worker_logic.py` | ✅ **6/6 PASS** | `0.001 s` (schema JSON, MST 10/13, chia lô trang, `CER`) |
| **Frontend Lint (`oxlint`)** | `node:22-alpine` (`110` files, `116` rules) | ✅ **`0` Error** | `84` warning có sẵn từ trước |
| **Frontend Build (`tsc -b && vite build`)** | `node:22-alpine` (Vite `8.3.8`, `2306` modules) | ✅ **PASS** | `1.31 s` · bundle chính **`77.17 kB` gzip** |
| **Pass A — Fail-closed (`Provider=disabled`)** | `Release`, `Production`, SQL Server 2022 + Qdrant | ✅ **PASS** | Trả `activeProvider=disabled`, `consentRequired=true`, chặn `400` khi gọi OCR mà không sinh dữ liệu giả |
| **Pass B — Live E2E OCR P1 (`Provider=modal`)** | [acceptance_p1_ocr.py](../../backend/tests/e2e/acceptance_p1_ocr.py) (`Release`, `Production`, `:5056` ↔ SQL `:1433` ↔ Qdrant `:6333` ↔ Modal contract `:18099`) | ✅ **11/11 PASS** | Đủ P1.1, P1.2, P1.3A, cache SHA-256, 5/5 RBAC/IDOR, retry `500`, GPU down resilience |
| **Security & Edge-Case Regression (TV1–TV5)** | [acceptance_security_edge_cases.py](../../backend/tests/e2e/acceptance_security_edge_cases.py) (`Release`, `Production`, `:5055`) | ✅ **14/14 PASS** | `SEC-01..SEC-14` sạch (`0` lỗi 500, giữ nguyên Fix Admin CV `403`) |
| **Audit Log Zero-PII** | Quét toàn bộ log container `internship-api-e2e-p1` | ✅ **`0` rò rỉ PII** | Không in MST, email, tên người đại diện, MSSV hay `RawText` |
| **Kiểm chứng RAM trên stack thật** | `docker stats` (cùng giới hạn VPS 4 GB) | ✅ **Dư ~1.9 GiB** | API: **`153 MiB` (idle) → `189.9 MiB` (sau tải)** · SQL: **`1.455 GiB`** · Qdrant: **`269.6 MiB`** · Tổng: **`~1.91 GiB / 3.8 GiB`** |

---

## 2. Tối ưu chuyên sâu & thay đổi kiến trúc Zero-Mock

### 2.1. Chỉ hỗ trợ provider thật (hoặc fail-closed `disabled`)
| Provider | File | Kích hoạt khi | Hành vi |
|---|---|---|---|
| **`disabled` (mặc định an toàn)** | [DisabledDocumentExtractionProvider.cs](../../backend/src/Internship.Infrastructure/Extraction/DisabledDocumentExtractionProvider.cs) | `OCR_PROVIDER` chưa đặt | Fail-closed (`400` rõ ràng trên UI cho P1.1, bỏ qua tạo job nền P1.2, vẫn trích xuất PDF digital bằng CPU `PdfPig` cho P1.3A). **Không bao giờ mock.** |
| **`modal` (khuyên dùng — zero-retention)** | [ModalDocumentExtractionProvider.cs](../../backend/src/Internship.Infrastructure/Extraction/ModalDocumentExtractionProvider.cs) | `OCR_PROVIDER=modal` + `ModalEndpoint` + Proxy Auth Token | Gọi **1 endpoint HTTPS đồng bộ** trên GPU L4 24 GB (`Qwen/Qwen3.5-4B` BF16 hoặc `VietAlphaLabs/SenOCR-Vi`), `Content-Length` tường minh, `zeroRetention=true`. |
| **`gemini` (chạy thật ngay với key sẵn có trên VPS)** | [GeminiVisionDocumentExtractionProvider.cs](../../backend/src/Internship.Infrastructure/Extraction/GeminiVisionDocumentExtractionProvider.cs) | `OCR_PROVIDER=gemini` (tự nhận `GEMINI_API_KEY` đang live trên VPS!) | Gọi trực tiếp Google AI Studio `:generateContent` với `inline_data`, JSON mode, retry `429`/`503`, fallback `gemini-2.5-flash-lite` khi `404`, **không log nội dung tệp**. |

### 2.2. Tối ưu hiệu năng, bảo mật & phù hợp VPS 4 GB / Netlify `26s`
1. **Không bao giờ chạm timeout `26s` của Netlify proxy:** `POST /api/extractions` trả `Pending` ngay (`< 100 ms`), `GET /api/extractions/{id}` poll nhẹ (`< 50 ms`), toàn bộ suy luận chạy nền trong `DocumentExtractionWorker`.
2. **Tối ưu RAM cho VPS 4 GB:** `DocumentExtractionWorker` xử lý tuần tự **`maxItems: 1`** mỗi chu kỳ và gọi `Array.Clear(bytes, 0, bytes.Length)` ngay sau khi hoàn tất gửi tệp → đỉnh RAM thực đo của `internship-api` chỉ **`189.9 MiB`** (dưới xa `mem_limit: 1g`).
3. **Tự khôi phục job kẹt `Processing` khi CI/CD redeploy container:** thêm `RecoverStaleProcessingJobsAsync` tự đưa job kẹt quá `TimeoutSeconds + 60s` về `Pending` (nếu còn lượt retry) hoặc `Failed`.
4. **Chống spam đốt credit GPU/API:** giới hạn **`MaxActiveJobsPerUser = 3`** (trả `409 Conflict` khi 1 user cố gửi dồn nhiều job cùng lúc).
5. **Kiểm tra chữ ký nhị phân (magic bytes):** `ValidateMagicBytesAsync` chặn mọi tệp giả mạo đuôi (`.pdf`/`.jpg`/`.png`) trước khi tạo job OCR.
6. **Sửa lỗi nhãn `llmModel` từ Conversation Log:** trong [DependencyInjection.cs](../../backend/src/Internship.Infrastructure/DependencyInjection.cs), khi `GEMINI_API_KEY` được nạp mà không đặt `Ai:GeminiModel`, hệ thống cập nhật `o.Llm.Model` sang `gemini-3.5-flash-lite` thay vì hiển thị nhầm `"gpt-4o-mini"` ở `/api/admin/kb/stats`.
7. **Sẵn sàng deploy trong [docker-compose.prod.yml](../../docker-compose.prod.yml):** đã nối thêm `DocumentExtraction__Provider: "${OCR_PROVIDER:-disabled}"` và `DocumentExtraction__ConsentRequired: "${OCR_CONSENT_REQUIRED:-true}"` (cùng `env_file: .env` sẵn có cho `ModalEndpoint`, `ModalProxyKey`, `ModalProxySecret`, `GEMINI_API_KEY`).

---

## 3. Toàn bộ 6 lỗi thực tế đã phát hiện & vá dứt điểm

| # | Tệp | Lỗi | Cách khắc phục |
|---|---|---|---|
| 1 | [DocumentExtractionService.cs](../../backend/src/Internship.Application/Services/DocumentExtractionService.cs) | Cache key lệch `ModelVersion` (`qwen3.5-4b-bf16` vs resolved model) làm cache không bao giờ hit. | Chuẩn hóa `ActiveModelKey()` nhất quán khi tạo job, lưu kết quả và tra cache. |
| 2 | [ModalDocumentExtractionProvider.cs](../../backend/src/Internship.Infrastructure/Extraction/ModalDocumentExtractionProvider.cs) | `JsonContent.Create(...)` gửi `Transfer-Encoding: chunked` thiếu `Content-Length`. | Chuyển sang `ByteArrayContent` luôn gửi `Content-Length` tường minh. |
| 3 | [StudentPages.tsx](../../frontend/src/features/student/StudentPages.tsx) | Thiếu destructure `notify` từ `useStore()` (`TS2304`). | Bổ sung `notify` — `tsc -b && vite build` pass `0` lỗi. |
| 4 | [DocumentExtractionServiceTests.cs](../../backend/tests/Internship.Application.UnitTests/Extraction/DocumentExtractionServiceTests.cs) | Sai constructor `RagQueryCache` / thiếu `NullLogger<KnowledgeIndexer>.Instance`. | Sửa khớp chữ ký thật + thay mock production bằng `FakeExtractionProvider` nội bộ trong test project + bổ sung 4 ca test mới (`disabled`, magic bytes, job cap, stale recovery). |
| 5 | [GeminiVisionDocumentExtractionProvider.cs](../../backend/src/Internship.Infrastructure/Extraction/GeminiVisionDocumentExtractionProvider.cs) | Thiếu `using System.Net.Http.Json;`. | Đã bổ sung; build `Release` `0` warning. |
| 6 | [DependencyInjection.cs](../../backend/src/Internship.Infrastructure/DependencyInjection.cs) | Nhãn `llmModel` ở `/api/admin/kb/stats` vẫn hiện `"gpt-4o-mini"` khi chạy `GEMINI_API_KEY` mặc định. | Gán fallback `gemini-3.5-flash-lite` khi `Ai:GeminiModel` để trống. |

---

## 4. Số đo chi tiết E2E (Release `Production`)

### 4.1. `acceptance_p1_ocr.py` (`11/11 PASS`)
- `1. API Health`: `200 OK` (`10 ms`)
- `2. Multi-role Login` (Admin/SV1/SV3/GV1): `4` JWT hợp lệ (`256 ms`)
- `3. P1.1 Consent Enforcement`: từ chối `400` khi `consentGranted=false` (`132 ms`)
- `4. P1.1 Digital PDF → Worker → Cache Hit → FinalJson`: `latency=1180 ms`, `cacheHit=True` (`0 ms`), lưu `FinalJson` (`15,644 ms` gồm poll)
- `5. P1.1 Mismatch + MST 12 số + Địa chỉ cũ`: bắt đủ 5 cờ (`MST_12_UNSUPPORTED`, `NOT_GROUNDED_IN_TEXT`, `OLD_ADMIN_ADDRESS`, `STUDENT_CODE_MISMATCH`, `STUDENT_NAME_MISMATCH`) (`4,555 ms`)
- `6. Negative RBAC & IDOR`: **5/5** chặn đúng `403`/`401` (`21 ms`)
- `7. P1.2 Company Register → Auto OCR → Dup MST`: job nền `Succeeded`, `4` dòng đối chiếu, trùng MST trả `409` ngay (`4,748 ms`)
- `8. P1.3A Hybrid PDF (2 trang / 1 scan) → Approve → Qdrant Search`: `pageCount=2`, `ocrPageCount=1`, `chunks=1`, Qdrant search HIT (`4,911 ms`)
- `9. Modal Contract`: **6/6** lượt gửi `Modal-Key`/`Modal-Secret` + `zeroRetention=True`, tự retry sau HTTP `500` ở `attemptCount=2` (`10,571 ms`)
- `10. Real JPG (52 KB)`: hoàn tất `NeedsReview` (`4,557 ms`)
- `11. Stats FieldAccuracy & GPU Down Resilience`: `totalJobs=7`, `cacheHits=1`, `avgLatency=1451.7 ms`, `fieldAcc=100%` (3 trường đã chốt); API lõi vẫn `200 OK` khi GPU `503` (`235 ms`)

### 4.2. `acceptance_security_edge_cases.py` (`14/14 PASS`)
- `SEC-01..SEC-14`: **14/14 PASS** — SQLi/XSS, enum/GUID/JSON biên, upload traversal & magic bytes, JWT giả, IDOR chéo DN, JobPost biên, Blockchain biên, Publish đồng thời `5×204`, import trùng, Portal CMS biên, CORS, `/health`, ChangeRequest biên, `/applications/company` cách ly DN.

---

## 5. Trạng thái triển khai Live Production (VPS `180.93.154.231` & Netlify — 02/01/2027)

> Đã hoàn tất deploy qua **CI/CD DAG 11 tầng / 22 job** (PR #7, #9, #10, #11 → `main` `836c2b2`) và frontend Netlify (`https://dthu-internship.netlify.app`).

### 5.1. Ranh giới kiến trúc & cấu hình đang chạy live trên `/opt/internship/.env`
- **OCR / Vision (chỉ dùng Modal GPU, không dùng Gemini):**
  - App: `dthu-internship-ocr-p1` (`ap-C56YvtqT7lWykwW0aq2xRt`), GPU **`L4 → fallback T4`** (`fp16`/`bf16`), model **`qwen3.5-4b-bf16`**.
  - Cấu hình tiết kiệm credit & bảo mật: `OCR_PROVIDER=modal`, `OCR_CONSENT_REQUIRED=true`, `min_containers=0`, `scaledown_window=60`, `requires_proxy_auth=True`, `zeroRetention=true`.
  - **Kết quả kiểm chứng live (`GET /api/extractions/stats` & SQL Server):** **`5` job `BusinessLicense` thật**, `pendingJobs: 0`, `failedJobs: 0`, `avgLatencyMs: 11703.2` (`11.645–11.779 ms`), từ chối bịa `name`/`address`/`rep` (gắn cờ `MISSING_NAME` → `NeedsReview`), bấm `Quét lại` hit **cache SHA-256** tức thời, thẻ thống kê Việt hóa + breakdown `byTask` trên `/app/thong-ke` (`0780b28`).
- **RAG Chatbot (`Trợ lý ảo` — Gemini chỉ dùng cho Chat):**
  - `GEMINI_API_KEY` + **`gemini-3.5-flash-lite`** + **`Qdrant v1.13.4` HNSW** (`36` tài liệu / `105` vector), `grounded=true`, `~1.4 s` qua Netlify HTTPS.
- **Blockchain EVM thật (đã tắt mô phỏng):**
  - **`BLOCKCHAIN_SIM=false`**, node **`internship-hardhat`** nội bộ Docker (`chainId: 31337`, không mở cổng `8545`), contract **`0x5FbDB2315678afecb367f032d93F642f64180aa3`**, ví `ISSUER_ROLE`: **`0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266`**, **`15` bản ghi on-chain thật** (`12` Confirmed, `1` Revoked, `1` FinalReportHash, `1` EvaluationHash). *(Polygon Amoy `80002` — `0xE045...0ef1` được giữ làm tham chiếu public testnet tùy chọn.)*

### 5.2. Lưu ý bảo mật & vận hành
1. **Rotate credentials** từng gửi trong quá trình thiết lập (mật khẩu `root` VPS, `GEMINI_API_KEY`, Gmail App Password) sau khi chốt demo.
2. **Đo KPI luận văn bổ sung:** dùng `GET /api/extractions/stats` (Field Accuracy từ `AiJson` vs `FinalJson`) và `ai-worker/benchmark_models.py` (`CER` tiếng Việt) trên bộ mẫu thật đã ẩn danh.
3. **Seed production:** khi vận hành dữ liệu chính thức dài hạn, đặt `SEED_ENABLED=false` trong `/opt/internship/.env`.
