using System.Security.Cryptography;
using Ctxh.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Ctxh.Infrastructure.Storage;

public sealed class LocalFileStorage(IConfiguration config) : IFileStorage
{
    private string Root => Path.GetFullPath(config["Storage:Root"] ?? "App_Data/uploads");

    public async Task<StoredFile> SaveAsync(Stream content, string fileName, string category, CancellationToken ct = default)
    {
        var dir = Path.Combine(Root, category.ToLowerInvariant(), DateTime.UtcNow.ToString("yyyyMM"));
        Directory.CreateDirectory(dir);
        var name = $"{Guid.NewGuid():N}{Path.GetExtension(fileName).ToLowerInvariant()}";
        var full = Path.Combine(dir, name);
        using var sha = SHA256.Create();
        await using (var fs = File.Create(full))
        await using (var cs = new CryptoStream(fs, sha, CryptoStreamMode.Write))
            await content.CopyToAsync(cs, ct);
        var size = new FileInfo(full).Length;
        var rel = Path.GetRelativePath(Root, full);
        return new StoredFile(rel, rel, size, Convert.ToHexString(sha.Hash!).ToLowerInvariant());
    }

    public Stream Open(string storedPath)
    {
        var full = Path.GetFullPath(Path.Combine(Root, storedPath));
        if (!full.StartsWith(Root, StringComparison.Ordinal)) throw new UnauthorizedAccessException("Đường dẫn không hợp lệ");
        return File.OpenRead(full);
    }
}
