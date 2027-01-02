# BÁO CÁO KIỂM THỬ E2E BẢO MẬT, BIÊN DỮ LIỆU & CHỐNG IDOR (TV1–TV5)

> **Ngày chạy:** 31/12/2026  
> **Môi trường:** ASP.NET Core (.NET 10, `http://127.0.0.1:5055/api`) + SQL Server 2022 (`internship-sqlserver`) + Qdrant HNSW (`:6333`, `healthy`)  
> **Kịch bản:** [acceptance_security_edge_cases.py](../../backend/tests/e2e/acceptance_security_edge_cases.py) — **`14/14 PASS` (`EXIT=0`)**

---

## 1. Kết quả chi tiết 14 nhóm kịch bản (`SEC-01` → `SEC-14`)

| Mã ca | Nhóm / Thành viên | Nội dung kiểm chứng | Kết quả thực tế |
|---|---|---|---|
| **`SEC-01`** | SQLi & XSS (Toàn hệ thống) | Payload `' OR '1'='1 --` và `<script>alert(1)</script>` trên 6 API tìm kiếm (`job-posts`, `internships`, `admin/users`, `admin/audit-logs`, `admin/kb/search`) | **PASS** — `6/6` trả `200`, không rò rỉ dữ liệu, không `500` |
| **`SEC-02`** | Biên đầu vào & Pagination | GUID sai (`not-a-guid`), GUID rỗng (`0000...`), Enum sai (`BadRole`), JSON lỗi (`{bad json`), `page=-5&pageSize=99999`, `take=999999` | **PASS** — `badGuid=404`, `zeroGuid=404`, `badEnum=400`, `badJson=400`, `badPage=200 (page=1, size=500)`, `badNotif=200` |
| **`SEC-03`** | Bảo mật Upload tệp (TV4) | Đuôi cấm (`.exe`, `.html`, `.svg`), tệp `0` byte, path traversal `category=../../etc`, upload `cv` ẩn danh, giả mạo magic-byte giấy phép `company` | **PASS** — `exe=400`, `html=400`, `svg=400`, `empty=400`, `trav=400`, `anonCv=401`, `fakeCo=400` |
| **`SEC-04`** | Xác thực JWT (TV2) | Token ngẫu nhiên, sửa chữ ký JWT, thiếu tiền tố `Bearer ` trên 6 endpoint bảo vệ | **PASS** — `6/6` trả `401` |
| **`SEC-05`** | IDOR chéo Doanh nghiệp (TV3/4/5) | Tài khoản HR **VNG** cố đọc hồ sơ, đọc/ghi phiếu đánh giá `SV001` (FPT) và đóng tin tuyển dụng của FPT | **PASS** — `readIntern=403`, `readEval=403`, `writeEval=403`, `closeFptPost=404` *(không lộ tồn tại ID)* |
| **`SEC-06`** | Biên JobPost (TV3) | Danh sách tin công khai, danh sách ngành, GUID lạ, `title` rỗng/`quota=-1`, SV gọi `/applications/company` & `/approve` | **PASS** — `total=304`, `majors=40`, `404=404`, `bad=400`, `svApps=403`, `svApprove=403` |
| **`SEC-07`** | Biên Blockchain (TV1) | SV/GV gọi `issuers`/`process-queue`, `revoke` lý do rỗng, `verify` mã `00..0` & `abc` | **PASS** — `issSv=403`, `qGv=403`, `revEmpty=400`, `verZero=200 (NotFound)`, `verBad=400` |
| **`SEC-08`** | Đồng thời & Biên điểm (TV5) | Gọi `publish` **5 luồng song song**, điểm âm `-0.01`, điểm `10.01`, enum vai trò `99` | **PASS** — `pubCodes=[204,204,204,204,204]`, `neg=409`, `over=409`, `badRole=400` |
| **`SEC-09`** | Biên tài khoản (TV2) | Import trùng `SV001`, đổi mật khẩu sai mật khẩu cũ, `reset-password` token giả, `register-company` dữ liệu rỗng | **PASS** — `skipped=1`, `wrongOldPw=400`, `fakeReset=400`, `badRegCo=400` |
| **`SEC-10`** | Biên Portal CMS (TV4) | `imageUrl` dùng `ftp://` & path traversal `/images/../../etc/passwd`, `PUT` ID lạ, SV/GV ghi tin/ảnh | **PASS** — `ftp=400`, `imgTrav=400`, `upd404=404`, `svNews=403`, `gvGal=403` |
| **`SEC-11`** | CORS Preflight | `Origin: http://localhost:5174` (hợp lệ) vs `https://evil.example.com` (không hợp lệ) | **PASS** — `allowed=(204, http://localhost:5174)`, `evil=(204, None)` |
| **`SEC-12`** | Health Check | `GET /health` | **PASS** — `200`, `{"status":"ok"}` |
| **`SEC-13`** | Biên ChangeRequest / Report / Meeting (TV4) | Lý do đổi nơi rỗng, GV tạo CR, SV duyệt báo cáo, sửa lịch hẹn lạ | **PASS** — `crEmpty=400`, `crGv=403`, `repSvRev=403`, `meet404=404` |
| **`SEC-14`** | Biên Application & Company (TV3) | `/applications/company` cách ly theo DN, `/companies/me` chặn SV/GV, lịch sử/rút đơn lạ | **PASS** — `vngApps=200`, `svCoMe=403`, `gvCoMe=403`, `hist404=404`, `wd404=404` |

---

## 2. Nhận định & điểm lưu ý bảo mật / kỹ thuật

1. **Không phát hiện lỗi `500` hay lỗ hổng IDOR/SQLi/XSS/Upload nào** trong cả 14 kịch bản mới (`0` fail).
2. **`ToPagedAsync` ([Common.cs](../../backend/src/Internship.Application/Services/Common.cs#L18)):** Đang giới hạn `pageSize` tối đa **`500`** (`Math.Clamp(pageSize, 1, 500)`). Mức này an toàn trước request `99999`; nếu muốn siết chống tải cao hơn nữa ở production, có thể hạ trần xuống `200` cho các endpoint công khai.
3. **Anti-enumeration trên tin tuyển dụng:** `POST /job-posts/{id}/close` trả **`404`** khi doanh nghiệp khác gọi vào (tốt hơn `403` vì không tiết lộ sự tồn tại của ID tin tuyển dụng).
4. **Tổng hợp toàn bộ bộ E2E đang có trong repo:**
   - [acceptance_tv2.py](../../backend/tests/e2e/acceptance_tv2.py): **`8/8 PASS`**
   - [acceptance_tv4.py](../../backend/tests/e2e/acceptance_tv4.py): **`20/20 PASS`**
   - [acceptance_tv5.py](../../backend/tests/e2e/acceptance_tv5.py): **`15/15 PASS`**
   - [acceptance_integration_tv2_tv4_tv5.py](../../backend/tests/e2e/acceptance_integration_tv2_tv4_tv5.py): **`5/5 PASS`**
   - [acceptance_full_tv1_tv2_tv4_tv5.py](../../backend/tests/e2e/acceptance_full_tv1_tv2_tv4_tv5.py): **`5/5 PASS`**
   - [acceptance_security_edge_cases.py](../../backend/tests/e2e/acceptance_security_edge_cases.py): **`14/14 PASS`**
   - **Tổng cộng: `67/67` kịch bản E2E PASS.**
