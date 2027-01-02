# Hệ thống Quản lý & Đăng ký Thực tập Sinh viên

Nền tảng quản lý toàn bộ quy trình **Thực tập công sở (TTCS)** và **Thực tập tốt nghiệp (TTTN)** cho sinh viên Trường Đại học Đồng Tháp: mở đợt thực tập, kiểm tra điều kiện tín chỉ tự động, sàn tin tuyển dụng & ứng tuyển doanh nghiệp, đăng ký thực tập, phân công giảng viên hướng dẫn/phản biện, theo dõi nhật ký tuần, nộp đề cương/báo cáo, chấm điểm theo rubric và **cấp/xác minh chứng nhận thực tập bằng Blockchain**.

> - Tài liệu phân tích nghiệp vụ đầy đủ (v1.6 — cơ cấu nhóm **5 thành viên**): [BA_He_thong_Quan_ly_Thuc_tap.md](BA_He_thong_Quan_ly_Thuc_tap.md) · Mục lục toàn bộ tài liệu: [docs/README.md](docs/README.md)
> - Tài liệu BA & Báo cáo Thành viên 1 (Nhóm trưởng Bùi Dĩ — Đã hoàn thành 100%, đã live production): [BA Nhóm trưởng](docs/ba/BA_ThanhVien1_NhomTruong.md) · [Báo cáo Nhóm trưởng](docs/bao-cao/BaoCao_ThanhVien1_NhomTruong.md) · [Báo cáo OCR P1](docs/chuyen-de/BaoCao_P1_OCR_Vision_TV1.md)
> - Tài liệu BA phân công 4 thành viên còn lại: [TV2 — Auth & Đợt](docs/ba/BA_ThanhVien2.md) · [TV3 — Doanh nghiệp & Tuyển dụng](docs/ba/BA_ThanhVien3.md) · [TV4 — Portal, Tệp & Mobile](docs/ba/BA_ThanhVien4.md) · [TV5 — Điểm, Thông báo & QA](docs/ba/BA_ThanhVien5.md) ([Báo cáo TV5](docs/bao-cao/BaoCao_ThanhVien5.md))
> - Cài đặt chi tiết theo hệ điều hành: [SETUP.md](SETUP.md)

---

## 1. Tính năng chính theo vai trò

| Vai trò | Chức năng chính |
|---|---|
| **Sinh viên** (`Student`) | Kiểm tra điều kiện đăng ký (TTCS `>= 70` TC; TTTN `>= 110` TC và đạt TTCS), ứng tuyển tin tuyển dụng hoặc khai báo đơn vị tự liên hệ kèm giấy tiếp nhận, nộp đề cương/báo cáo, ghi nhật ký tuần, xem điểm và tải chứng nhận QR |
| **Giảng viên** (`Lecturer`) | Duyệt đề cương (TTTN), theo dõi và nhận xét nhật ký tuần, tạo lịch họp hướng dẫn, chấm điểm quá trình/báo cáo (GVHD) và điểm phản biện (GVPB) theo rubric |
| **Nhà tuyển dụng** (`CompanyMember`) | Đăng ký tài khoản doanh nghiệp, đăng tin tuyển dụng, duyệt hồ sơ ứng tuyển và gửi đề nghị tiếp nhận, xác nhận nhật ký tuần của sinh viên, đánh giá kết quả thực tập theo rubric |
| **Giáo vụ / Khoa** (`Admin`) | Mở/đóng đợt thực tập, cấu hình quy chế & công thức điểm theo đợt, xác minh doanh nghiệp & duyệt tin tuyển dụng, duyệt hồ sơ thực tập, phân công GVHD/GVPB (thủ công hoặc tự động), công bố điểm và cấp/thu hồi chứng nhận Blockchain |
| **Công khai** (không cần đăng nhập) | Xem cổng thông tin thực tập, tìm kiếm tin tuyển dụng đang mở, xác minh chứng nhận thực tập qua mã QR hoặc tải file chứng nhận tại `/verify` |

---

## 2. Kiến trúc & Công nghệ

```mermaid
flowchart LR
  WEB[Người dùng Web] --> FE["Frontend<br/>React 19 + Vite :5173"]
  APP[Người dùng Mobile] --> MB["Mobile<br/>Expo / React Native"]
  FE -->|"REST + JWT"| API["Backend<br/>.NET 10 Minimal API :5000"]
  MB -->|"REST + JWT"| API
  API -->|"EF Core 10"| DB[("SQL Server 2022<br/>Docker :1433")]
  API -->|"SHA-256 + Tx"| BC["Hardhat EVM (chainId 31337)<br/>hoặc Polygon Amoy (80002)"]
  API -->|"RAG (Chat only)"| RAG["Qdrant v1.13.4 + Gemini"]
  API -->|"OCR (GPU, zero-retention)"| OCR["Modal GPU L4/T4 (Qwen3.5-4B)"]
```

