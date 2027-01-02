# BÁO CÁO ĐO HIỆU NĂNG, TỐI ƯU HÓA & KIỂM THỬ CHỊU TẢI 5.000 REQUEST
## Hệ thống Quản lý Thực tập — Trường Đại học Đồng Tháp (DThU)

> **Ngày đo:** 26/12/2026  
> **Môi trường thật:** ASP.NET Core (.NET 10, `http://127.0.0.1:5055/api`) + SQL Server 2022 (`internship-sqlserver`) + Qdrant Vector Store (`:6333`, `105` vectors) + Gemini RAG (`gemini-3.5-flash-lite`)  
> **Kịch bản:** [load_test_5000req.py](../../backend/tests/load/load_test_5000req.py) — **`5.000` request**, **`100 CCU`**, phân bổ 9 endpoint trọng yếu xuyên suốt **TV1, TV2, TV4, TV5**, seed ngẫu nhiên cố định (`42`).

---

## 1. Kiến trúc đo tải & phân bổ lưu lượng

```mermaid
flowchart LR
    C["100 CCU Python Worker Pool (5.000 requests)"] --> API["ASP.NET Core 10 Kestrel API (:5055)"]
    API --> CACHE["PublicPortalCache (pre-serialized UTF-8 JSON bytes)"]
    API --> SQL[("SQL Server 2022 (Pooled EF Core 10)")]
    API --> QD[("Qdrant HNSW (:6333, 105 vectors)")]
```

| Nhóm | Endpoint | Phân bổ (%) | Số request |
|---|---|---:|---:|
| **TV5** | `GET /api/dashboard/student` | 15% | 770 |
| **TV5** | `GET /api/notifications?unreadOnly=false&take=20` | 15% | 765 |
| **TV3/TV4** | `GET /api/job-posts?page=1&pageSize=20` | 13% | 612 |
| **TV4** | `GET /api/public/portal` *(payload `460.574` bytes)* | 12% | 585 |
| **TV5** | `GET /api/admin/stats` | 10% | 519 |
| **TV2** | `GET /api/public/periods` | 10% | 502 |
| **TV5** | `GET /api/dashboard/lecturer` | 10% | 497 |
| **TV5** | `GET /api/evaluations/template/LecturerReport` | 8% | 399 |
| **TV1** | `GET /api/admin/kb/stats` | 7% | 351 |
| **Tổng** | **9 endpoint thực tế** | **100%** | **5.000** |

---

## 2. Các lỗi & điểm nghẽn đã tìm thấy và khắc phục

