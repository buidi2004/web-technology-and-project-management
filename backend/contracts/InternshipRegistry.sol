// SPDX-License-Identifier: MIT
pragma solidity ^0.8.24;

import {AccessControl} from "@openzeppelin/contracts/access/AccessControl.sol";

/// @title InternshipRegistry
/// @notice Lưu bytes32 định danh và SHA-256 của chứng nhận thực tập, không lưu PII.
/// @dev Phân quyền bằng OpenZeppelin AccessControl:
///      - DEFAULT_ADMIN_ROLE: ví admin, cấp/thu hồi ISSUER_ROLE.
///      - ISSUER_ROLE: ví ký của backend, được phép issue/revoke.
///      Giữ nguyên các hàm legacy `setIssuer`, `issuers`, `owner`, `getRecord`
///      để tương thích ABI với backend C# (PolygonAmoyBlockchainGateway).
contract InternshipRegistry is AccessControl {
    bytes32 public constant ISSUER_ROLE = keccak256("ISSUER_ROLE");

    struct Record {
        bytes32 recordId;
        bytes32 dataHash;
        bool revoked;
        uint64 issuedAt;
        uint64 revokedAt;
        bytes32 replacedBy;
    }

    /// @notice Ví đã deploy contract (giữ lại cho tương thích ngược).
    address public immutable owner;

    mapping(bytes32 => Record) private records;

    event IssuerUpdated(address indexed issuer, bool active);
    event Issued(bytes32 indexed recordId, bytes32 indexed dataHash, uint64 issuedAt);
    event Revoked(bytes32 indexed recordId, bytes32 indexed replacedBy, uint64 revokedAt);

    constructor() {
        owner = msg.sender;
        _grantRole(DEFAULT_ADMIN_ROLE, msg.sender);
        _grantRole(ISSUER_ROLE, msg.sender);
    }

    /// @notice Legacy helper: cấp (active = true) hoặc thu hồi (active = false) ISSUER_ROLE.
    function setIssuer(address issuer, bool active) external onlyRole(DEFAULT_ADMIN_ROLE) {
        if (active) {
            _grantRole(ISSUER_ROLE, issuer);
        } else {
            _revokeRole(ISSUER_ROLE, issuer);
        }
        emit IssuerUpdated(issuer, active);
    }

    /// @notice Legacy helper: kiểm tra một địa chỉ có ISSUER_ROLE hay không.
    function issuers(address account) external view returns (bool) {
        return hasRole(ISSUER_ROLE, account);
    }

    function issue(bytes32 recordId, bytes32 dataHash) external onlyRole(ISSUER_ROLE) {
        require(recordId != bytes32(0), "empty record id");
        require(dataHash != bytes32(0), "empty hash");
        require(records[recordId].issuedAt == 0, "record exists");

        uint64 nowTs = uint64(block.timestamp);
        records[recordId] = Record({
            recordId: recordId,
            dataHash: dataHash,
            revoked: false,
            issuedAt: nowTs,
            revokedAt: 0,
            replacedBy: bytes32(0)
        });
        emit Issued(recordId, dataHash, nowTs);
    }

    function revoke(bytes32 recordId, bytes32 replacedBy) external onlyRole(ISSUER_ROLE) {
        Record storage record = records[recordId];
        require(record.issuedAt != 0, "record not found");
        require(!record.revoked, "already revoked");

        uint64 nowTs = uint64(block.timestamp);
        record.revoked = true;
        record.revokedAt = nowTs;
        record.replacedBy = replacedBy;
        emit Revoked(recordId, replacedBy, nowTs);
    }

    /// @notice Xác minh công khai: bản ghi có tồn tại, hash có khớp, đã bị thu hồi chưa.
    function verify(bytes32 recordId, bytes32 dataHash)
        external
        view
        returns (bool exists, bool matched, bool revoked, uint64 issuedAt)
    {
        Record storage record = records[recordId];
        exists = record.issuedAt != 0;
        matched = exists && record.dataHash == dataHash;
        revoked = record.revoked;
        issuedAt = record.issuedAt;
    }

    function getRecord(bytes32 recordId)
        external
        view
        returns (bytes32, bytes32, bool, uint64, uint64, bytes32)
    {
        Record memory record = records[recordId];
        return (
            record.recordId,
            record.dataHash,
            record.revoked,
            record.issuedAt,
            record.revokedAt,
            record.replacedBy
        );
    }
}
