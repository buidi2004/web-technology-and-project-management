using System.Diagnostics;
using System.Text.Json;
using Internship.Application.Abstractions;
using Internship.Application.Common.Options;
using Internship.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Internship.Application.Services.Rag;

public sealed record RetrievedChunk(Guid ChunkId, Guid DocumentId, string Title, string Category, string? Section, string Content, double Score);

/// <summary>Đánh chỉ mục tài liệu: kb_documents → chia đoạn → embedding → kb_chunks (SQL) + đồng bộ Vector DB (Qdrant HNSW).</summary>
public sealed class KnowledgeIndexer(
    IAppDbContext db,
    IEmbeddingProvider embedder,
    IVectorStore vectorStore,
    RagQueryCache cache,
    IOptions<RagOptions> options,
    TimeProvider clock,
    ILogger<KnowledgeIndexer> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const int EmbedBatchSize = 32;

    public string Model => embedder.Model;
    public int Dimensions => embedder.Dimensions;
    public string VectorProvider => vectorStore.ProviderName;

    /// <summary>Đánh chỉ mục lại một tài liệu vào SQL Server. Gọi SyncDocumentToVectorStoreAsync sau khi SaveChanges.</summary>
    public async Task<IReadOnlyList<VectorPoint>> IndexAsync(KbDocument doc, CancellationToken ct)
    {
        var o = options.Value;
        var old = await db.KbChunks.Where(c => c.DocumentId == doc.Id).ToListAsync(ct);
        db.KbChunks.RemoveRange(old);

        var pieces = TextChunker.Split(doc.Content, o.ChunkTargetChars, o.ChunkMaxChars, o.ChunkOverlapChars);
        // Embedding kèm tiêu đề + tóm tắt + mục để câu hỏi ngắn khớp đúng ngữ nghĩa tài liệu.
        var inputs = pieces.Select(p => $"{doc.Title}\n{doc.Summary}\n{p.Section}\n{p.Content}").ToList();
        var vectors = new List<float[]>(inputs.Count);
        for (var i = 0; i < inputs.Count; i += EmbedBatchSize)
            vectors.AddRange(await embedder.EmbedAsync(inputs.Skip(i).Take(EmbedBatchSize).ToList(), ct));

        var roles = KbVisibility.Split(doc.VisibilityRoles);
        var points = new List<VectorPoint>(pieces.Count);
        for (var i = 0; i < pieces.Count; i++)
        {
            var chunk = new KbChunk
            {
                DocumentId = doc.Id,
                ChunkIndex = pieces[i].Index,
                Content = pieces[i].Content,
                Embedding = VectorMath.ToBytes(vectors[i]),
                EmbeddingModel = embedder.Model,
                MetadataJson = JsonSerializer.Serialize(new { section = pieces[i].Section, offset = pieces[i].StartOffset }, Json)
            };
            db.KbChunks.Add(chunk);
            points.Add(new VectorPoint(
                chunk.Id, doc.Id, chunk.ChunkIndex, doc.Title, doc.Category,
                pieces[i].Section, chunk.Content, roles, doc.IsActive, embedder.Model, vectors[i]));
        }
        doc.ChunkCount = pieces.Count;
        doc.EmbeddingModel = embedder.Model;
        doc.IndexedAt = clock.GetUtcNow().UtcDateTime;
        cache.Invalidate();
        return points;
    }

    /// <summary>Đồng bộ vector của một tài liệu lên Qdrant (an toàn: lỗi Qdrant không làm hỏng giao dịch SQL).</summary>
    public async Task SyncDocumentAsync(Guid documentId, IReadOnlyList<VectorPoint> points, CancellationToken ct)
    {
        cache.Invalidate();
        if (vectorStore.ProviderName == "sqlserver") return;
        try
        {
            var dim = points.FirstOrDefault()?.Vector.Length ?? embedder.Dimensions;
            await vectorStore.EnsureCollectionAsync(dim, ct);
            await vectorStore.DeleteByDocumentAsync(documentId, ct);
            if (points.Count > 0) await vectorStore.UpsertAsync(points, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Không đồng bộ được tài liệu {DocId} lên {Store}, vẫn sử dụng SQL fallback", documentId, vectorStore.ProviderName);
        }
    }

    public async Task SetActiveInVectorStoreAsync(Guid documentId, bool isActive, CancellationToken ct)
    {
        cache.Invalidate();
        if (vectorStore.ProviderName == "sqlserver") return;
        try { await vectorStore.SetDocumentActiveAsync(documentId, isActive, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Không cập nhật được trạng thái active cho {DocId} trên {Store}", documentId, vectorStore.ProviderName);
        }
    }

    public async Task DeleteFromVectorStoreAsync(Guid documentId, CancellationToken ct)
    {
        cache.Invalidate();
        if (vectorStore.ProviderName == "sqlserver") return;
        try { await vectorStore.DeleteByDocumentAsync(documentId, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Không xóa được vector cho {DocId} trên {Store}", documentId, vectorStore.ProviderName);
        }
    }

    /// <summary>Đánh chỉ mục các tài liệu chưa có đoạn hoặc đổi mô hình embedding, đồng thời đảm bảo Qdrant đồng bộ đủ điểm.</summary>
    public async Task<int> EnsureIndexedAsync(CancellationToken ct)
    {
        var model = embedder.Model;
        var stale = await db.KbDocuments
            .Where(d => d.Content != "" && (d.ChunkCount == 0 || d.EmbeddingModel != model))
            .ToListAsync(ct);

        var updatedPoints = new List<(Guid DocId, IReadOnlyList<VectorPoint> Points)>();
        foreach (var d in stale)
        {
            updatedPoints.Add((d.Id, await IndexAsync(d, ct)));
            await db.SaveChangesAsync(ct);
        }

        if (vectorStore.ProviderName != "sqlserver")
        {
            try
            {
                var sqlCount = await db.KbChunks.LongCountAsync(c => c.EmbeddingModel == model, ct);
                var health = await vectorStore.HealthAsync(ct);
                var dimMismatch = health.VectorSize > 0 && health.VectorSize != embedder.Dimensions;
                if (health.Healthy && (health.PointCount != sqlCount || dimMismatch))
                {
                    await SyncAllSqlToVectorStoreAsync(ct);
                }
                else if (health.Healthy && updatedPoints.Count > 0)
                {
                    await vectorStore.EnsureCollectionAsync(embedder.Dimensions, ct);
                    foreach (var (docId, pts) in updatedPoints)
                    {
                        await vectorStore.DeleteByDocumentAsync(docId, ct);
                        if (pts.Count > 0) await vectorStore.UpsertAsync(pts, ct);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Chưa đồng bộ được Vector DB {Store} khi khởi động; sẽ dùng SQL fallback", vectorStore.ProviderName);
            }
        }
        cache.Invalidate();
        return stale.Count;
    }

    public async Task<int> ReindexAllAsync(CancellationToken ct)
    {
        var docs = await db.KbDocuments.ToListAsync(ct);
        var allPoints = new List<VectorPoint>();
        foreach (var d in docs) allPoints.AddRange(await IndexAsync(d, ct));
        await db.SaveChangesAsync(ct);

        if (vectorStore.ProviderName != "sqlserver")
        {
            try
            {
                await vectorStore.ClearAsync(ct);
                var dim = allPoints.FirstOrDefault()?.Vector.Length ?? embedder.Dimensions;
                await vectorStore.EnsureCollectionAsync(dim, ct);
                for (var i = 0; i < allPoints.Count; i += 64)
                    await vectorStore.UpsertAsync(allPoints.Skip(i).Take(64).ToList(), ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Không ghi lại được toàn bộ vector lên {Store}", vectorStore.ProviderName);
            }
        }
        cache.Invalidate();
        return docs.Count;
    }

    private async Task SyncAllSqlToVectorStoreAsync(CancellationToken ct)
    {
        var model = embedder.Model;
        var rows = await db.KbChunks.AsNoTracking()
            .Where(c => c.EmbeddingModel == model)
            .Select(c => new
            {
                c.Id, c.DocumentId, c.ChunkIndex, c.Content, c.Embedding, c.MetadataJson,
                c.Document.Title, c.Document.Category, c.Document.VisibilityRoles, c.Document.IsActive
            }).ToListAsync(ct);

        await vectorStore.ClearAsync(ct);
        await vectorStore.EnsureCollectionAsync(embedder.Dimensions, ct);
        var points = rows.Select(r => new VectorPoint(
            r.Id, r.DocumentId, r.ChunkIndex, r.Title, r.Category,
            KnowledgeRetriever.SectionOf(r.MetadataJson), r.Content,
            KbVisibility.Split(r.VisibilityRoles), r.IsActive, model, VectorMath.FromBytes(r.Embedding))).ToList();
        for (var i = 0; i < points.Count; i += 64)
            await vectorStore.UpsertAsync(points.Skip(i).Take(64).ToList(), ct);
        logger.LogInformation("Đã đồng bộ {Count} vector lên {Store}", points.Count, vectorStore.ProviderName);
    }
}

/// <summary>
/// Truy xuất lai hiệu năng cao: Qdrant HNSW Dense Vector + Okapi BM25 Sparse + Reciprocal Rank Fusion (RRF) + Reranker đa tín hiệu + Cache theo phiên bản.
/// Tự fallback về SQL Server khi Qdrant không sẵn sàng.
/// </summary>
public sealed class KnowledgeRetriever(
    IAppDbContext db,
    IEmbeddingProvider embedder,
    IVectorStore vectorStore,
    RagQueryCache cache,
    IOptions<RagOptions> options,
    ILogger<KnowledgeRetriever> logger)
{
    private const double RrfK = 60.0;

    public async Task<IReadOnlyList<RetrievedChunk>> SearchAsync(string query, string role, CancellationToken ct, int? topK = null, double? minScore = null) =>
        (await SearchDetailedAsync(query, role, ct, null, topK, minScore)).Chunks;

    public async Task<RagRetrievalResult> SearchDetailedAsync(
        string query,
        string role,
        CancellationToken ct,
        string? previousUserQuestion = null,
        int? topK = null,
        double? minScore = null)
    {
        var sw = Stopwatch.StartNew();
        var o = options.Value;
        var k = Math.Clamp(topK ?? o.TopK, 1, 20);
        var threshold = minScore ?? o.MinScore;
        if (string.IsNullOrWhiteSpace(query))
            return new RagRetrievalResult([], vectorStore.ProviderName, false, 0, false);

        var expanded = QueryExpander.Expand(query, previousUserQuestion);
        var cacheKey = $"{role}|{k}|{threshold:0.###}|{VietnameseText.Fold(expanded.EffectiveQuery)}";
        if (cache.TryGet(cacheKey, out var cached, out var cachedBackend))
        {
            sw.Stop();
            cache.RecordLatency(sw.Elapsed.TotalMilliseconds);
            return new RagRetrievalResult(cached, cachedBackend, true, Math.Round(sw.Elapsed.TotalMilliseconds, 2), expanded.WasRewritten);
        }

        var model = embedder.Model;
        var isNeural = !model.StartsWith("local-", StringComparison.OrdinalIgnoreCase);
        var pool = Math.Max(k * 3, o.CandidatePoolSize);

        // 1) Nhánh Dense Vector (Qdrant HNSW hoặc fallback SQL; nếu embedding API lỗi thì tự fallback BM25).
        float[]? qv = null;
        var backendUsed = vectorStore.ProviderName;
        IReadOnlyList<VectorSearchHit> denseHits = [];
        try
        {
            qv = await embedder.EmbedQueryAsync(QueryExpander.ToEmbeddingText(expanded), ct);
            denseHits = await vectorStore.SearchAsync(qv, role, model, pool, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Dense vector search/embedding lỗi, tự động fallback sang SQL/BM25");
            backendUsed = qv is null ? "bm25-fallback" : "sqlserver-fallback";
        }

        // 2) Tải tập ứng viên hợp lệ theo phân quyền (dùng snapshot cache đã tách từ sẵn theo phiên bản KB).
        var q = db.KbChunks.AsNoTracking().Where(c => c.EmbeddingModel == model && c.Document.IsActive);
        if (role != KbVisibility.Admin)
        {
            var token = "," + role + ",";
            q = q.Where(c => ("," + c.Document.VisibilityRoles + ",").Contains(token));
        }

        var corpusKey = $"{model}|{role}";
        if (o.CacheSeconds <= 0 || !cache.TryGetCorpus(corpusKey, out var snapshots))
        {
            var sqlRows = await q.Select(c => new
            {
                c.Id, c.DocumentId, c.Document.Title, c.Document.Category, c.MetadataJson, c.Content
            }).ToListAsync(ct);

            var built = new List<IndexedChunkSnapshot>(sqlRows.Count);
            foreach (var r in sqlRows)
            {
                var section = SectionOf(r.MetadataJson);
                var foldedAll = VietnameseText.Fold($"{r.Title}\n{section}\n{r.Content}");
                var docTokenList = VietnameseText.Tokenize(foldedAll);
                var docTokens = docTokenList.ToHashSet(StringComparer.Ordinal);
                var docBigrams = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i + 1 < docTokenList.Count; i++) docBigrams.Add(docTokenList[i] + "_" + docTokenList[i + 1]);
                var titleTokens = VietnameseText.Tokenize($"{r.Title} {section}").ToHashSet(StringComparer.Ordinal);
                built.Add(new IndexedChunkSnapshot(
                    r.Id, r.DocumentId, r.Title, r.Category, section, r.Content,
                    new Bm25Document(r.Id, r.Title, section, r.Content),
                    foldedAll, docTokens, docBigrams, titleTokens));
            }
            snapshots = built;
            if (o.CacheSeconds > 0)
                cache.SetCorpus(corpusKey, snapshots, Math.Max(o.CacheSeconds, 120));
        }

        if (snapshots.Count == 0)
        {
            sw.Stop();
            return new RagRetrievalResult([], backendUsed, false, Math.Round(sw.Elapsed.TotalMilliseconds, 2), expanded.WasRewritten);
        }

        // Nếu Qdrant chưa có dữ liệu hoặc vừa fallback → chỉ nạp Embedding từ SQL khi cần.
        Dictionary<Guid, byte[]>? extraEmbeddings = null;
        if (denseHits.Count == 0 && qv is not null)
        {
            if (backendUsed == "qdrant") backendUsed = "sqlserver-fallback";
            extraEmbeddings = await q.Select(c => new { c.Id, c.Embedding })
                .ToDictionaryAsync(x => x.Id, x => x.Embedding, ct);
            denseHits = snapshots
                .Where(r => extraEmbeddings.ContainsKey(r.Id))
                .Select(r => new VectorSearchHit(r.Id, r.DocumentId, r.Title, r.Category, r.Section, r.Content,
                    Math.Max(0, VectorMath.Cosine(qv, VectorMath.FromBytes(extraEmbeddings[r.Id])))))
                .OrderByDescending(x => x.Score)
                .Take(pool)
                .ToList();
        }

        var bm25Docs = snapshots.Select(r => r.Bm25Doc).ToList();
        var bm25Scores = Bm25Scorer.Score(expanded, bm25Docs);
        var bm25Ranked = bm25Scores
            .Where(kv => kv.Value > 0)
            .OrderByDescending(kv => kv.Value)
            .Take(pool)
            .Select((kv, idx) => (kv.Key, Rank: idx + 1))
            .ToDictionary(x => x.Key, x => x.Rank);
        var denseById = denseHits
            .Select(h => (Hit: h, Calibrated: CalibrateDense(h.Score, isNeural)))
            .Where(x => x.Calibrated >= 0.08)
            .Select((x, idx) => (x.Hit.ChunkId, Hit: x.Hit with { Score = x.Calibrated }, Rank: idx + 1))
            .ToDictionary(x => x.ChunkId);

        if (qv is not null && extraEmbeddings is null)
        {
            var bm25OnlyIds = bm25Ranked.Keys.Where(id => !denseById.ContainsKey(id)).ToList();
            if (bm25OnlyIds.Count > 0)
            {
                extraEmbeddings = await db.KbChunks.AsNoTracking()
                    .Where(c => bm25OnlyIds.Contains(c.Id))
                    .Select(c => new { c.Id, c.Embedding })
                    .ToDictionaryAsync(x => x.Id, x => x.Embedding, ct);
            }
        }

        // 3) Trộn RRF + Reranker đa tín hiệu (Cosine + BM25 + RRF + Phrase + Number + Coverage Gate).
        var rowById = snapshots.ToDictionary(r => r.Id);
        var candidateIds = denseById.Keys.Union(bm25Ranked.Keys).Where(rowById.ContainsKey).ToList();
        var maxRrf = 2.0 / (RrfK + 1.0);
        var queryNumbers = expanded.CoreTokens.Where(t => t.All(char.IsDigit)).ToList();
        var queryBigrams = new List<string>();
        for (var i = 0; i + 1 < expanded.CoreTokens.Count; i++)
            queryBigrams.Add(expanded.CoreTokens[i] + "_" + expanded.CoreTokens[i + 1]);

        var reranked = new List<RetrievedChunk>(candidateIds.Count);
        foreach (var id in candidateIds)
        {
            var row = rowById[id];
            var section = row.Section;
            var foldedAll = row.FoldedAll;
            var docTokens = row.DocTokens;
            var docBigrams = row.DocBigrams;

            // Độ phủ từ khóa (gốc = 1.0, đồng nghĩa = 0.45) — cổng chặn câu hỏi ngoài phạm vi.
            double matchedW = 0, totalW = 0;
            var matchedCoreCount = 0;
            foreach (var t in expanded.CoreTokens)
            {
                totalW += 1.0;
                if (docTokens.Contains(t)) { matchedW += 1.0; matchedCoreCount++; }
            }
            var synHits = expanded.SynonymTokens.Count(docTokens.Contains);
            var bigramHits = queryBigrams.Count(docBigrams.Contains);
            var coverage = totalW <= 0 ? 0 : Math.Min(1.0, (matchedW + Math.Min(synHits, 3) * 0.45) / totalW);

            var denseCosine = denseById.TryGetValue(id, out var dh)
                ? dh.Hit.Score
                : qv is not null && extraEmbeddings is not null && extraEmbeddings.TryGetValue(id, out var emb)
                    ? CalibrateDense(VectorMath.Cosine(qv, VectorMath.FromBytes(emb)), isNeural)
                    : 0;
            var bm25Raw = bm25Scores.GetValueOrDefault(id, 0);
            var bm25Norm = bm25Raw <= 0 ? 0 : bm25Raw / (bm25Raw + 3.5);

            var rrf = (denseById.TryGetValue(id, out var dr) ? 1.0 / (RrfK + dr.Rank) : 0)
                    + (bm25Ranked.TryGetValue(id, out var br) ? 1.0 / (RrfK + br) : 0);
            var rrfNorm = (rrf / maxRrf) * Math.Min(1.0, coverage + (bm25Norm > 0.35 ? 0.30 : 0));

            // Bonus khớp chính xác cụm từ khóa, bigram & con số (VD: "72 giờ", "110 tín chỉ").
            var phraseBoost = expanded.KeyPhrases.Any(p => foldedAll.Contains(p, StringComparison.Ordinal)) ? 0.12 : 0;
            var bigramBoost = bigramHits > 0 ? Math.Min(0.10, bigramHits * 0.05) : 0;
            var numberBoost = queryNumbers.Count > 0 && queryNumbers.Any(n => docTokens.Contains(n)) ? 0.08 : 0;
            var titleBoost = expanded.CoreTokens.Any(t => t.Length >= 3 && row.TitleTokens.Contains(t)) ? 0.06 : 0;

            // Cổng chặn ngoài phạm vi: không khớp từ khóa nào HOẶC chỉ trùng ngẫu nhiên 1 âm tiết đơn trong câu hỏi nhiều từ (VD: "giá vàng" vs "đánh giá").
            double score;
            if (coverage <= 0.001 && bm25Raw <= 0)
                score = isNeural && denseCosine >= 0.60 ? denseCosine * 0.65 : denseCosine * 0.25;
            else
            {
                score = Math.Min(1.0, 0.28 * denseCosine + 0.30 * bm25Norm + 0.22 * coverage + 0.14 * rrfNorm + phraseBoost + bigramBoost + numberBoost + titleBoost);
                if (expanded.CoreTokens.Count >= 2 && synHits == 0 && bigramHits == 0 && phraseBoost == 0 && denseCosine < 0.22 &&
                    (matchedCoreCount <= 1 || coverage < 0.75))
                    score *= 0.45;
            }

            if (score >= threshold)
                reranked.Add(new RetrievedChunk(row.Id, row.DocumentId, row.Title, row.Category, section, row.Content, score));
        }

        // Giới hạn tối đa 2 đoạn trên cùng 1 tài liệu ở lượt 1 để tăng đa dạng nguồn (backfill nếu thiếu top-k).
        const int maxPerDoc = 2;
        var sorted = reranked.OrderByDescending(x => x.Score).ToList();
        var top = new List<RetrievedChunk>(k);
        var perDoc = new Dictionary<Guid, int>();
        var deferred = new List<RetrievedChunk>();
        foreach (var item in sorted)
        {
            if (top.Count >= k) break;
            var cnt = perDoc.GetValueOrDefault(item.DocumentId);
            if (cnt < maxPerDoc)
            {
                perDoc[item.DocumentId] = cnt + 1;
                top.Add(item);
            }
            else
            {
                deferred.Add(item);
            }
        }
        foreach (var item in deferred)
        {
            if (top.Count >= k) break;
            top.Add(item);
        }
        cache.Set(cacheKey, top, backendUsed, o.CacheSeconds);
        sw.Stop();
        cache.RecordLatency(sw.Elapsed.TotalMilliseconds);
        return new RagRetrievalResult(top, backendUsed, false, Math.Round(sw.Elapsed.TotalMilliseconds, 2), expanded.WasRewritten);
    }

    private static double CalibrateDense(double raw, bool isNeural) =>
        isNeural ? Math.Clamp((raw - 0.55) / 0.35, 0, 1) : Math.Max(0, raw);

    internal static string? SectionOf(string? metadataJson)
    {
        if (string.IsNullOrEmpty(metadataJson)) return null;
        try
        {
            using var doc = JsonDocument.Parse(metadataJson);
            return doc.RootElement.TryGetProperty("section", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
        }
        catch (JsonException) { return null; }
    }
}
