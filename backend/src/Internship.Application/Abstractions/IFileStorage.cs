namespace Internship.Application.Abstractions;

public sealed record StoredFile(string StoredPath, string Url, long SizeBytes, string Sha256);

public interface IFileStorage
{
    Task<StoredFile> SaveAsync(Stream content, string fileName, string category, CancellationToken ct = default);
    Stream Open(string storedPath);
}
