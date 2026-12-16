using System.Collections.Concurrent;
using Internship.Application.Services;

namespace Internship.Application.Services.Rag;

public sealed record RagRetrievalResult(
    IReadOnlyList<RetrievedChunk> Chunks,
    string VectorBackend,
    bool FromCache,
    double LatencyMs,
    bool QueryRewritten);

public sealed record RagCacheStats(long Hits, long Misses, int Entries, long Version, double AvgLatencyMs);

/// <summary>Snapshot đã chuẩn hóa & tách từ sẵn cho 1 chunk để BM25 + Reranker không phải tokenize lại toàn bộ kho trên mỗi truy vấn lạnh.</summary>
public sealed record IndexedChunkSnapshot(
    Guid Id,
    Guid DocumentId,
    string Title,
    string Category,
    string? Section,
    string Content,
    Bm25Document Bm25Doc,
    string FoldedAll,
    HashSet<string> DocTokens,
    HashSet<string> DocBigrams,
    HashSet<string> TitleTokens);

/// <summary>
/// Bộ nhớ đệm truy vấn RAG theo phiên bản (versioned TTL cache) + bộ đo hiệu năng.
/// Mọi thao tác thêm/sửa/ẩn/xóa/reindex kho tri thức chỉ cần gọi Invalidate() là cache cũ tự vô hiệu ngay lập tức.
/// </summary>
public sealed class RagQueryCache
{
    private sealed record Entry(IReadOnlyList<RetrievedChunk> Chunks, string VectorBackend, DateTime ExpiresUtc, long Version);
    private sealed record AnswerEntry(string Answer, IReadOnlyList<ChatCitationDto> Citations, string Model, string VectorBackend, DateTime ExpiresUtc, long Version);
    private sealed record CorpusEntry(IReadOnlyList<IndexedChunkSnapshot> Chunks, DateTime ExpiresUtc, long Version);

    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, AnswerEntry> _answers = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, CorpusEntry> _corpora = new(StringComparer.Ordinal);
    private long _version = 1;
    private long _hits;
    private long _misses;
    private long _latencyCount;
    private long _latencyMicrosTotal;
    private const int MaxEntries = 512;
    private const int MaxAnswerEntries = 256;
    private const int MaxCorpusEntries = 32;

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

    public bool TryGetAnswer(string key, out string answer, out IReadOnlyList<ChatCitationDto> citations, out string model, out string vectorBackend)
    {
        var ver = Interlocked.Read(ref _version);
        if (_answers.TryGetValue(key, out var e) && e.Version == ver && e.ExpiresUtc > DateTime.UtcNow)
        {
            Interlocked.Increment(ref _hits);
            answer = e.Answer;
            citations = e.Citations;
            model = e.Model;
            vectorBackend = e.VectorBackend;
            return true;
        }
        answer = string.Empty;
        citations = [];
        model = string.Empty;
        vectorBackend = string.Empty;
        return false;
    }

    public void SetAnswer(string key, string answer, IReadOnlyList<ChatCitationDto> citations, string model, string vectorBackend, int ttlSeconds)
    {
        if (ttlSeconds <= 0) return;
        if (_answers.Count >= MaxAnswerEntries) _answers.Clear();
        _answers[key] = new AnswerEntry(answer, citations, model, vectorBackend, DateTime.UtcNow.AddSeconds(ttlSeconds), Interlocked.Read(ref _version));
    }

    public bool TryGetCorpus(string key, out IReadOnlyList<IndexedChunkSnapshot> corpus)
    {
        var ver = Interlocked.Read(ref _version);
        if (_corpora.TryGetValue(key, out var e) && e.Version == ver && e.ExpiresUtc > DateTime.UtcNow)
        {
            corpus = e.Chunks;
            return true;
        }
        corpus = [];
        return false;
    }

    public void SetCorpus(string key, IReadOnlyList<IndexedChunkSnapshot> corpus, int ttlSeconds)
    {
        if (ttlSeconds <= 0) return;
        if (_corpora.Count >= MaxCorpusEntries) _corpora.Clear();
        _corpora[key] = new CorpusEntry(corpus, DateTime.UtcNow.AddSeconds(ttlSeconds), Interlocked.Read(ref _version));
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
        _answers.Clear();
        _corpora.Clear();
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
