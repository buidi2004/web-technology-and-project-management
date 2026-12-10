# Luồng Blockchain - Hệ thống quản lý thực tập

## 1. Mục đích

Blockchain chỉ lưu dữ liệu tối thiểu để xác minh chứng nhận:

- `recordId`: mã định danh ngẫu nhiên dạng `bytes32`.
- `dataHash`: SHA-256 của file chứng nhận hoặc dữ liệu cần neo.
- Trạng thái thu hồi và thời điểm thu hồi.

Không ghi họ tên, MSSV, email hoặc thông tin cá nhân lên blockchain.

## 2. Luồng cấp chứng nhận

```text
Frontend Admin
    |
    | POST /api/certificates/issue/{internshipId}
    v
Backend BlockchainService
    |
    | Kiểm tra: SV đạt, điểm đã công bố và đã khóa
    | Tạo file chứng nhận JSON
    | Tính SHA-256
    | Lưu file + BlockchainRecord(status = Queued)
    v
BlockchainWorker
    |
    | Lấy các record Queued
    | Gọi IBlockchainGateway.IssueAsync()
    v
PolygonAmoyBlockchainGateway
    |
    | Nethereum ký transaction bằng wallet issuer
    | Gọi InternshipRegistry.issue(recordId, dataHash)
    | Chờ transaction receipt
    v
Polygon Amoy Smart Contract
    |
    | Ghi record on-chain
    v
Backend
    |
    | Lưu TxHash, ConfirmedAt, Status = Confirmed
    | Gửi notification cho sinh viên
    v
Frontend Student
    |
    | Hiển thị chứng nhận và link xác minh
```

## 3. Luồng xác minh công khai

### Xác minh bằng mã và hash

```text
Người dùng nhập recordId + dataHash
    |
    | POST /api/public/verify
    v
Backend BlockchainService.VerifyAsync()
    |
    | Đọc record từ Polygon Amoy
    | Đọc metadata nội bộ nếu có
    | So sánh dataHash
    v
Kết quả
    |
    +-- NotFound: không có record trên chain
    +-- Mismatch: hash file không khớp
    +-- Valid: record tồn tại và chưa thu hồi
    +-- Revoked: record đã thu hồi
```

### Xác minh bằng file

```text
Người dùng upload file
    |
    | POST /api/public/verify-file
    v
Backend băm file bằng SHA-256
    |
    | Gọi lại VerifyAsync(recordId, dataHash)
    v
Trả về kết quả xác minh
```

## 4. Vòng đời BlockchainRecord

```text
Queued -> Sent -> Confirmed
   |       |
   |       +-> Failed -> Queued (Retry)
   |
   +-> Failed

Confirmed -> Revoked
```

| Trạng thái | Ý nghĩa |
|---|---|
| `Queued` | Đã tạo record nội bộ, chờ worker gửi lên chain |
| `Sent` | Đã bắt đầu gửi transaction |
| `Confirmed` | Transaction đã có receipt thành công |
| `Failed` | Gửi transaction thất bại, lưu lý do và tăng retry count |
| `Revoked` | Chứng nhận đã bị thu hồi trên chain |

## 5. Luồng thu hồi/cấp lại

```text
Admin gọi POST /api/certificates/{id}/revoke
    |
    | BlockchainService kiểm tra lý do
    | Nếu record đã Confirmed: gọi revoke() trên chain
    | Đánh dấu record cũ = Revoked
    |
    +-- Không cấp lại: kết thúc
    |
    +-- Cấp lại:
          tạo record mới
          liên kết ReplacedById
          đưa record mới vào Queued
```

## 6. Smart contract

File contract:

```text
backend/contracts/InternshipRegistry.sol
```

Các hàm chính:

- `issue(bytes32 recordId, bytes32 dataHash)`: cấp record mới.
- `revoke(bytes32 recordId, bytes32 replacedBy)`: thu hồi record.
- `getRecord(bytes32 recordId)`: đọc dữ liệu để xác minh.
- `setIssuer(address issuer, bool active)`: cấp hoặc thu hồi quyền phát hành.

Chỉ wallet nằm trong danh sách `issuers` mới được gọi `issue` và `revoke`.

## 7. Thành phần backend

| Thành phần | Vai trò |
|---|---|
| `BlockchainService` | Nghiệp vụ cấp, thu hồi, verify và retry |
| `IBlockchainGateway` | Abstraction giao tiếp blockchain |
| `PolygonAmoyBlockchainGateway` | Gateway thật dùng Nethereum |
| `SimulatedBlockchainGateway` | Gateway mô phỏng cho dev/demo |
| `BlockchainWorker` | Gửi các record `Queued` bất đồng bộ |
| `BlockchainRecord` | Lưu trạng thái giao dịch trong SQL Server |
| `InternshipRegistry.sol` | Smart contract trên Polygon Amoy |

## 8. Cấu hình

Mặc định hệ thống dùng gateway mô phỏng để dev không cần wallet:

```json
{
  "Blockchain": {
    "UseSimulation": true,
    "RpcUrl": "https://rpc-amoy.polygon.technology",
    "ChainId": 80002,
    "ContractAddress": "",
    "PrivateKey": ""
  }
}
```

Để dùng Polygon Amoy thật, ưu tiên dùng environment variables:

```bash
export Blockchain__UseSimulation=false
export Blockchain__RpcUrl="https://rpc-amoy.polygon.technology"
export Blockchain__ChainId=80002
export Blockchain__ContractAddress="0x..."
export Blockchain__PrivateKey="..."
```

Private key không được commit vào source code hoặc `appsettings.json`.

## 9. Frontend

