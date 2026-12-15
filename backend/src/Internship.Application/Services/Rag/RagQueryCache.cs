using System.Collections.Concurrent;

namespace Internship.Application.Services.Rag;

public sealed record RagRetrievalResult(
    IReadOnlyList<RetrievedChunk> Chunks,
    string VectorBackend,
    bool FromCache,
    double LatencyMs,
    bool QueryRewritten);

public sealed record RagCacheStats(long Hits, long Misses, int Entries, long Version, double AvgLatencyMs);

/// <summary>
/// Bộ nhớ đệm truy vấn RAG theo phiên bản (versioned TTL cache) + bộ đo hiệu năng.
/// Mọi thao tác thêm/sửa/ẩn/xóa/reindex kho tri thức chỉ cần gọi Invalidate() là cache cũ tự vô hiệu ngay lập tức.
/// </summary>
public sealed class RagQueryCache
{
    private sealed record Entry(IReadOnlyList<RetrievedChunk> Chunks, string VectorBackend, DateTime ExpiresUtc, long Version);

    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private long _version = 1;
    private long _hits;
    private long _misses;
    private long _latencyCount;
    private long _latencyMicrosTotal;
    private const int MaxEntries = 512;

    public bool TryGet(string key, out IReadOnlyList<RetrievedChunk> chunks, out string vectorBackend)
    {
        var ver = Interlocked.Read(ref _version);
        if (_entries.TryGetValue(key, out var e) && e.Version == ver && e.ExpiresUtc > DateTime.UtcNow)
        {
            Interlocked.Increment(ref _hits);
            chunks = e.Chunks;
            vectorBackend = e.VectorBackend;
            return true;
        }
        Interlocked.Increment(ref _misses);
        chunks = [];
        vectorBackend = "";
        return false;
    }

    public void Set(string key, IReadOnlyList<RetrievedChunk> chunks, string vectorBackend, int ttlSeconds)
    {
        if (ttlSeconds <= 0) return;
        if (_entries.Count >= MaxEntries) _entries.Clear();
        _entries[key] = new Entry(chunks, vectorBackend, DateTime.UtcNow.AddSeconds(ttlSeconds), Interlocked.Read(ref _version));
    }

    public void RecordLatency(double ms)
    {
        Interlocked.Increment(ref _latencyCount);
        Interlocked.Add(ref _latencyMicrosTotal, (long)(ms * 1000));
    }

    public void Invalidate()
    {
        Interlocked.Increment(ref _version);
        _entries.Clear();
    }

    public RagCacheStats Stats()
    {
        var cnt = Interlocked.Read(ref _latencyCount);
        var avg = cnt == 0 ? 0 : Math.Round(Interlocked.Read(ref _latencyMicrosTotal) / (cnt * 1000.0), 2);
        return new RagCacheStats(
            Interlocked.Read(ref _hits),
            Interlocked.Read(ref _misses),
            _entries.Count,
            Interlocked.Read(ref _version),
            avg);
    }
}