- Backend chạy **native** (`dotnet run`), SQL Server 2022 chạy trong Docker (`docker-compose.yml`).
- Khi khởi động ở môi trường dev, backend tự chạy EF Core migration và seed dữ liệu mẫu (`Seed:Enabled = true`).
- Smart contract `InternshipRegistry.sol` chỉ lưu `recordId` ngẫu nhiên và mã băm `SHA-256` của chứng nhận/hồ sơ (không lưu dữ liệu cá nhân lên chuỗi).

| Thành phần | Công nghệ |
|---|---|
| Backend | .NET 10, ASP.NET Core Minimal API, EF Core 10 (SQL Server), JWT Bearer, Scalar / OpenAPI |
| Frontend | React 19, Vite 8, React Router 7, Tailwind CSS v4, Radix UI (`dthu-ui`), `qrcode.react` |
| Blockchain | Solidity (`backend/contracts/InternshipRegistry.sol`), live VPS Hardhat EVM (`chainId: 31337`, `BLOCKCHAIN_SIM=false`, `0x5FbDB231...0aa3`) · tùy chọn public testnet Polygon Amoy (`chainId: 80002`) |
| RAG Chatbot | `Qdrant v1.13.4` HNSW (`36` tài liệu / `105` vector) + Gemini `gemini-3.5-flash-lite` *(chỉ dùng cho Chatbot)* |
| OCR / Vision (P1) | `ai-worker/modal_worker.py` trên Modal GPU `L4 → T4` (`qwen3.5-4b-bf16`, `OCR_PROVIDER=modal`, `zeroRetention=true`) |
| CI/CD & Hosting | GitHub Actions **11 tầng / 22 job** · FE Netlify `https://dthu-internship.netlify.app` · BE VPS `180.93.154.231` |
| Mobile | Expo SDK 58, `expo-router`, React Native 0.88, `expo-camera`, `expo-secure-store` |
| Cơ sở dữ liệu | SQL Server 2022 (Docker container `internship-sqlserver`, database `Internship`) |
| Tooling | `run.sh` (macOS/Linux/WSL), Docker Compose, AI-DLC (`aidlc/`) |

---

## 3. Cấu trúc thư mục

```text
.
├── backend/                     # ASP.NET Core solution (Internship.slnx)
│   ├── contracts/               # Smart contract Solidity (InternshipRegistry.sol)
│   ├── src/
│   │   ├── Internship.Api/            # Minimal API endpoints, cấu hình, App_Data
│   │   ├── Internship.Application/    # Services (Auth, Period, Internship, Evaluation, Blockchain...), DTO
│   │   ├── Internship.Domain/         # Entities, enums, PeriodConfig, ScoringCalculator
│   │   └── Internship.Infrastructure/ # EF Core, migrations, DbSeeder, FileStorage, Blockchain gateway
│   └── tests/                   # Unit & integration tests
├── frontend/                    # React + Vite (web)
│   └── src/
│       ├── app/                 # App.tsx, router.tsx
│       ├── features/            # student, lecturer, company, admin, public, auth, verify, portal...
│       ├── components/          # UI kit (ui/, blocks/) & components dùng chung
│       ├── data/                # store.tsx, types.ts
│       └── lib/                 # API client, helpers
├── mobile/                      # Expo app (iOS/Android/web)
├── docs/                        # Mục lục (README.md), ba/, bao-cao/, chuyen-de/ (xem docs/README.md)
├── BA_He_thong_Quan_ly_Thuc_tap.md  # Tài liệu Phân tích Nghiệp vụ (BA) chuẩn
├── docker-compose.yml           # SQL Server 2022
├── run.sh                       # Script chạy DB + backend + frontend (macOS/Linux/WSL)
├── SETUP.md                     # Hướng dẫn cài đặt theo hệ điều hành
└── aidlc/                       # Tài liệu & trạng thái quy trình AI-DLC
```

---

## 4. Cổng & dịch vụ

| Dịch vụ | URL / Cổng | Ghi chú |
|---|---|---|
| Backend API | http://localhost:5000 | Cấu hình trong `backend/src/Internship.Api/appsettings.json` |
| API Docs (Scalar) | http://localhost:5000/scalar/v1 | Bật ở môi trường Development |
| OpenAPI JSON | http://localhost:5000/openapi/v1.json | Đặc tả API |
| Frontend Web | http://localhost:5173 | Vite dev server (CORS đã cấu hình sẵn) |
| Trang xác minh QR | http://localhost:5173/verify | Xác minh chứng nhận thực tập công khai |
| SQL Server | `localhost:1433` | User `sa` / Password `Internship@12345`, database `Internship` |
| Mobile (Expo) | http://localhost:8081 | Metro bundler |

---

## 5. Tài khoản demo được seed sẵn

Seed dữ liệu chạy tự động khi bảng `Users` đang trống (`backend/src/Internship.Infrastructure/Persistence/DbSeeder.cs`):

