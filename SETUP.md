# SETUP — Hướng dẫn cài đặt môi trường (Linux · Windows · macOS)

Hướng dẫn chi tiết giúp máy mới (từ lúc vừa clone repo) chạy được đầy đủ **SQL Server + Backend (.NET 10) + Frontend (React/Vite) + Mobile (Expo)** cho **Hệ thống Quản lý & Đăng ký Thực tập Sinh viên**.

> Tổng quan hệ thống & API: [README.md](README.md) · Tài liệu nghiệp vụ: [BA_He_thong_Quan_ly_Thuc_tap.md](BA_He_thong_Quan_ly_Thuc_tap.md)

---

## 1. Yêu cầu phiên bản

| Công cụ | Phiên bản | Bắt buộc cho |
|---|---|---|
| **.NET SDK** | **10.0** (`10.0.4xx`) | Backend (`Internship.Api`) |
| **Node.js** | **22 LTS trở lên** (khuyến nghị 22 hoặc 24) | Frontend, Mobile |
| **npm** | **10+** (đi kèm Node.js) | Frontend, Mobile |
| **Docker + Compose** | Docker Engine 24+ / Docker Desktop 4.x | SQL Server 2022 |
| **Git** | **2.40+** | Clone & quản lý mã nguồn |
| **RAM trống** | Tối thiểu **4 GB** (riêng SQL Server ~1.2 GB) | Chạy container & dev server |

Kiểm tra nhanh trên terminal (Linux/WSL/macOS hoặc PowerShell):

```bash
dotnet --version          # 10.0.xxx
node --version            # v22.x / v24.x
npm --version             # 10.x+
docker --version
docker compose version
git --version
```

---

## 2. Cài đặt công cụ theo hệ điều hành

### 2.1 Linux (Ubuntu / Debian)

Chạy lần lượt các lệnh sau:

```bash
# 1. Cài .NET 10 SDK (Ubuntu 24.04 — đổi 24.04 thành 22.04 nếu dùng bản 22.04)
sudo apt-get update && sudo apt-get install -y wget apt-transport-https
wget https://packages.microsoft.com/config/ubuntu/24.04/packages-microsoft-prod.deb -O /tmp/ms.deb
sudo dpkg -i /tmp/ms.deb && rm -f /tmp/ms.deb
sudo apt-get update && sudo apt-get install -y dotnet-sdk-10.0

# 2. Cài Node.js 22 LTS, Git và lsof (lsof cần cho ./run.sh)
curl -fsSL https://deb.nodesource.com/setup_22.x | sudo -E bash -
sudo apt-get install -y nodejs git lsof

# 3. Cài Docker Engine + Docker Compose plugin
curl -fsSL https://get.docker.com | sudo sh
sudo usermod -aG docker "$USER"
sudo systemctl enable --now docker
```

> ⚠️ Sau lệnh `usermod -aG docker "$USER"`, **đăng xuất rồi đăng nhập lại** (hoặc chạy `newgrp docker`) để chạy `docker` không cần `sudo`.

*Với Fedora / Arch Linux:* cài các gói tương đương (`dotnet-sdk-10.0`, `nodejs`, `npm`, `git`, `lsof`, `procps-ng`, `docker`, `docker-compose`).

---

### 2.2 Windows 10 / 11

Bạn có **2 cách** chạy trên Windows:

- **Cách A — PowerShell trực tiếp (khuyến nghị nếu quen Windows thuần):** không cần WSL cho app, chỉ cần Docker Desktop.
- **Cách B — WSL2 (Ubuntu):** dùng được `./run.sh` y như Linux.

#### Cài đặt cho Cách A (Windows thuần — PowerShell)

1. **Docker Desktop**: tải và cài từ https://www.docker.com/products/docker-desktop/
   - Mở Docker Desktop và chờ biểu tượng Docker dưới khay hệ thống báo *Engine running*.
2. **.NET 10 SDK (x64)**: tải bộ cài **SDK 10.0.x** cho Windows tại https://dotnet.microsoft.com/download/dotnet/10.0 (hoặc chạy `winget install Microsoft.DotNet.SDK.10`).
3. **Node.js 22 LTS**: tải từ https://nodejs.org (chọn bản LTS) hoặc `winget install OpenJS.NodeJS.LTS`.
4. **Git for Windows**: tải từ https://git-scm.com/download/win hoặc `winget install Git.Git`.
5. Mở **PowerShell mới** và kiểm tra `dotnet --version`, `node --version`, `docker compose version`.

