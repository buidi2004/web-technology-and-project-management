// SPDX-License-Identifier: MIT
pragma solidity ^0.8.24;

/// @title InternshipRegistry
/// @notice Lưu bytes32 định danh và SHA-256 của chứng nhận, không lưu PII.
contract InternshipRegistry {
    address public owner;

    struct Record {
        bytes32 recordId;
        bytes32 dataHash;
        bool revoked;
        uint64 issuedAt;
        uint64 revokedAt;
        bytes32 replacedBy;
    }

    mapping(bytes32 => Record) private records;
    mapping(address => bool) public issuers;

    event IssuerUpdated(address indexed issuer, bool active);
    event Issued(bytes32 indexed recordId, bytes32 indexed dataHash, uint64 issuedAt);
    event Revoked(bytes32 indexed recordId, bytes32 indexed replacedBy, uint64 revokedAt);

    modifier onlyOwner() {
        require(msg.sender == owner, "not owner");
        _;
    }

    modifier onlyIssuer() {
        require(issuers[msg.sender], "not issuer");
        _;
    }

    constructor() {
        owner = msg.sender;
        issuers[msg.sender] = true;
    }

    function setIssuer(address issuer, bool active) external onlyOwner {
        issuers[issuer] = active;
        emit IssuerUpdated(issuer, active);
    }

    function issue(bytes32 recordId, bytes32 dataHash) external onlyIssuer {
        require(recordId != bytes32(0), "empty record id");
        require(dataHash != bytes32(0), "empty hash");
        require(records[recordId].issuedAt == 0, "record exists");

        records[recordId] = Record({
            recordId: recordId,
            dataHash: dataHash,
            revoked: false,
            issuedAt: uint64(block.timestamp),
            revokedAt: 0,
            replacedBy: bytes32(0)
        });
        emit Issued(recordId, dataHash, uint64(block.timestamp));
    }

    function revoke(bytes32 recordId, bytes32 replacedBy) external onlyIssuer {
        Record storage record = records[recordId];
        require(record.issuedAt != 0, "record not found");
        require(!record.revoked, "already revoked");

        record.revoked = true;
        record.revokedAt = uint64(block.timestamp);
        record.replacedBy = replacedBy;
        emit Revoked(recordId, replacedBy, uint64(block.timestamp));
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
