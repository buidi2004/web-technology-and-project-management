using System.Numerics;
using Internship.Application.Abstractions;
using Microsoft.Extensions.Configuration;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;
using Nethereum.Contracts.CQS;
using Nethereum.Web3;
using Nethereum.Web3.Accounts;

namespace Internship.Infrastructure.Blockchain;

/// <summary>Gateway EVM thật cho InternshipRegistry trên Polygon Amoy.</summary>
public sealed class PolygonAmoyBlockchainGateway : IBlockchainGateway
{
    private readonly Web3 _web3;
    private readonly string _accountAddress;
    private readonly BigInteger _gasLimit;
    private readonly string _contractAddress;
    private readonly int _chainId;
    private readonly string _abi;

    public PolygonAmoyBlockchainGateway(IConfiguration configuration)
    {
        var rpcUrl = Required(configuration, "Blockchain:RpcUrl");
        var privateKey = Required(configuration, "Blockchain:PrivateKey");
        _contractAddress = Required(configuration, "Blockchain:ContractAddress");
        _chainId = configuration.GetValue("Blockchain:ChainId", 80002);
        _gasLimit = new BigInteger(configuration.GetValue("Blockchain:GasLimit", 250000L));
        _abi = InternshipRegistryAbi.Json;

        var account = new Account(privateKey, _chainId);
        _accountAddress = account.Address;
        _web3 = new Web3(account, rpcUrl);
    }

    public string ContractAddress => _contractAddress;
    public int ChainId => _chainId;
    public string IssuerAddress => _accountAddress;

    public async Task SetIssuerAsync(string walletAddress, bool active, CancellationToken ct = default)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(walletAddress, "^0x[0-9a-fA-F]{40}$"))
            throw new ArgumentException("Địa chỉ ví không hợp lệ", nameof(walletAddress));
        var function = Contract().GetFunction("setIssuer");
        var receipt = await function.SendTransactionAndWaitForReceiptAsync(_accountAddress, Gas, null, ct, walletAddress, active);
        EnsureSuccess(receipt, "setIssuer");
    }

    public async Task<string> IssueAsync(string recordIdHex, string dataHashHex, CancellationToken ct = default)
    {
        var function = Contract().GetFunction("issue");
        var receipt = await function.SendTransactionAndWaitForReceiptAsync(
            _accountAddress,
            Gas,
            null,
            ct,
            ToBytes32(recordIdHex),
            ToBytes32(dataHashHex));
        EnsureSuccess(receipt, "issue");
        return receipt.TransactionHash;
    }

    public async Task<string> RevokeAsync(string recordIdHex, string? replacedByRecordIdHex, CancellationToken ct = default)
    {
        var function = Contract().GetFunction("revoke");
        var replacement = string.IsNullOrWhiteSpace(replacedByRecordIdHex)
            ? new byte[32]
            : ToBytes32(replacedByRecordIdHex);
        var receipt = await function.SendTransactionAndWaitForReceiptAsync(
            _accountAddress,
            Gas,
            null,
            ct,
            ToBytes32(recordIdHex),
            replacement);
        EnsureSuccess(receipt, "revoke");
        return receipt.TransactionHash;
    }

    public async Task<ChainRecord> GetAsync(string recordIdHex, CancellationToken ct = default)
    {
        var output = await Contract().GetFunction("getRecord")
            .CallDeserializingToObjectAsync<RecordOutput>(ToBytes32(recordIdHex))
            .WaitAsync(ct);

        if (output.RecordId is null || output.RecordId.All(b => b == 0))
            return new ChainRecord(false, string.Empty, false, null, null);

        return new ChainRecord(
            true,
            Convert.ToHexString(output.DataHash).ToLowerInvariant(),
            output.Revoked,
            UnixTime(output.IssuedAt),
            output.RevokedAt.IsZero ? null : UnixTime(output.RevokedAt));
    }

    /// <summary>Gas cố định từ cấu hình Blockchain:GasLimit (mặc định Nethereum chỉ 21.000 — không đủ cho lời gọi contract).</summary>
    private Nethereum.Hex.HexTypes.HexBigInteger Gas => new(_gasLimit);

    private static void EnsureSuccess(Nethereum.RPC.Eth.DTOs.TransactionReceipt receipt, string fn)
    {
        if (receipt.Status?.Value != 1)
            throw new InvalidOperationException($"Giao dịch {fn} bị revert trên chuỗi (tx {receipt.TransactionHash})");
    }

    private Nethereum.Contracts.Contract Contract() => _web3.Eth.GetContract(_abi, _contractAddress);

    private static DateTime? UnixTime(BigInteger value) => value.IsZero
        ? null
        : DateTimeOffset.FromUnixTimeSeconds((long)value).UtcDateTime;

    private static byte[] ToBytes32(string value)
    {
        var normalized = value.Trim().Replace("0x", "", StringComparison.OrdinalIgnoreCase);
        if (normalized.Length != 64 || normalized.Any(c => !Uri.IsHexDigit(c)))
            throw new ArgumentException("Giá trị blockchain phải là bytes32 hex", nameof(value));
        return Convert.FromHexString(normalized);
    }

    private static string Required(IConfiguration configuration, string key) =>
        configuration[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"Thiếu cấu hình {key} cho blockchain thật");

    /// <summary>DTO giải mã tuple getRecord: Nethereum bắt buộc [FunctionOutput] + [Parameter] theo đúng thứ tự ABI.</summary>
    [FunctionOutput]
    public sealed class RecordOutput : IFunctionOutputDTO
    {
        [Parameter("bytes32", "recordId", 1)] public byte[] RecordId { get; set; } = [];
        [Parameter("bytes32", "dataHash", 2)] public byte[] DataHash { get; set; } = [];
        [Parameter("bool", "revoked", 3)] public bool Revoked { get; set; }
        [Parameter("uint64", "issuedAt", 4)] public BigInteger IssuedAt { get; set; }
        [Parameter("uint64", "revokedAt", 5)] public BigInteger RevokedAt { get; set; }
        [Parameter("bytes32", "replacedBy", 6)] public byte[] ReplacedBy { get; set; } = [];
    }
}

