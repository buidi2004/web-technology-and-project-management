# Bàn giao trên GitHub — nhánh TV2

Repository đích: https://github.com/buidi2004/web-technology-and-project-management

Nhánh TV2 được chuẩn bị từ TV4 tại commit `ae3b599d90f4d710fbe6271fa682c89bc5a6d197`. Toàn bộ project M2 độc lập nằm trong `tv2/`: api, host Development, web, contracts, tests, scripts, Word gốc và tài liệu/minh chứng. Mã nghiệp vụ backend/frontend/mobile đã có trên TV4 được giữ nguyên. README gốc chỉ bổ sung đường dẫn tới TV2; CI TV2 được đặt tại `.github/workflows/tv2-m2.yml` ở gốc repository và chạy với working directory `tv2`.

Chạy từ clone repository:

```powershell
Set-Location tv2
./scripts/setup-dev.ps1
./scripts/run-dev.ps1 -Module M2 -UseFakes
# Terminal thứ hai, cũng trong tv2:
$env:VITE_ENABLE_DEV_AUTH='true'
npm --prefix web run dev
```

Không commit .env, local auth/storage, PDF riêng của người dùng, cache/runtime, node_modules, bin/obj/dist hay ZIP. `.env.example` chỉ chứa placeholder; setup tự tạo mật khẩu SQL Server local. Các PDF trong contracts là fixture hư cấu. Hai Word giữ nguyên SHA-256. HANDOVER-MANIFEST.sha256 đối chiếu snapshot được xuất bản; source fingerprint của bản giải nén sạch nằm trong docs/evidence/fresh-package.json.

Bản rà soát 2.2.1 sửa hai lỗi nhỏ của nháp: xóa nháp khi người dùng hoàn tác toàn bộ về dữ liệu hệ thống; không coi thay đổi thứ tự các lựa chọn dạng tập hợp là thay đổi dữ liệu. Có kiểm thử hồi quy cho cả hai và luồng hoàn tác trên trình duyệt. Kết quả chạy thực tế lấy từ TEST-REPORT.md, không cộng các lượt chạy lại vào tổng.

Đây là bàn giao TV2 để nhóm ghép, chưa phải tích hợp hoàn chỉnh năm module. Host chung cần làm theo INTEGRATION.md và MERGE-CHECKLIST.md về auth, ports, mapping/migration và API adapter. Không dùng DevHost/DevAuth làm production. Không đưa ghi chú riêng CV vào CvRef/application snapshot.

CI ghim ubuntu-24.04 vì Playwright 1.56.1 chưa hỗ trợ ubuntu-26.04 mà ubuntu-latest đang trỏ tới ở lần chạy đầu. Trạng thái CI thực tế: https://github.com/buidi2004/web-technology-and-project-management/actions/workflows/tv2-m2.yml


Kiểm thử PDF live dùng dữ liệu blob thực được hiển thị trong iframe, đối chiếu magic, size, MIME và header bảo vệ của request hoàn tất. React StrictMode có thể hủy probe đầu; response body CDP của probe đó không đại diện cho PDF mà người dùng xem. Có test hồi quy cho abort-first/render-active.

