const fs = require("fs");
const path = require("path");
const { expect } = require("chai");
const { ethers } = require("hardhat");
const { loadFixture, time } = require("@nomicfoundation/hardhat-toolbox/network-helpers");
const { anyValue } = require("@nomicfoundation/hardhat-chai-matchers/withArgs");

const ZERO = ethers.ZeroHash;
const id = (s) => ethers.id(s); // keccak256 -> bytes32
const sha = (s) => ethers.sha256(ethers.toUtf8Bytes(s)); // SHA-256 -> bytes32

describe("InternshipRegistry", function () {
  async function deployFixture() {
    const [admin, signer, stranger, other] = await ethers.getSigners();
    const Registry = await ethers.getContractFactory("InternshipRegistry");
    const registry = await Registry.deploy();
    await registry.waitForDeployment();
    const ISSUER_ROLE = await registry.ISSUER_ROLE();
    const DEFAULT_ADMIN_ROLE = await registry.DEFAULT_ADMIN_ROLE();
    return { registry, admin, signer, stranger, other, ISSUER_ROLE, DEFAULT_ADMIN_ROLE };
  }

  async function issuedFixture() {
    const ctx = await deployFixture();
    const recordId = id("CERT-2026-0001");
    const dataHash = sha("certificate-pdf-bytes");
    const tx = await ctx.registry.issue(recordId, dataHash);
    const receipt = await tx.wait();
    const block = await ethers.provider.getBlock(receipt.blockNumber);
    return { ...ctx, recordId, dataHash, issuedAt: BigInt(block.timestamp) };
  }

  describe("Deploy & roles", function () {
    it("ISSUER_ROLE = keccak256('ISSUER_ROLE')", async function () {
      const { ISSUER_ROLE } = await loadFixture(deployFixture);
      expect(ISSUER_ROLE).to.equal(ethers.id("ISSUER_ROLE"));
    });

    it("grants DEFAULT_ADMIN_ROLE and ISSUER_ROLE to deployer", async function () {
      const { registry, admin, ISSUER_ROLE, DEFAULT_ADMIN_ROLE } = await loadFixture(deployFixture);
      expect(await registry.hasRole(DEFAULT_ADMIN_ROLE, admin.address)).to.equal(true);
      expect(await registry.hasRole(ISSUER_ROLE, admin.address)).to.equal(true);
      expect(await registry.owner()).to.equal(admin.address);
    });

    it("other accounts have no roles", async function () {
      const { registry, stranger, ISSUER_ROLE, DEFAULT_ADMIN_ROLE } = await loadFixture(deployFixture);
      expect(await registry.hasRole(DEFAULT_ADMIN_ROLE, stranger.address)).to.equal(false);
      expect(await registry.hasRole(ISSUER_ROLE, stranger.address)).to.equal(false);
      expect(await registry.issuers(stranger.address)).to.equal(false);
    });

    it("admin can grantRole(ISSUER_ROLE) directly (BA flow)", async function () {
      const { registry, signer, ISSUER_ROLE } = await loadFixture(deployFixture);
      await expect(registry.grantRole(ISSUER_ROLE, signer.address))
        .to.emit(registry, "RoleGranted")
        .withArgs(ISSUER_ROLE, signer.address, anyValue);
      expect(await registry.issuers(signer.address)).to.equal(true);
      await expect(registry.connect(signer).issue(id("R-1"), sha("x"))).to.emit(registry, "Issued");
    });
  });

  describe("issue", function () {
    it("stores record and emits Issued", async function () {
      const { registry } = await loadFixture(deployFixture);
      const recordId = id("CERT-1");
      const dataHash = sha("payload-1");
      const tx = registry.issue(recordId, dataHash);
      await expect(tx).to.emit(registry, "Issued").withArgs(recordId, dataHash, anyValue);

      const ts = BigInt(await time.latest());
      const rec = await registry.getRecord(recordId);
      expect(rec[0]).to.equal(recordId);
      expect(rec[1]).to.equal(dataHash);
      expect(rec[2]).to.equal(false);
      expect(rec[3]).to.equal(ts);
      expect(rec[4]).to.equal(0n);
      expect(rec[5]).to.equal(ZERO);
    });

    it("emits Issued with block timestamp", async function () {
      const { registry } = await loadFixture(deployFixture);
      const next = (await time.latest()) + 100;
      await time.setNextBlockTimestamp(next);
      await expect(registry.issue(id("CERT-TS"), sha("ts")))
        .to.emit(registry, "Issued")
        .withArgs(id("CERT-TS"), sha("ts"), next);
    });

    it("reverts for non-issuer with AccessControlUnauthorizedAccount", async function () {
      const { registry, stranger, ISSUER_ROLE } = await loadFixture(deployFixture);
      await expect(registry.connect(stranger).issue(id("CERT-X"), sha("x")))
        .to.be.revertedWithCustomError(registry, "AccessControlUnauthorizedAccount")
        .withArgs(stranger.address, ISSUER_ROLE);
    });

    it("reverts for zero recordId", async function () {
      const { registry } = await loadFixture(deployFixture);
      await expect(registry.issue(ZERO, sha("x"))).to.be.revertedWith("empty record id");
    });

    it("reverts for zero dataHash", async function () {
      const { registry } = await loadFixture(deployFixture);
      await expect(registry.issue(id("CERT-X"), ZERO)).to.be.revertedWith("empty hash");
    });

    it("reverts for duplicate recordId", async function () {
      const { registry, recordId } = await loadFixture(issuedFixture);
      await expect(registry.issue(recordId, sha("another"))).to.be.revertedWith("record exists");
    });

    it("reverts re-issue of a revoked recordId", async function () {
      const { registry, recordId, dataHash } = await loadFixture(issuedFixture);
      await registry.revoke(recordId, ZERO);
      await expect(registry.issue(recordId, dataHash)).to.be.revertedWith("record exists");
    });
  });

  describe("verify", function () {
    it("matching hash -> exists, matched, not revoked, issuedAt", async function () {
      const { registry, recordId, dataHash, issuedAt } = await loadFixture(issuedFixture);
      const [exists, matched, revoked, ts] = await registry.verify(recordId, dataHash);
      expect(exists).to.equal(true);
      expect(matched).to.equal(true);
      expect(revoked).to.equal(false);
      expect(ts).to.equal(issuedAt);
    });

    it("mismatching hash -> exists but not matched", async function () {
      const { registry, recordId, issuedAt } = await loadFixture(issuedFixture);
      const [exists, matched, revoked, ts] = await registry.verify(recordId, sha("tampered"));
      expect(exists).to.equal(true);
      expect(matched).to.equal(false);
      expect(revoked).to.equal(false);
      expect(ts).to.equal(issuedAt);
    });

    it("unknown id -> all false / zero", async function () {
      const { registry } = await loadFixture(issuedFixture);
      const [exists, matched, revoked, ts] = await registry.verify(id("UNKNOWN"), sha("x"));
      expect(exists).to.equal(false);
      expect(matched).to.equal(false);
      expect(revoked).to.equal(false);
      expect(ts).to.equal(0n);
    });

    it("unknown id with zero hash is not matched", async function () {
      const { registry } = await loadFixture(deployFixture);
      const [exists, matched] = await registry.verify(id("UNKNOWN"), ZERO);
      expect(exists).to.equal(false);
      expect(matched).to.equal(false);
    });

    it("revoked record -> exists, matched, revoked", async function () {
      const { registry, recordId, dataHash, issuedAt } = await loadFixture(issuedFixture);
      await registry.revoke(recordId, id("CERT-2026-0002"));
      const [exists, matched, revoked, ts] = await registry.verify(recordId, dataHash);
      expect(exists).to.equal(true);
      expect(matched).to.equal(true);
      expect(revoked).to.equal(true);
      expect(ts).to.equal(issuedAt);
    });

    it("is callable by anyone (public view)", async function () {
      const { registry, stranger, recordId, dataHash } = await loadFixture(issuedFixture);
      const [exists, matched] = await registry.connect(stranger).verify(recordId, dataHash);
      expect(exists && matched).to.equal(true);
    });
  });

  describe("revoke", function () {
    it("revokes, emits Revoked and stores replacedBy/revokedAt", async function () {
      const { registry, recordId, dataHash, issuedAt } = await loadFixture(issuedFixture);
      const replacedBy = id("CERT-2026-0002");
      const next = (await time.latest()) + 60;
      await time.setNextBlockTimestamp(next);
      await expect(registry.revoke(recordId, replacedBy))
        .to.emit(registry, "Revoked")
        .withArgs(recordId, replacedBy, next);

      const rec = await registry.getRecord(recordId);
      expect(rec[0]).to.equal(recordId);
      expect(rec[1]).to.equal(dataHash);
      expect(rec[2]).to.equal(true);
      expect(rec[3]).to.equal(issuedAt);
      expect(rec[4]).to.equal(BigInt(next));
      expect(rec[5]).to.equal(replacedBy);
    });

    it("allows revoke without replacement (replacedBy = 0)", async function () {
      const { registry, recordId } = await loadFixture(issuedFixture);
      await expect(registry.revoke(recordId, ZERO))
        .to.emit(registry, "Revoked")
        .withArgs(recordId, ZERO, anyValue);
      expect((await registry.getRecord(recordId))[5]).to.equal(ZERO);
    });

    it("supports revoke & reissue flow", async function () {
      const { registry, recordId } = await loadFixture(issuedFixture);
      const newId = id("CERT-2026-0002");
      const newHash = sha("certificate-v2");
      await registry.issue(newId, newHash);
      await registry.revoke(recordId, newId);
      expect((await registry.getRecord(recordId))[5]).to.equal(newId);
      const [exists, matched, revoked] = await registry.verify(newId, newHash);
      expect([exists, matched, revoked]).to.deep.equal([true, true, false]);
    });

    it("reverts for missing record", async function () {
      const { registry } = await loadFixture(deployFixture);
      await expect(registry.revoke(id("MISSING"), ZERO)).to.be.revertedWith("record not found");
    });

    it("reverts when already revoked", async function () {
      const { registry, recordId } = await loadFixture(issuedFixture);
      await registry.revoke(recordId, ZERO);
      await expect(registry.revoke(recordId, ZERO)).to.be.revertedWith("already revoked");
    });

    it("reverts for non-issuer with AccessControlUnauthorizedAccount", async function () {
      const { registry, stranger, recordId, ISSUER_ROLE } = await loadFixture(issuedFixture);
      await expect(registry.connect(stranger).revoke(recordId, ZERO))
        .to.be.revertedWithCustomError(registry, "AccessControlUnauthorizedAccount")
        .withArgs(stranger.address, ISSUER_ROLE);
    });
  });

  describe("setIssuer (legacy) & issuers(addr)", function () {
    it("admin grants issuer: emits IssuerUpdated + RoleGranted, issuer can issue", async function () {
      const { registry, admin, signer, ISSUER_ROLE } = await loadFixture(deployFixture);
      await expect(registry.setIssuer(signer.address, true))
        .to.emit(registry, "IssuerUpdated")
        .withArgs(signer.address, true)
        .and.to.emit(registry, "RoleGranted")
        .withArgs(ISSUER_ROLE, signer.address, admin.address);
      expect(await registry.issuers(signer.address)).to.equal(true);
      expect(await registry.hasRole(ISSUER_ROLE, signer.address)).to.equal(true);
      await expect(registry.connect(signer).issue(id("BY-SIGNER"), sha("s"))).to.emit(registry, "Issued");
    });

    it("admin revokes issuer: emits IssuerUpdated + RoleRevoked, issuer can no longer issue", async function () {
      const { registry, admin, signer, ISSUER_ROLE } = await loadFixture(deployFixture);
      await registry.setIssuer(signer.address, true);
      await expect(registry.setIssuer(signer.address, false))
        .to.emit(registry, "IssuerUpdated")
        .withArgs(signer.address, false)
        .and.to.emit(registry, "RoleRevoked")
        .withArgs(ISSUER_ROLE, signer.address, admin.address);
      expect(await registry.issuers(signer.address)).to.equal(false);
      await expect(registry.connect(signer).issue(id("BY-SIGNER"), sha("s")))
        .to.be.revertedWithCustomError(registry, "AccessControlUnauthorizedAccount")
        .withArgs(signer.address, ISSUER_ROLE);
    });

    it("setIssuer is idempotent (still emits IssuerUpdated)", async function () {
      const { registry, signer } = await loadFixture(deployFixture);
      await registry.setIssuer(signer.address, true);
      await expect(registry.setIssuer(signer.address, true))
        .to.emit(registry, "IssuerUpdated")
        .withArgs(signer.address, true);
      expect(await registry.issuers(signer.address)).to.equal(true);
    });

    it("reverts setIssuer for non-admin (even an issuer)", async function () {
      const { registry, signer, stranger, DEFAULT_ADMIN_ROLE } = await loadFixture(deployFixture);
      await expect(registry.connect(stranger).setIssuer(stranger.address, true))
        .to.be.revertedWithCustomError(registry, "AccessControlUnauthorizedAccount")
        .withArgs(stranger.address, DEFAULT_ADMIN_ROLE);

      await registry.setIssuer(signer.address, true);
      await expect(registry.connect(signer).setIssuer(stranger.address, true))
        .to.be.revertedWithCustomError(registry, "AccessControlUnauthorizedAccount")
        .withArgs(signer.address, DEFAULT_ADMIN_ROLE);
    });

    it("issuers(addr) reflects grantRole/revokeRole done via AccessControl", async function () {
      const { registry, other, ISSUER_ROLE } = await loadFixture(deployFixture);
      expect(await registry.issuers(other.address)).to.equal(false);
      await registry.grantRole(ISSUER_ROLE, other.address);
      expect(await registry.issuers(other.address)).to.equal(true);
      await registry.revokeRole(ISSUER_ROLE, other.address);
      expect(await registry.issuers(other.address)).to.equal(false);
    });
  });

  describe("Backend ABI compatibility", function () {
    it("legacy function signatures are unchanged", async function () {
      const { registry } = await loadFixture(deployFixture);
      const iface = registry.interface;
      expect(iface.getFunction("setIssuer").format("sighash")).to.equal("setIssuer(address,bool)");
      expect(iface.getFunction("issue").format("sighash")).to.equal("issue(bytes32,bytes32)");
      expect(iface.getFunction("revoke").format("sighash")).to.equal("revoke(bytes32,bytes32)");
      expect(iface.getFunction("getRecord").format("sighash")).to.equal("getRecord(bytes32)");
      expect(iface.getFunction("verify").format("sighash")).to.equal("verify(bytes32,bytes32)");
      expect(iface.getFunction("issuers").format("sighash")).to.equal("issuers(address)");
    });

    it("getRecord returns (bytes32,bytes32,bool,uint64,uint64,bytes32)", async function () {
      const { registry } = await loadFixture(deployFixture);
      const outputs = registry.interface.getFunction("getRecord").outputs.map((o) => o.type);
      expect(outputs).to.deep.equal(["bytes32", "bytes32", "bool", "uint64", "uint64", "bytes32"]);
    });

    it("verify returns (bool exists, bool matched, bool revoked, uint64 issuedAt)", async function () {
      const { registry } = await loadFixture(deployFixture);
      const outputs = registry.interface
        .getFunction("verify")
        .outputs.map((o) => `${o.type} ${o.name}`);
      expect(outputs).to.deep.equal(["bool exists", "bool matched", "bool revoked", "uint64 issuedAt"]);
    });

    it("getRecord of unknown id returns zero tuple", async function () {
      const { registry } = await loadFixture(deployFixture);
      const rec = await registry.getRecord(id("UNKNOWN"));
      expect([...rec]).to.deep.equal([ZERO, ZERO, false, 0n, 0n, ZERO]);
    });

    it("events keep legacy signatures", async function () {
      const { registry } = await loadFixture(deployFixture);
      const iface = registry.interface;
      expect(iface.getEvent("Issued").format("sighash")).to.equal("Issued(bytes32,bytes32,uint64)");
      expect(iface.getEvent("Revoked").format("sighash")).to.equal("Revoked(bytes32,bytes32,uint64)");
      expect(iface.getEvent("IssuerUpdated").format("sighash")).to.equal("IssuerUpdated(address,bool)");
    });

    it("ABI embedded in backend C# gateway matches compiled contract", async function () {
      const csPath = path.resolve(
        __dirname,
        "../../src/Internship.Infrastructure/Blockchain/PolygonAmoyBlockchainGateway.cs"
      );
      if (!fs.existsSync(csPath)) this.skip();
      const source = fs.readFileSync(csPath, "utf8");
      const match = source.match(/class InternshipRegistryAbi[\s\S]*?"""([\s\S]*?)"""/);
      expect(match, "InternshipRegistryAbi.Json not found").to.not.equal(null);
      const backendAbi = JSON.parse(match[1]);
      const { registry } = await loadFixture(deployFixture);
      for (const entry of backendAbi) {
        const backendFn = new ethers.Interface([entry]).getFunction(entry.name);
        const contractFn = registry.interface.getFunction(entry.name);
        expect(contractFn, `missing ${entry.name}`).to.not.equal(null);
        // So khớp selector, kiểu output và stateMutability (tên output không ảnh hưởng ABI encoding).
        expect(contractFn.selector).to.equal(backendFn.selector);
        expect(contractFn.outputs.map((o) => o.type)).to.deep.equal(backendFn.outputs.map((o) => o.type));
        expect(contractFn.stateMutability).to.equal(backendFn.stateMutability);
      }
    });
  });
});
