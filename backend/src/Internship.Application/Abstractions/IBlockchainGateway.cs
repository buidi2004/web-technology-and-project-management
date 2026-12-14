namespace Internship.Application.Abstractions;

public sealed record ChainRecord(bool Exists, string DataHashHex, bool Revoked, DateTime? IssuedAtUtc, DateTime? RevokedAtUtc);

/// <summary>Cổng giao tiếp smart contract InternshipRegistry (issue / revoke / verify).</summary>
public interface IBlockchainGateway
{
    string ContractAddress { get; }
    int ChainId { get; }
    string IssuerAddress { get; }
    Task SetIssuerAsync(string walletAddress, bool active, CancellationToken ct = default);
    Task<string> IssueAsync(string recordIdHex, string dataHashHex, CancellationToken ct = default);
    Task<string> RevokeAsync(string recordIdHex, string? replacedByRecordIdHex, CancellationToken ct = default);
    Task<ChainRecord> GetAsync(string recordIdHex, CancellationToken ct = default);
}