#### Cài đặt bổ sung cho Cách B (WSL2 — để dùng `./run.sh`)

1. Mở PowerShell với quyền **Administrator**:
   ```powershell
   wsl --install
   wsl --set-default-version 2
   ```
   Khởi động lại máy, mở **Ubuntu (WSL)** để tạo user Linux.
2. Trong **Docker Desktop** → *Settings → Resources → WSL Integration* → bật tích hợp cho **Ubuntu**.
3. Trong terminal **Ubuntu (WSL)**, cài `.NET 10 SDK`, `Node.js 22`, `git`, `lsof` theo các bước ở **mục 2.1** (bỏ bước cài Docker Engine vì đã dùng Docker Desktop của Windows).

> ⚠️ Không chạy `./run.sh` trong **Git Bash**, vì Git Bash thiếu `lsof` và `pgrep`. Trên Windows, hãy dùng **PowerShell** (mục 5.2) hoặc **WSL2** (mục 4).

---

### 2.3 macOS (Apple Silicon & Intel)

```bash
brew install --cask dotnet-sdk
brew install node git
brew install --cask docker
open -a Docker
```

- Trên Apple Silicon, image SQL Server 2022 (`linux/amd64`) chạy qua Rosetta/emulation nên lần đầu khởi động mất khoảng 20–40 giây.

---

## 3. Clone & Cấu hình dự án

```bash
git clone https://github.com/buidi2004/web-technology-and-project-management.git
cd web-technology-and-project-management
```

### 3.1 Backend (`backend/src/Internship.Api/appsettings.json`)

Cấu hình mặc định cho môi trường dev đã sẵn sàng, **không cần chỉnh sửa** để chạy local:

- **URL API**: `http://0.0.0.0:5000`
- **Database**: `Server=localhost,1433;Database=Internship;User Id=sa;Password=Internship@12345;TrustServerCertificate=True;Encrypt=False`
- **Seed dữ liệu**: `Seed:Enabled = true`
- **Blockchain**: mặc định cấu hình Polygon Amoy Testnet (`ChainId: 80002`, `RpcUrl: https://rpc-amoy.polygon.technology`, `GasLimit: 250000`). Nếu chưa cấu hình `ContractAddress` / `PrivateKey` thật hoặc muốn chạy mô phỏng cục bộ, đặt `Blockchain__UseSimulation=true` (dữ liệu ghi vào `App_Data/chain-ledger.json`).

### 3.2 Frontend (`frontend/.env.local`)

Mặc định frontend gọi API ở `http://localhost:5000`. Chỉ cần tạo `frontend/.env.local` nếu backend chạy ở địa chỉ/cổng khác:

```dotenv
VITE_API_URL=http://localhost:5000
```

### 3.3 Mobile (`mobile/.env`)

Tạo `mobile/.env` nếu cần trỏ về IP LAN khi test trên điện thoại thật:

```dotenv
# iOS Simulator / Web: mặc định http://localhost:5000
# Android Emulator: mặc định http://10.0.2.2:5000
# Điện thoại thật (cùng Wi-Fi với máy tính):
EXPO_PUBLIC_API_URL=http://<IP-LAN-cua-may-tinh>:5000
```

---

## 4. Chạy nhanh một lệnh bằng `./run.sh` (Linux · WSL2 · macOS)

```bash
chmod +x run.sh    # chỉ cần lần đầu
./run.sh           # khởi động SQL Server (Docker) + Backend (.NET) + Frontend (Vite)
```

Script tự động thực hiện:
1. Kiểm tra Docker daemon và bật container `internship-sqlserver` (`docker compose up -d sqlserver`), chờ trạng thái `healthy`.
2. Chạy `dotnet run --project src/Internship.Api --launch-profile http` (ghi log vào `logs/backend.log`) và chờ cổng `5000`.
3. Chạy `npm install` (nếu chưa có `node_modules`) và `npm run dev` (ghi log vào `logs/frontend.log`), chờ cổng `5173`.
4. Nhấn `Ctrl+C` để dừng toàn bộ backend/frontend do script khởi chạy.

Các lệnh phụ của `run.sh`:

```bash
./run.sh backend     # Chỉ chạy SQL Server + Backend
./run.sh frontend    # Chỉ chạy Frontend
./run.sh stop        # Dừng backend, frontend và container SQL Server
./run.sh --help      # Xem hướng dẫn
```