Frontend gọi các endpoint backend, không gọi blockchain trực tiếp:

- Admin cấp chứng nhận: `POST /api/certificates/issue/{internshipId}`.
- Admin cấp hàng loạt: `POST /api/certificates/issue-batch/{periodId}`.
- Admin thu hồi: `POST /api/certificates/{id}/revoke`.
- Sinh viên xem danh sách: `GET /api/certificates`.
- Tải chứng nhận: `GET /api/certificates/{id}/download`.
- Công khai xác minh: `POST /api/public/verify`.
- Công khai xác minh file: `POST /api/public/verify-file`.

Frontend chỉ hiển thị trạng thái, `TxHash`, link verify và kết quả xác minh. Private key và RPC signing không bao giờ được đưa xuống trình duyệt.

## 10. Xử lý lỗi

- Transaction lỗi được lưu `FailureReason` và tăng `RetryCount`.
- Admin gọi `POST /api/certificates/{id}/retry` để đưa record về `Queued`.
- Worker tránh ghi trùng bằng cách kiểm tra record trên chain trước khi gọi `issue`.
- Nếu cần cấp lại, chứng nhận cũ phải được thu hồi và record mới liên kết qua `ReplacedById`.

## 11. Cách demo trên web cho người không rành kỹ thuật

### Cách A: Demo mô phỏng, không cần ví và không cần MATIC

Đây là cách dễ nhất khi thuyết trình trên máy cá nhân.

1. Mở Terminal và chạy backend:

```bash
dotnet run --project backend/src/Ctxh.Api/Ctxh.Api.csproj
```

2. Mở Terminal thứ hai và chạy frontend:

```bash
cd frontend
npm run dev
```

3. Mở `http://localhost:5173`.
4. Đăng nhập tài khoản quản trị hoặc chọn tài khoản demo.
5. Mở menu `Chứng nhận blockchain`.
6. Chọn sinh viên đã đạt, đã công bố điểm và đã khóa điểm.
7. Bấm `Cấp chứng nhận`.
8. Chờ khoảng 10-20 giây rồi bấm làm mới danh sách.

Trạng thái thường đi qua:

```text
Queued -> Sent -> Confirmed
```

Sau khi `Confirmed`, copy `RecordId` và `DataHash`, mở menu `Xác minh chứng nhận`, nhập hai giá trị này rồi bấm `Xác minh`. Kết quả mong đợi là `Chứng nhận hợp lệ`.

Để chứng minh hệ thống phát hiện dữ liệu giả, sửa một ký tự trong `DataHash` rồi xác minh lại. Kết quả sẽ là `Tệp khác với bản gốc đã ghi trên chuỗi`.

Cuối cùng quay lại màn hình quản trị, bấm `Thu hồi`, nhập lý do và xác minh lại. Kết quả sẽ là `Chứng nhận đã bị thu hồi`.

### Cách B: Demo Polygon Amoy thật

Cách này dùng transaction thật trên testnet.

#### Chuẩn bị một lần

1. Deploy `backend/contracts/InternshipRegistry.sol` lên Polygon Amoy.
2. Lấy địa chỉ contract.
3. Dùng một ví demo riêng, không dùng ví cá nhân chính.
4. Xin test MATIC từ Polygon Amoy faucet.
5. Đảm bảo wallet backend được cấp issuer bằng `setIssuer`.

#### Bật blockchain thật

Đặt các biến môi trường trước khi chạy backend:

```bash
export Blockchain__UseSimulation=false
export Blockchain__RpcUrl="https://rpc-amoy.polygon.technology"
export Blockchain__ChainId=80002
export Blockchain__ContractAddress="0x_DIA_CHI_CONTRACT"
export Blockchain__PrivateKey="PRIVATE_KEY_WALLET_DEMO"
```

Sau đó chạy lại backend:

```bash
dotnet run --project backend/src/Ctxh.Api/Ctxh.Api.csproj
```

Thực hiện lại quy trình cấp chứng nhận. Lần này `TxHash` là transaction thật. Copy hash và mở:

```text
https://amoy.polygonscan.com/tx/<TX_HASH>
```

Trên explorer, người xem có thể thấy transaction thành công trên Polygon Amoy.

### Kịch bản demo 5 phút

1. Đăng nhập quản trị.
2. Chọn sinh viên đủ điều kiện.
3. Bấm cấp chứng nhận.
4. Giải thích `Queued` là backend đang xử lý bất đồng bộ.
5. Làm mới để thấy `Confirmed`.
6. Mở `TxHash` trên PolygonScan Amoy.
7. Xác minh chứng nhận trên web.
8. Sửa hash để chứng minh phát hiện file giả.
9. Thu hồi chứng nhận.
10. Xác minh lại để thấy `Revoked`.

### Nếu demo không chạy

| Hiện tượng | Cách xử lý |
|---|---|
| Mãi ở `Queued` | Kiểm tra backend còn chạy và chờ worker 10-20 giây |
| Trạng thái `Failed` | Xem `FailureReason`, sau đó bấm `Retry` |
| Không cấp được | Kiểm tra điểm đã công bố và khóa chưa |
| Polygon transaction lỗi | Kiểm tra RPC, contract, issuer và số dư test MATIC |
| `NotFound` khi verify | Kiểm tra đúng `RecordId` và đúng Polygon Amoy |

### Lưu ý an toàn

- Chỉ dùng ví demo và private key testnet.
- Không dùng private key ví mainnet.
- Không nhập private key vào trình duyệt.
- Không commit private key vào Git.
- Có thể đổi lại `Blockchain:UseSimulation=true` để quay về chế độ mô phỏng.
