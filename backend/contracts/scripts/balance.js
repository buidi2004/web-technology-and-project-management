/* eslint-disable no-console */
// Kiểm tra số dư ví deployer trên mạng đang chọn (mặc định dùng với --network amoy).
const hre = require("hardhat");

async function main() {
  const [deployer] = await hre.ethers.getSigners();
  if (!deployer) throw new Error("Chưa có DEPLOYER_PRIVATE_KEY (chạy npm run wallet:new).");
  const bal = await hre.ethers.provider.getBalance(deployer.address);
  const { chainId } = await hre.ethers.provider.getNetwork();
  console.log(`Mạng ${hre.network.name} (chainId ${chainId}) — ${deployer.address}: ${hre.ethers.formatEther(bal)} POL`);
  if (bal === 0n) console.log("Số dư bằng 0: cần nạp POL testnet tại https://faucet.polygon.technology trước khi deploy.");
}

main().catch((e) => {
  console.error(e.message ?? e);
  process.exitCode = 1;
});