internal static class InternshipRegistryAbi
{
    public const string Json = """
    [
      {"inputs":[{"internalType":"address","name":"issuer","type":"address"},{"internalType":"bool","name":"active","type":"bool"}],"name":"setIssuer","outputs":[],"stateMutability":"nonpayable","type":"function"},
      {"inputs":[{"internalType":"bytes32","name":"recordId","type":"bytes32"},{"internalType":"bytes32","name":"dataHash","type":"bytes32"}],"name":"issue","outputs":[],"stateMutability":"nonpayable","type":"function"},
      {"inputs":[{"internalType":"bytes32","name":"recordId","type":"bytes32"},{"internalType":"bytes32","name":"replacedBy","type":"bytes32"}],"name":"revoke","outputs":[],"stateMutability":"nonpayable","type":"function"},
      {"inputs":[{"internalType":"bytes32","name":"recordId","type":"bytes32"}],"name":"getRecord","outputs":[{"internalType":"bytes32","name":"recordId","type":"bytes32"},{"internalType":"bytes32","name":"dataHash","type":"bytes32"},{"internalType":"bool","name":"revoked","type":"bool"},{"internalType":"uint64","name":"issuedAt","type":"uint64"},{"internalType":"uint64","name":"revokedAt","type":"uint64"},{"internalType":"bytes32","name":"replacedBy","type":"bytes32"}],"stateMutability":"view","type":"function"},
      {"inputs":[{"internalType":"bytes32","name":"recordId","type":"bytes32"},{"internalType":"bytes32","name":"dataHash","type":"bytes32"}],"name":"verify","outputs":[{"internalType":"bool","name":"exists","type":"bool"},{"internalType":"bool","name":"matched","type":"bool"},{"internalType":"bool","name":"revoked","type":"bool"},{"internalType":"uint64","name":"issuedAt","type":"uint64"}],"stateMutability":"view","type":"function"},
      {"inputs":[],"name":"ISSUER_ROLE","outputs":[{"internalType":"bytes32","name":"","type":"bytes32"}],"stateMutability":"view","type":"function"}
    ]
    """;
}