Kiểm tra nhanh sau khi chạy:

```bash
curl -s -o /dev/null -w "%{http_code}\n" http://localhost:5000/scalar/v1   # 200
curl -s -o /dev/null -w "%{http_code}\n" http://localhost:5173            # 200
```

---

## 5. Chạy thủ công từng thành phần

### 5.1 Trên Linux / WSL2 / macOS

Mở 2 terminal tại thư mục gốc dự án:

```bash
# Terminal 1 — Khởi động SQL Server và chờ healthy, sau đó chạy Backend
docker compose up -d sqlserver
docker inspect --format '{{.State.Health.Status}}' internship-sqlserver   # chờ hiện "healthy"
dotnet run --project backend/src/Internship.Api --launch-profile http
```

```bash
# Terminal 2 — Cài package và chạy Frontend
cd frontend
npm install
npm run dev
```

### 5.2 Trên Windows (PowerShell — không dùng WSL)

Đảm bảo **Docker Desktop** đang mở, sau đó mở **2 cửa sổ PowerShell** tại thư mục gốc dự án:

```powershell
# PowerShell 1 — Bật SQL Server và chạy Backend
docker compose up -d sqlserver
docker inspect --format "{{.State.Health.Status}}" internship-sqlserver   # chờ hiện "healthy"
dotnet run --project backend/src/Internship.Api --launch-profile http
```

```powershell
# PowerShell 2 — Cài package và chạy Frontend
cd frontend
npm install
npm run dev
```

Mở trình duyệt tại:
- **Web App**: http://localhost:5173
- **API Docs (Scalar)**: http://localhost:5000/scalar/v1

---

## 6. Chạy Mobile (Expo)

```bash
cd mobile
npm install
npm start          # Mở Expo Go trên điện thoại để quét QR
npm run android    # Chạy trên Android Emulator
npm run ios        # Chạy trên iOS Simulator (chỉ macOS)
```

- Trên **Android Emulator**, code tự dùng `10.0.2.2:5000`.
- Trên **thiết bị thật**, máy tính và điện thoại phải cùng mạng Wi-Fi; lấy IP LAN (`hostname -I` trên Linux, `ipconfig` trên Windows) và mở firewall cổng `5000` nếu bị chặn.

---

## 7. Biến môi trường

### Backend (ghi đè `appsettings.json`)

| Biến | Ý nghĩa | Ví dụ |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | Môi trường chạy | `Development` / `Production` |
| `ASPNETCORE_URLS` | Cổng lắng nghe | `http://0.0.0.0:5000` |
| `ConnectionStrings__Default` | Chuỗi kết nối SQL Server | `Server=localhost,1433;Database=Internship;...` |
| `Jwt__Key` | Khóa ký JWT (bắt buộc đổi khi deploy) | chuỗi tối thiểu 32 ký tự |
| `Seed__Enabled` | Tự seed dữ liệu mẫu khi DB trống | `true` / `false` |
| `Blockchain__UseSimulation` | Bật ledger mô phỏng cục bộ | `true` / `false` |
| `Blockchain__RpcUrl` | RPC node Polygon | `https://rpc-amoy.polygon.technology` |
| `Blockchain__ContractAddress` | Địa chỉ smart contract `InternshipRegistry` | `0x...` |
| `Blockchain__PrivateKey` | Private key ví `ISSUER_ROLE` | `0x...` |
| `Cors__AllowedOrigins__0` | Origin frontend bổ sung | `http://localhost:5173` |

Cách set biến môi trường:
- **Linux/macOS**: `export Blockchain__UseSimulation=true`
- **Windows PowerShell**: `$env:Blockchain__UseSimulation = "true"`

---

## 8. Database, Migration & Seed dữ liệu

- Backend **tự động áp dụng migration** khi khởi động (`DatabaseExtensions`).
- **Seed dữ liệu mẫu** chỉ chạy khi bảng `Users` đang trống (`DbSeeder.cs`), tạo sẵn:
  - Giáo vụ: `admin` / `Admin@123`
  - Giảng viên: `gv001` .. `gv012` / `Gv@12345`
  - Sinh viên: `sv001` .. `sv005` / `Sv@12345`
  - Doanh nghiệp đối tác: `hr@fpt-demo.vn` (và các đối tác khác) / `Hr@12345`
  - Các đợt thực tập TTCS, TTTN, tin tuyển dụng, tin tức & thư viện ảnh mẫu.
