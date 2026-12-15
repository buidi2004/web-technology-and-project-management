/* eslint-disable no-console */
// Tạo ví deployer mới cho Polygon Amoy và ghi vào backend/contracts/.env (đã gitignore).
// Không ghi đè nếu .env đã có DEPLOYER_PRIVATE_KEY.
const fs = require("fs");
const path = require("path");
const { Wallet } = require("ethers");

const envFile = path.join(__dirname, "..", ".env");
const current = fs.existsSync(envFile) ? fs.readFileSync(envFile, "utf8") : "";
const existing = /^DEPLOYER_PRIVATE_KEY=(0x[0-9a-fA-F]{64})/m.exec(current);
if (existing) {
  console.log(`Đã có ví deployer: ${new Wallet(existing[1]).address} (giữ nguyên ${envFile})`);
  process.exit(0);
}

const w = Wallet.createRandom();
const lines = [
  "# Ví deployer Polygon Amoy (testnet) — KHÔNG commit, KHÔNG dùng cho mainnet.",
  `DEPLOYER_PRIVATE_KEY=${w.privateKey}`,
  `DEPLOYER_ADDRESS=${w.address}`,
  `SIGNER_ADDRESS=${w.address}`,
  "AMOY_RPC_URL=https://rpc-amoy.polygon.technology",
  "",
];
fs.writeFileSync(envFile, current + lines.join("\n"), { mode: 0o600 });
console.log(`Đã tạo ví: ${w.address}`);
console.log(`Đã ghi khóa vào ${envFile} (quyền 600).`);
console.log("Nạp POL testnet miễn phí tại https://faucet.polygon.technology (chọn Amoy) rồi chạy: npm run deploy:amoy");
