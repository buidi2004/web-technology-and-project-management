/* eslint-disable no-console */
// Deploy InternshipRegistry.
//   npm run deploy:local                       # mạng hardhat in-process
//   DEPLOYER_PRIVATE_KEY=0x... SIGNER_ADDRESS=0x... npm run deploy:amoy
const hre = require("hardhat");

async function main() {
  const { ethers, network } = hre;
  const [deployer] = await ethers.getSigners();
  if (!deployer) {
    throw new Error(
      `Không có tài khoản deployer cho mạng "${network.name}". Hãy đặt biến môi trường DEPLOYER_PRIVATE_KEY.`
    );
  }

  const { chainId } = await ethers.provider.getNetwork();
  const balance = await ethers.provider.getBalance(deployer.address);
  console.log(`Network     : ${network.name} (chainId ${chainId})`);
  console.log(`Deployer    : ${deployer.address}`);
  console.log(`Balance     : ${ethers.formatEther(balance)} ETH/POL`);

  const Registry = await ethers.getContractFactory("InternshipRegistry");
  // Trên Polygon Amoy, phí nền đôi lúc vượt ước lượng mặc định của ethers → nâng đệm phí để không kẹt mempool.
  let overrides = {};
  if (network.name === "amoy") {
    const fee = await ethers.provider.getFeeData();
    const minTip = ethers.parseUnits("35", "gwei");
    const tip = fee.maxPriorityFeePerGas && fee.maxPriorityFeePerGas > minTip ? (fee.maxPriorityFeePerGas * 13n) / 10n : minTip;
    const base = fee.gasPrice ? (fee.gasPrice * 15n) / 10n : ethers.parseUnits("80", "gwei");
    const maxFee = base > tip * 2n ? base : tip * 2n;
    const nonce = await ethers.provider.getTransactionCount(deployer.address, "latest");
    overrides = { maxPriorityFeePerGas: tip, maxFeePerGas: maxFee, nonce };
  }
  const registry = await Registry.deploy(overrides);
  const deployTx = registry.deploymentTransaction();
  console.log(`Deploy tx   : ${deployTx ? deployTx.hash : "(n/a)"}`);
  await registry.waitForDeployment();
  const address = await registry.getAddress();
  console.log(`Contract    : ${address}`);

  const ISSUER_ROLE = await registry.ISSUER_ROLE();
  const signerAddress = (process.env.SIGNER_ADDRESS || "").trim();
  if (signerAddress) {
    if (!ethers.isAddress(signerAddress)) {
      throw new Error(`SIGNER_ADDRESS không hợp lệ: ${signerAddress}`);
    }
    if (await registry.hasRole(ISSUER_ROLE, signerAddress)) {
      console.log(`ISSUER_ROLE : ${signerAddress} đã có quyền, bỏ qua.`);
    } else {
      const tx = await registry.grantRole(ISSUER_ROLE, signerAddress);
      await tx.wait();
      console.log(`ISSUER_ROLE : đã cấp cho ${signerAddress} (tx ${tx.hash})`);
    }
  } else {
    console.log("ISSUER_ROLE : chỉ deployer (đặt SIGNER_ADDRESS để cấp thêm cho ví ký backend).");
  }

  const blockchain = {
    UseSimulation: false,
    ...(network.config.url ? { RpcUrl: network.config.url } : {}),
    ChainId: Number(chainId),
    ContractAddress: address,
  };
  const snippet = { Blockchain: blockchain };
  console.log("\nThêm vào backend appsettings (hoặc biến môi trường Blockchain__ContractAddress):");
  console.log(JSON.stringify(snippet, null, 2));

  // Mạng thật (Amoy): ghi cấu hình + khóa ký vào `dotnet user-secrets` của Internship.Api (không nằm trong repo).
  if (network.name === "amoy" && process.env.WRITE_BACKEND_SECRETS !== "0") {
    writeBackendSecrets({
      "Blockchain:UseSimulation": "false",
      "Blockchain:RpcUrl": network.config.url,
      "Blockchain:ChainId": String(chainId),
      "Blockchain:ContractAddress": address,
      "Blockchain:PrivateKey": process.env.BACKEND_SIGNER_PRIVATE_KEY || process.env.DEPLOYER_PRIVATE_KEY,
    });
  }
}

function writeBackendSecrets(values) {
  const { execFileSync } = require("child_process");
  const path = require("path");
  const project = path.join(__dirname, "..", "..", "src", "Internship.Api");
  for (const [key, value] of Object.entries(values)) {
    if (!value) continue;
    execFileSync("dotnet", ["user-secrets", "set", key, value, "--project", project], { stdio: "ignore" });
  }
  console.log(`\nĐã ghi ${Object.keys(values).join(", ")} vào dotnet user-secrets của Internship.Api.`);
  console.log("Chạy backend ở môi trường Development là dùng contract trên Amoy (xóa: dotnet user-secrets clear).");
}

main().catch((error) => {
  console.error(error);
  process.exitCode = 1;
});
