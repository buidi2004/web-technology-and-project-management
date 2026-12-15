require("@nomicfoundation/hardhat-toolbox");
const path = require("path");
const { subtask } = require("hardhat/config");
const { TASK_COMPILE_SOLIDITY_GET_SOURCE_PATHS } = require("hardhat/builtin-tasks/task-names");
const fs = require("fs");

// Nạp backend/contracts/.env (đã gitignore) nếu có: DEPLOYER_PRIVATE_KEY, SIGNER_ADDRESS, AMOY_RPC_URL.
const ENV_FILE = path.join(__dirname, ".env");
if (fs.existsSync(ENV_FILE)) process.loadEnvFile(ENV_FILE);

// paths.sources = "." để giữ contract tại backend/contracts/InternshipRegistry.sol
// (đường dẫn trong tài liệu BA). Hardhat 2 quét đệ quy cả node_modules/ nên ta lọc
// chỉ lấy các file .sol nằm ngoài node_modules/, artifacts/, cache/.
const EXCLUDED_DIRS = ["node_modules", "artifacts", "cache", "coverage", "typechain-types"];
subtask(TASK_COMPILE_SOLIDITY_GET_SOURCE_PATHS).setAction(async (_args, hre, runSuper) => {
  const all = await runSuper();
  return all.filter((file) => {
    const rel = path.relative(hre.config.paths.sources, file);
    return !EXCLUDED_DIRS.includes(rel.split(path.sep)[0]);
  });
});

const AMOY_RPC_URL = process.env.AMOY_RPC_URL || "https://polygon-amoy-bor-rpc.publicnode.com";
const DEPLOYER_PRIVATE_KEY = process.env.DEPLOYER_PRIVATE_KEY;

/** @type import('hardhat/config').HardhatUserConfig */
module.exports = {
  solidity: {
    version: "0.8.24",
    settings: {
      optimizer: { enabled: true, runs: 200 },
    },
  },
  paths: {
    // Giữ contract tại backend/contracts/InternshipRegistry.sol (đường dẫn trong tài liệu BA).
    sources: ".",
    tests: "./test",
    cache: "./cache",
    artifacts: "./artifacts",
  },
  networks: {
    hardhat: {},
    // Chuỗi EVM cục bộ miễn phí cho demo: `npm run node` rồi `npm run deploy:localnode`.
    localnode: {
      url: process.env.LOCAL_RPC_URL || "http://127.0.0.1:8545",
      chainId: 31337,
    },
    amoy: {
      url: AMOY_RPC_URL,
      chainId: 80002,
      accounts: DEPLOYER_PRIVATE_KEY ? [DEPLOYER_PRIVATE_KEY] : [],
    },
  },
};