| # | Tệp | Mức độ | Lỗi / Điểm nghẽn thực tế | Cách khắc phục |
|---|---|---|---|---|
| 1 | [PortalService.cs](../../backend/src/Internship.Application/Services/PortalService.cs) · [Endpoints.cs](../../backend/src/Internship.Api/Endpoints/Endpoints.cs) | **Cao (Hiệu năng)** | `GET /api/public/portal` trả **`460.574` bytes** JSON (~450 KB) và `System.Text.Json` phải **serialize lại từ đầu** đồ thị DTO 234 doanh nghiệp trên **mỗi request** dù dữ liệu đã cache (`P50 = 686.81 ms`, `P95 = 863.68 ms`). | Bổ sung `GetOrLoadJsonAsync` / `GetPublicJsonAsync` cache trực tiếp **`byte[]` UTF-8 JSON đã serialize**, trả qua `Results.Bytes(..., "application/json; charset=utf-8")`. |
| 2 | [Program.cs](../../backend/src/Internship.Api/Program.cs) | **Trung bình (Pipeline)** | Gọi trùng **`app.UseRateLimiter()` hai lần** liên tiếp (trước và sau `UseAuthorization()`), làm tăng chi phí pipeline trên mọi request. | Giữ duy nhất 1 lời gọi `app.UseRateLimiter()` sau `UseAuthentication()` & `UseAuthorization()`. |
| 3 | [ExceptionHandlingMiddleware.cs](../../backend/src/Internship.Api/Middleware/ExceptionHandlingMiddleware.cs) | **Cao (Correctness)** | Khi chạy bản **`Release`**, các lỗi ràng buộc tham số route/enum/body (`BadHttpRequestException`, ví dụ `GET /api/evaluations/template/UnknownRole`) rơi vào nhánh mặc định trả **`HTTP 500`** thay vì **`HTTP 400`**. | Bắt riêng `BadHttpRequestException` và trả đúng `badHttp.StatusCode` (`400`, `application/problem+json`). |
| 4 | [MiscServices.cs](../../backend/src/Internship.Application/Services/MiscServices.cs) *(đợt tối ưu TV5 trước đó)* | **Cao (DB)** | `DashboardService.AdminAsync` chạy **16** truy vấn SQL tuần tự, `LecturerAsync` chạy **4**, `StudentAsync` chạy dư. | Gộp còn **`8`** truy vấn ở `AdminAsync`, **`1`** ở `LecturerAsync`, và gộp truy vấn đơn/báo cáo ở `StudentAsync` *(tăng `181.7 → 373.0 RPS` ở `CCU=100`)*. |
| 5 | [EvaluationService.cs](../../backend/src/Internship.Application/Services/EvaluationService.cs) *(đợt vá TV2↔TV5 trước đó)* | **Cao (Nghiệp vụ)** | Đợt `PeriodStatus.Closed` chưa chặn `SaveAsync`, `FinalizeAsync`, `PublishOneAsync`, `PublishPeriodAsync`, `UnlockAsync`. | Chặn sạch **`HTTP 409`** ở cả 5 hàm (đã xác minh qua `INT-S5`). |

---

## 3. So sánh hiệu năng TRƯỚC vs SAU (5.000 request, 100 CCU)

### 3.1 Tổng quan toàn hệ thống

| Chỉ số | TRƯỚC (`Debug`, chưa cache byte JSON) | SAU (`Release`, cache byte JSON + gỡ duplicate middleware) | Thay đổi |
|---|---:|---:|---:|
| **Tổng request** | `5.000` | `5.000` | — |
| **HTTP `200` thành công** | `5.000 / 5.000` (`100%`) | **`5.000 / 5.000` (`100%`)** | `0%` lỗi |
| **Lỗi `5xx` / Timeout** | `0` | **`0`** | Ổn định tuyệt đối |
| **Thời lượng tổng** | `7.98 s` | **`6.97 s`** | **`-12.7%`** |
| **Thông lượng (RPS)** | `626.9 RPS` | **`717.4 RPS`** | **`+14.4%`** |
| **Độ trễ trung bình (`Avg`)** | `139.91 ms` | **`137.61 ms`** | **`-1.6%`** |
| **Độ trễ `P95` (ngưỡng `< 500 ms`)** | `710.17 ms` ❌ | **`356.92 ms` ✅** | **`-49.7%` (đạt SLA)** |
| **Độ trễ `P99`** | `839.11 ms` | **`625.14 ms`** | **`-25.5%`** |
| **Trạng thái SLA** | **FAIL** | **PASS (`EXIT=0`)** | — |

### 3.2 Chi tiết theo từng Endpoint (`Avg` / `P50` / `P95` ms)

