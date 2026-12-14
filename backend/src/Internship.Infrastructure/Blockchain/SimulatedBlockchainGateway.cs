using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Internship.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Internship.Infrastructure.Blockchain;

/// <summary>
/// Sổ cái mô phỏng contract InternshipRegistry (issue/revoke/verify) lưu bền vào file JSON, dùng cho dev/demo.
/// Production: thay bằng cài đặt Nethereum gọi Polygon Amoy, khóa ký nằm trong KMS/HSM (BR-21).
/// </summary>
public sealed class SimulatedBlockchainGateway(IConfiguration config) : IBlockchainGateway
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private sealed class Entry { public string DataHash { get; set; } = ""; public bool Revoked { get; set; } public DateTime IssuedAt { get; set; } public DateTime? RevokedAt { get; set; } public string? ReplacedBy { get; set; } }

    public string ContractAddress => config["Blockchain:ContractAddress"] ?? "0x5eed00000000000000000000000000000000c0de";
    public int ChainId => int.TryParse(config["Blockchain:ChainId"], out var c) ? c : 80002;
    public string IssuerAddress => config["Blockchain:IssuerAddress"] ?? string.Empty;

    public Task SetIssuerAsync(string walletAddress, bool active, CancellationToken ct = default) => Task.CompletedTask;
    private string FilePath => Path.GetFullPath(config["Blockchain:LedgerFile"] ?? "App_Data/chain-ledger.json");

    private async Task<Dictionary<string, Entry>> LoadAsync(CancellationToken ct)
    {
        if (!File.Exists(FilePath)) return [];
        await using var fs = File.OpenRead(FilePath);
        return await JsonSerializer.DeserializeAsync<Dictionary<string, Entry>>(fs, cancellationToken: ct) ?? [];
    }

    private async Task SaveAsync(Dictionary<string, Entry> d, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        await File.WriteAllTextAsync(FilePath, JsonSerializer.Serialize(d), ct);
    }

    private static string Tx(string a, string b) => "0x" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{a}|{b}|{Guid.NewGuid()}"))).ToLowerInvariant();

    public async Task<string> IssueAsync(string recordIdHex, string dataHashHex, CancellationToken ct = default)
    {
        await Gate.WaitAsync(ct);
        try
        {
            var d = await LoadAsync(ct);
            if (d.TryGetValue(recordIdHex, out var existing))
            {
                if (!string.Equals(existing.DataHash, dataHashHex, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("recordId đã tồn tại với mã băm khác");
                return Tx(recordIdHex, dataHashHex);
            }
            d[recordIdHex] = new Entry { DataHash = dataHashHex, IssuedAt = DateTime.UtcNow };
            await SaveAsync(d, ct);
            return Tx(recordIdHex, dataHashHex);
        }
        finally { Gate.Release(); }
    }

    public async Task<string> RevokeAsync(string recordIdHex, string? replacedBy, CancellationToken ct = default)
    {
        await Gate.WaitAsync(ct);
        try
        {
            var d = await LoadAsync(ct);
            if (!d.TryGetValue(recordIdHex, out var e)) throw new InvalidOperationException("Không tìm thấy bản ghi trên chuỗi");
            e.Revoked = true; e.RevokedAt = DateTime.UtcNow; e.ReplacedBy = replacedBy;
            await SaveAsync(d, ct);
            return Tx(recordIdHex, "revoke");
        }
        finally { Gate.Release(); }
    }

    public async Task<ChainRecord> GetAsync(string recordIdHex, CancellationToken ct = default)
    {
        await Gate.WaitAsync(ct);
        try
        {
            var d = await LoadAsync(ct);
            return d.TryGetValue(recordIdHex, out var e)
                ? new ChainRecord(true, e.DataHash, e.Revoked, e.IssuedAt, e.RevokedAt)
                : new ChainRecord(false, "", false, null, null);
        }
        finally { Gate.Release(); }
    }
}