- Dữ liệu SQL Server lưu trong Docker volume `internship-sqlserver-data` nên `docker compose down` **không làm mất dữ liệu**.

Thao tác EF Core CLI (từ thư mục `backend/`):

```bash
cd backend
dotnet tool restore

# Tạo migration mới
dotnet ef migrations add <TenMigration> \
  --project src/Internship.Infrastructure \
  --startup-project src/Internship.Api

# Áp migration thủ công
dotnet ef database update \
  --project src/Internship.Infrastructure \
  --startup-project src/Internship.Api
```

Reset hoàn toàn database về trạng thái seed ban đầu:

```bash
docker compose down -v
docker compose up -d sqlserver
```

---

## 9. Kiểm thử & Build

```bash
# Backend
dotnet build backend/Internship.slnx
dotnet test  backend/Internship.slnx

# Frontend
cd frontend
npm run lint
npm run build
npm run preview
```

---

## 10. Xử lý sự cố thường gặp

| Hiện tượng | Nguyên nhân & Cách khắc phục |
|---|---|
| `Cannot connect to the Docker daemon` | Docker chưa chạy. **Linux**: `sudo systemctl start docker`. **Windows/macOS**: mở Docker Desktop. |
| `permission denied` khi chạy `docker` trên Linux | Chưa thêm user vào nhóm `docker`: chạy `sudo usermod -aG docker "$USER"` rồi đăng xuất/đăng nhập lại. |
| Lỗi `MSB4062` (`Microsoft.NET.ProjectData.Tasks.dll` / `System.Runtime 10.0.0.0`) | Terminal trong VS Code/C# Dev Kit chèn biến MSBuild của .NET 10. Dùng `./run.sh` (đã tự lọc sẵn) hoặc chạy trong terminal hệ thống, hoặc `unset CustomBeforeMicrosoftCommonTargets CustomAfterMicrosoftCommonTargets CustomBeforeMicrosoftCSharpTargets CustomAfterMicrosoftCSharpTargets MSBuildUserExtensionsPath` trước khi `dotnet run`. |
| Container `internship-sqlserver` mãi `starting` | Máy đang khởi tạo SQL Server lần đầu. Chờ 30–60s; kiểm tra `docker logs internship-sqlserver`. |
| `Ports are not available: 1433` | Đã có SQL Server khác chiếm cổng 1433. Tắt dịch vụ SQL Server sẵn có trên máy (đặc biệt hay gặp trên Windows Services) hoặc đổi port ánh xạ trong `docker-compose.yml`. |
| Cổng `5000` hoặc `5173` đã có tiến trình chiếm | **Linux/WSL**: `./run.sh stop` hoặc `lsof -ti:5000 \| xargs kill`. **Windows PowerShell**: `Get-NetTCPConnection -LocalPort 5000 \| Select-Object OwningProcess` rồi `Stop-Process -Id <PID>`. |
| `run.sh: lsof: command not found` | **Linux**: `sudo apt install lsof`. **Windows**: chạy `./run.sh` trong **WSL2**, không chạy bằng Git Bash. |
| `dotnet ef: command not found` | Chạy `cd backend && dotnet tool restore`. |
| Frontend báo lỗi CORS | Kiểm tra `Cors:AllowedOrigins` trong `appsettings.json` đã có đúng URL frontend chưa, sau đó khởi động lại backend. |
| Đăng nhập tài khoản seed thất bại | Database đã có dữ liệu cũ nên seed bị bỏ qua. Chạy `docker compose down -v` rồi khởi động lại. |

Xem log chi tiết:

```bash
docker logs -f internship-sqlserver
tail -f logs/backend.log logs/frontend.log     # khi chạy bằng ./run.sh
```

---

## 11. Checklist sau khi cài đặt

- [ ] `dotnet --version` → `10.0.xxx`
- [ ] `node --version` → `v22+`
- [ ] `docker inspect --format '{{.State.Health.Status}}' internship-sqlserver` → `healthy`
- [ ] Truy cập `http://localhost:5000/scalar/v1` → HTTP `200`
- [ ] Truy cập `http://localhost:5173` → mở được cổng thông tin & trang đăng nhập
- [ ] Đăng nhập thử `sv001 / Sv@12345`, `gv001 / Gv@12345`, `admin / Admin@123`, `hr@fpt-demo.vn / Hr@12345`
- [ ] `dotnet test backend/Internship.slnx` → pass toàn bộ
