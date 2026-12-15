using System.Security.Cryptography;
using System.Text;
using UglyToad.PdfPig;
using Microsoft.AspNetCore.Hosting;

namespace Internship.Modules.Students;

public sealed record StudentsOptions(string StorageRoot);
public sealed record StagedCv(string Key, string Filename, long Size, string Hash);
public sealed class PrivateCvStorage
{
    public const long MaxFileBytes = 5 * 1024 * 1024;
    public const long MaxTotalBytes = 50 * 1024 * 1024;
    public string Root { get; }
    public PrivateCvStorage(StudentsOptions options, IWebHostEnvironment environment)
    {
        Root = Path.GetFullPath(options.StorageRoot);
        var webRoot = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"));
        if (Root.Equals(webRoot, StringComparison.OrdinalIgnoreCase) || Root.StartsWith(webRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("CV storage must be outside webroot.");
        Directory.CreateDirectory(Path.Combine(Root, "staging"));
        Directory.CreateDirectory(Path.Combine(Root, "cleanup"));
    }
    private string FilePath(string key) => Path.Combine(Root, ValidKey(key) + ".pdf");
    private string StagePath(string key) => Path.Combine(Root, "staging", ValidKey(key) + ".tmp");
    private static string ValidKey(string key) => key.Length == 32 && key.All(Uri.IsHexDigit) ? key : throw new InvalidOperationException("Invalid internal file key.");
    public async Task<StagedCv> StageAsync(Stream source, string filename, string contentType, CancellationToken ct)
    {
        filename = filename.Replace('\\', '/').Split('/').Last();
        filename = new string(filename.Where(x => !char.IsControl(x)).ToArray()).Trim();
        if (filename.Length is < 5 or > 255 || !string.Equals(Path.GetExtension(filename), ".pdf", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(contentType, "application/pdf", StringComparison.OrdinalIgnoreCase))
            throw ModuleError.Invalid("CV phải là tệp PDF có tên hợp lệ và loại application/pdf.");
        var key = Guid.NewGuid().ToString("N"); var path = StagePath(key);
        try
        {
            long size = 0;
            await using (var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
            {
                var buffer = new byte[81920]; int read;
                while ((read = await source.ReadAsync(buffer, ct)) != 0)
                {
                    size += read;
                    if (size > MaxFileBytes) throw new ModuleError(413, "FILE_TOO_LARGE", "Mỗi CV tối đa 5 MiB.");
                    await target.WriteAsync(buffer.AsMemory(0, read), ct);
                }
            }
            ct.ThrowIfCancellationRequested();
            var bytes = await File.ReadAllBytesAsync(path, ct);
            if (bytes.Length < 8 || !bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8)) throw ModuleError.Invalid("Nội dung tệp không phải PDF hợp lệ.");
            try
            {
                using var pdf = PdfDocument.Open(bytes, new ParsingOptions { UseLenientParsing = false });
                if (pdf.NumberOfPages < 1) throw ModuleError.Invalid("PDF phải có ít nhất một trang.");
                foreach (var page in pdf.GetPages()) { ct.ThrowIfCancellationRequested(); _ = page.Letters.Count; }
            }
            catch (OperationCanceledException) { throw; }
            catch (ModuleError) { throw; }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            { throw ModuleError.Invalid("Không đọc được cấu trúc PDF. Hãy xuất lại PDF không mã hóa."); }
            return new(key, filename, size, Convert.ToHexStringLower(SHA256.HashData(bytes)));
        }
        catch { File.Delete(path); throw; }
    }
    public void Finalize(StagedCv file) => File.Move(StagePath(file.Key), FilePath(file.Key));
    public void Discard(StagedCv file) { File.Delete(StagePath(file.Key)); File.Delete(FilePath(file.Key)); }
    public void DiscardStage(StagedCv file) => File.Delete(StagePath(file.Key));
    public Stream? Open(string key)
    {
        try { return new FileStream(FilePath(key), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 81920, true); }
        catch (FileNotFoundException) { return null; }
    }
    // A durable marker is written before DB commit. Worker checks metadata before deleting.
    public void QueueDeletion(string key) => File.WriteAllText(Path.Combine(Root, "cleanup", ValidKey(key) + ".job"), "", Encoding.UTF8);
    public IEnumerable<string> PendingKeys() => Directory.EnumerateFiles(Path.Combine(Root, "cleanup"), "*.job").Select(Path.GetFileNameWithoutExtension)!;
    public void DeleteQueued(string key)
    { File.Delete(FilePath(key)); File.Delete(Path.Combine(Root, "cleanup", ValidKey(key) + ".job")); }
    public IEnumerable<string> OldOrphanKeys(DateTime before) => Directory.EnumerateFiles(Root, "*.pdf")
        .Where(p => File.GetLastWriteTimeUtc(p) < before).Select(Path.GetFileNameWithoutExtension)!;
    public void CleanStaging(DateTime before)
    { foreach (var path in Directory.EnumerateFiles(Path.Combine(Root, "staging"), "*.tmp").Where(p => File.GetLastWriteTimeUtc(p) < before)) File.Delete(path); }
}