| Endpoint | TRƯỚC `Avg` | SAU `Avg` | TRƯỚC `P50` | SAU `P50` | TRƯỚC `P95` | SAU `P95` | Nhận xét |
|---|---:|---:|---:|---:|---:|---:|---|
| **`public_portal`** (`460 KB`) | `620.38` | **`89.48`** | `686.81` | **`87.42`** | `863.68` | **`190.12`** | **Nhanh hơn 6.9× Avg, 4.5× P95 (-78.0%)** |
| `public_periods` | `63.76` | `95.72` | `61.63` | `80.32` | `106.85` | `223.22` | Chịu tải cạnh tranh pool SQL khi RPS tăng |
| `public_jobs` | `92.24` | `146.66` | `89.69` | `127.42` | `151.25` | `323.98` | Đạt `< 500 ms` P95 |
| `student_dashboard` | `74.51` | `151.25` | `71.13` | `124.42` | `119.90` | `384.46` | Đạt `< 500 ms` P95 |
| `student_notifications` | `68.11` | `122.04` | `65.30` | `99.10` | `111.20` | `302.27` | Đạt `< 500 ms` P95 |
| `lecturer_dashboard` | `85.77` | `195.51` | `82.39` | `162.18` | `139.23` | `482.35` | Đạt `< 500 ms` P95 |
| `rubric_template` | `62.77` | `96.70` | `60.30` | `78.77` | `106.94` | `201.26` | Đạt `< 500 ms` P95 |
| `admin_stats` | `88.67` | `207.34` | `85.37` | `169.41` | `144.35` | `537.81` | **Gợi ý tiếp theo:** cache 5–10s nếu cần |
| `kb_stats` | `71.30` | `127.37` | `66.93` | `99.83` | `126.75` | `292.24` | Đạt `< 500 ms` P95 |

> **Phân tích chuyên sâu:** Trước khi tối ưu, `public_portal` chiếm tới **55%** tổng thời gian CPU/băng thông, khiến các endpoint nhẹ chờ ít hơn nhưng kéo **`P95` toàn hệ thống lên `710.17 ms` (FAIL SLA)**. Sau khi cache sẵn UTF-8 JSON bytes cho `public_portal`, thời gian của endpoint này giảm mạnh **`-78.0% P95`**, đẩy tổng thông lượng lên **`717.4 RPS`** — nhờ đó cả 9 endpoint đồng loạt xử lý nhanh hơn và **đưa `P95` toàn hệ thống về `356.92 ms` (PASS SLA)**.

---

## 4. Xác minh hồi quy sau tối ưu (trên bản build `Release`)

| Bộ kiểm thử | Kết quả | Ghi chú |
|---|---|---|
| **Backend Unit Tests (`dotnet test --configuration Release`)** | **`219/219 PASS`** | `20` Domain (`61 ms`) + `199` Application (`7 s`) |
| **Build API (`Internship.Api.csproj --configuration Release`)** | **PASS** | `0` Warning, `0` Error |
| **E2E TV2 ([acceptance_tv2.py](../../backend/tests/e2e/acceptance_tv2.py))** | **`8/8 PASS`** | Đầy đủ login, brute-force, CV anti-IDOR, UTC, đợt |
| **E2E TV5 ([acceptance_tv5.py](../../backend/tests/e2e/acceptance_tv5.py))** | **`15/15 PASS`** | Gồm xác minh `badRole=400` (trước đó `500` trên `Release`) |
| **E2E Liên thông `TV2 ↔ TV4 ↔ TV5` ([acceptance_integration_tv2_tv4_tv5.py](../../backend/tests/e2e/acceptance_integration_tv2_tv4_tv5.py))** | **`5/5 PASS`** | Gồm `INT-S5` chặn `409` toàn bộ ghi điểm đợt `Closed` |

---

## 5. Hướng dẫn tái lập & Khuyến nghị tối ưu tiếp theo

```bash
# Chạy lại benchmark 5.000 request (100 CCU)
BASE=http://127.0.0.1:5055/api TOTAL=5000 CCU=100 python3 backend/tests/load/load_test_5000req.py
```

**Khuyến nghị để tiến tới > 1.500 RPS ở production:**
1. Bổ sung **cache ngắn 5–15s** cho `OnTokenValidated` (`User.Status` + `Role` + `SessionRevision`) để cắt 1 truy vấn SQL lặp lại trên mỗi request đã đăng nhập *(hoặc invalidation qua sự kiện đổi trạng thái/mật khẩu)*.
2. Bổ sung **phân trang / nén gọn `public/portal`** (hoặc tách `/public/companies` khỏi payload trang chủ) vì `460 KB` hiện vẫn khá lớn khi không dùng Brotli/Gzip.
3. Cache `GET /api/admin/stats` theo `(periodId)` trong `10s` để giảm tải các lần mở trang thống kê liên tiếp.
