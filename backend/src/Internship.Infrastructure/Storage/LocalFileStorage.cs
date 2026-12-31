using System.Globalization;
using System.Security.Cryptography;
using Internship.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Internship.Infrastructure.Storage;

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _root;
    private readonly string _rootPrefix;

    public LocalFileStorage(IConfiguration config)
    {
        _root = Path.GetFullPath(config["Storage:Root"] ?? "App_Data/uploads");
        _rootPrefix = _root.EndsWith(Path.DirectorySeparatorChar)
            ? _root
            : _root + Path.DirectorySeparatorChar;
    }

    public async Task<StoredFile> SaveAsync(Stream content, string fileName, string category, CancellationToken ct = default)
    {
        var dir = Path.Combine(_root, category.ToLowerInvariant(), DateTime.UtcNow.ToString("yyyyMM", CultureInfo.InvariantCulture));
        Directory.CreateDirectory(dir);
        var name = $"{Guid.NewGuid():N}{Path.GetExtension(fileName).ToLowerInvariant()}";
        var full = Path.Combine(dir, name);
        using var sha = SHA256.Create();
        try
        {
            await using (var fs = File.Create(full))
            await using (var cs = new CryptoStream(fs, sha, CryptoStreamMode.Write))
                await content.CopyToAsync(cs, ct);
        }
        catch
        {
            try { if (File.Exists(full)) File.Delete(full); } catch { }
            throw;
        }
        var size = new FileInfo(full).Length;
        var rel = Path.GetRelativePath(_root, full);
        return new StoredFile(rel, rel, size, Convert.ToHexString(sha.Hash!).ToLowerInvariant());
    }

    public Stream Open(string storedPath)
    {
        var full = Path.GetFullPath(Path.Combine(_root, storedPath));
        if (!full.StartsWith(_rootPrefix, StringComparison.Ordinal))
            throw new UnauthorizedAccessException("Đường dẫn không hợp lệ");
        return File.OpenRead(full);
    }
}
