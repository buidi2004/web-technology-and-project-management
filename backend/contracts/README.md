# Smart contract `InternshipRegistry`

Contract lưu `recordId` (bytes32) và SHA-256 (`dataHash`) của chứng nhận thực tập trên Polygon Amoy (`chainId 80002`), không lưu PII. Phân quyền bằng OpenZeppelin 5.x `AccessControl`:

| Vai trò | Quyền |
| --- | --- |
| `DEFAULT_ADMIN_ROLE` | Ví admin: `grantRole/revokeRole(ISSUER_ROLE, ...)`, `setIssuer(addr, bool)` |
| `ISSUER_ROLE` | Ví ký của backend: `issue(recordId, dataHash)`, `revoke(recordId, replacedBy)` |
| Công khai | `verify(recordId, dataHash)` → `(exists, matched, revoked, issuedAt)`, `getRecord(recordId)`, `issuers(addr)` |

Deployer được cấp cả hai vai trò. Các hàm `setIssuer`, `issuers`, `owner`, `getRecord` được giữ để tương thích ABI với backend (`PolygonAmoyBlockchainGateway.cs`).

> File contract nằm tại `backend/contracts/InternshipRegistry.sol`. `hardhat.config.js` đặt `paths.sources = "."` và lọc bỏ `node_modules/`, `artifacts/`, `cache/` khi biên dịch.

## Cài đặt

Yêu cầu Node.js 18+ (đã kiểm thử với Node 24).

```bash
cd backend/contracts
npm install
npm run compile
```

## Chạy test

```bash
npm test            # = npx hardhat test
```

Test nằm ở `test/InternshipRegistry.test.js`: phân quyền, `issue`, `verify`, `revoke`, `setIssuer`, và kiểm tra ABI khớp với hằng `InternshipRegistryAbi.Json` trong backend.

## Deploy

Thử trên mạng Hardhat in-process (không cần khóa):

```bash
npm run deploy:local
```

Deploy lên Polygon Amoy (ví deployer cần POL testnet từ faucet):

```bash
export DEPLOYER_PRIVATE_KEY=0x...            # ví admin, KHÔNG commit
export AMOY_RPC_URL=https://rpc-amoy.polygon.technology   # tùy chọn, đây là mặc định
export SIGNER_ADDRESS=0x...                  # tùy chọn: ví ký của backend, sẽ được cấp ISSUER_ROLE
npm run deploy:amoy
```

Có thể đặt các biến này trong file `.env` riêng rồi `source .env` (file `.env` đã nằm trong `.gitignore`). Nếu bỏ qua `SIGNER_ADDRESS`, sau khi deploy ví admin gọi `grantRole(ISSUER_ROLE, signer)` hoặc `setIssuer(signer, true)`.

## Cấu hình backend

Script in ra đoạn JSON cần đưa vào `backend/src/Internship.Api/appsettings*.json`:

```json
{
  "Blockchain": {
    "UseSimulation": false,
    "RpcUrl": "https://rpc-amoy.polygon.technology",
    "ChainId": 80002,
    "ContractAddress": "0x<địa chỉ contract>"
  }
}
```

Khóa ký của backend (`Blockchain:PrivateKey`) phải là ví đã có `ISSUER_ROLE` và nên truyền qua biến môi trường (`Blockchain__PrivateKey`), không ghi vào repo.

## Demo miễn phí trên chuỗi EVM cục bộ

```bash
npm run node                 # terminal 1: chuỗi Hardhat tại http://127.0.0.1:8545 (chainId 31337)
npm run deploy:localnode     # terminal 2: deploy, in ra ContractAddress
```

Chạy backend bằng gateway thật (không mô phỏng). Dùng tài khoản #0 công khai của Hardhat, chỉ dành cho chuỗi cục bộ:

```bash
Blockchain__UseSimulation=false Blockchain__RpcUrl=http://127.0.0.1:8545 Blockchain__ChainId=31337 \
Blockchain__ContractAddress=<địa chỉ> Blockchain__PrivateKey=0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80 \
dotnet run --project ../src/Internship.Api
```

Nghiệm thu §15.9 và §16.4: `python3 ../tests/e2e/acceptance_tv1.py` (cần API ở cổng 5099; đổi bằng biến `BASE`).

## Polygon Amoy

```bash
npm run wallet:new      # tạo ví deployer, ghi vào .env (gitignore, quyền 600)
# Nạp POL testnet miễn phí: https://faucet.polygon.technology → chọn Amoy → dán địa chỉ ví
npm run balance:amoy    # kiểm tra số dư (deploy cần ~0,03 POL)
npm run deploy:amoy     # deploy, cấp ISSUER_ROLE cho SIGNER_ADDRESS, ghi Blockchain:* vào dotnet user-secrets
```

RPC mặc định là `https://polygon-amoy-bor-rpc.publicnode.com`; đổi bằng biến `AMOY_RPC_URL`. Đặt `WRITE_BACKEND_SECRETS=0` nếu không muốn script ghi user-secrets.