| Tài khoản / Email | Mật khẩu | Vai trò | Ghi chú |
|---|---|---|---|
| `admin` / `admin@dthu.edu.vn` | `Admin@123` | `Admin` | Giáo vụ Phòng Đào tạo |
| `gv001` .. `gv012` | `Gv@12345` | `Lecturer` | Giảng viên hướng dẫn / phản biện (`gv001`: `luong.thai.ngoc@dthu.edu.vn`) |
| `sv001` .. `sv005` | `Sv@12345` | `Student` | `sv001` (118 TC, đạt TTCS), `sv003` (95 TC), `sv004` (75 TC), `sv005` (60 TC) |
| `hr@fpt-demo.vn` | `Hr@12345` | `CompanyMember` | Đại diện tuyển dụng doanh nghiệp (cùng các DN đối tác VNPT, Bosch, Axon, Vietcombank, BIDV...) |

---

## 6. Nhóm API chính

Tất cả endpoint dưới `/api` yêu cầu `Authorization: Bearer <token>`, ngoại trừ `/api/auth/*`, `/api/public/*` và `/api/job-posts` (GET công khai).

| Nhóm endpoint | Chức năng |
|---|---|
| `/api/auth/*` | Đăng nhập (`POST /login`), đăng ký tài khoản doanh nghiệp (`POST /register-company`) |
| `/api/public/*` | Xác minh chứng nhận Blockchain (`POST /verify`, `POST /verify-file`, `GET /verify/{recordId}`), danh sách đợt mở, cổng thông tin |
| `/api/periods/*` | Quản lý đợt thực tập, kiểm tra điều kiện đăng ký (`/eligibility`), phân công GVHD tự động, công bố điểm |
| `/api/companies/*`, `/api/job-posts/*`, `/api/applications/*` | Hồ sơ & xác minh doanh nghiệp, đăng/duyệt tin tuyển dụng, ứng tuyển & chấp nhận đề nghị |
| `/api/internships/*`, `/api/change-requests/*` | Đăng ký thực tập, duyệt hồ sơ, phân công GVHD/GVPB/mentor, yêu cầu đổi nơi thực tập |
| `/api/logs/*`, `/api/reports/*`, `/api/evaluations/*` | Nhật ký tuần, đề cương/báo cáo cuối, lịch họp, chấm điểm rubric & khóa/mở khóa điểm |
| `/api/certificates/*` | Cấp chứng nhận đơn lẻ/hàng loạt, thu hồi/cấp lại, gửi lại, xử lý hàng đợi, quản lý ví `ISSUER_ROLE` |
| `/api/chat/*`, `/api/admin/kb/*` | Phiên & hội thoại RAG Chatbot (Gemini + Qdrant HNSW), quản trị kho tri thức & Benchmark 20 kịch bản |
| `/api/extractions/*` | Tạo job OCR nền (consent), đối chiếu `AiJson`/`FinalJson`, thống kê OCR (`byTask`, cache SHA-256) |

---

## 7. Bắt đầu nhanh

**macOS / Linux / WSL:**

```bash
./run.sh          # Khởi động SQL Server (Docker) + Backend (.NET) + Frontend (Vite)
./run.sh stop     # Dừng toàn bộ tiến trình và container DB
```

**Windows (PowerShell/CMD):** xem hướng dẫn thủ công trong [SETUP.md](SETUP.md#windows) hoặc chạy `./run.sh` qua WSL2.

Sau khi khởi động, truy cập http://localhost:5173 và đăng nhập bằng một trong các tài khoản ở mục 5.

---

## 8. Lệnh thường dùng

```bash
# Backend (.NET 10)
dotnet build backend/Internship.slnx
dotnet test  backend/Internship.slnx
dotnet run --project backend/src/Internship.Api --launch-profile http

# Frontend (React + Vite)
cd frontend && npm install && npm run dev
npm run build && npm run lint

# Mobile (Expo)
cd mobile && npm install && npm start

# Database (SQL Server 2022)
docker compose up -d sqlserver      # Bật SQL Server
docker compose down                 # Tắt (giữ dữ liệu)
docker compose down -v              # Tắt + xóa volume (seed lại dữ liệu mẫu)
```

---

## 9. Quy ước phát triển

- **Ngôn ngữ**: mã nguồn/API dùng tiếng Anh, giao diện và thông báo cho người dùng dùng tiếng Việt.
- **UI**: tái sử dụng component trong `frontend/src/components/ui` và `blocks` (`dthu-ui`).
- **Migration**: tạo migration mới bằng `dotnet ef` (không sửa các file migration đã commit).
- **Bảo mật cấu hình**: `appsettings.json` chỉ dùng cho môi trường dev; production cấu hình qua biến môi trường (`ConnectionStrings__Default`, `Jwt__Key`, `Blockchain__PrivateKey`). Để bật email Gmail, cấu hình `Gmail__Address` và `Gmail__AppPassword` (Google App Password); nếu để trống, email được giữ trong hàng đợi.
