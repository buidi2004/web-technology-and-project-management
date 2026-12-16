using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Internship.Application.Abstractions;
using Internship.Application.Common.Options;
using Internship.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Internship.Infrastructure.Rag;

/// <summary>
/// Kho Vector chuyên dụng Qdrant (HNSW Cosine Index + Payload Filtering trực tiếp trên DB theo role & is_active).
/// Giao tiếp qua Qdrant REST API v1.x, nhẹ, không phụ thuộc gRPC native; có cơ chế báo lỗi rõ để KnowledgeRetriever tự fallback sang SQL.
/// </summary>
public sealed class QdrantVectorStore(HttpClient http, IOptions<RagOptions> options, ILogger<QdrantVectorStore> logger) : IVectorStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private RagOptions.VectorStoreOptions O => options.Value.VectorStore;
    public string ProviderName => "qdrant";

    private string Url(string path) => $"{O.Endpoint.TrimEnd('/')}/{path.TrimStart('/')}";

    private HttpRequestMessage Req(HttpMethod method, string path, object? body = null)
    {
        var req = new HttpRequestMessage(method, Url(path));
        if (!string.IsNullOrEmpty(O.ApiKey)) req.Headers.TryAddWithoutValidation("api-key", O.ApiKey);
        if (body is not null) req.Content = JsonContent.Create(body, options: Json);
        return req;
    }

    public async Task<VectorStoreHealth> HealthAsync(CancellationToken ct = default)
    {
        try
        {
            using var res = await http.SendAsync(Req(HttpMethod.Get, $"collections/{O.Collection}"), ct);
            if (res.StatusCode == HttpStatusCode.NotFound)
                return new VectorStoreHealth(ProviderName, true, O.Collection, 0, "Qdrant sẵn sàng (collection chưa khởi tạo)");
            if (!res.IsSuccessStatusCode)
                return new VectorStoreHealth(ProviderName, false, O.Collection, 0, $"Qdrant HTTP {(int)res.StatusCode}");

            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
            var count = doc.RootElement.TryGetProperty("result", out var r) && r.TryGetProperty("points_count", out var p)
                ? p.GetInt64() : 0;
            var vecSize = doc.RootElement.TryGetProperty("result", out var r2)
                && r2.TryGetProperty("config", out var cfg)
                && cfg.TryGetProperty("params", out var prm)
                && prm.TryGetProperty("vectors", out var vecs)
                && vecs.TryGetProperty("size", out var sz)
                ? sz.GetInt32() : 0;
            return new VectorStoreHealth(ProviderName, true, O.Collection, count, $"Qdrant HNSW sẵn sàng ({count} vector)", vecSize);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            return new VectorStoreHealth(ProviderName, false, O.Collection, 0, $"Không kết nối được Qdrant ({O.Endpoint}): {ex.Message}");
        }
    }

    public async Task EnsureCollectionAsync(int dimensions, CancellationToken ct = default)
    {
        using var check = await http.SendAsync(Req(HttpMethod.Get, $"collections/{O.Collection}"), ct);
        if (check.IsSuccessStatusCode)
        {
            using var doc = JsonDocument.Parse(await check.Content.ReadAsStringAsync(ct));
            var curSize = doc.RootElement.GetProperty("result").GetProperty("config").GetProperty("params")
                .GetProperty("vectors").GetProperty("size").GetInt32();
            if (curSize == dimensions) return;
            logger.LogInformation("Đổi kích thước vector Qdrant {Old} → {New}, tạo lại collection {Col}", curSize, dimensions, O.Collection);
            using var del = await http.SendAsync(Req(HttpMethod.Delete, $"collections/{O.Collection}"), ct);
            del.EnsureSuccessStatusCode();
        }
        else if (check.StatusCode != HttpStatusCode.NotFound)
        {
            check.EnsureSuccessStatusCode();
        }

        var createBody = new
        {
            vectors = new { size = dimensions, distance = "Cosine" },
            hnsw_config = new { m = 16, ef_construct = 100 }
        };
        using var create = await http.SendAsync(Req(HttpMethod.Put, $"collections/{O.Collection}", createBody), ct);
        create.EnsureSuccessStatusCode();

        // Đánh chỉ mục payload để lọc role + is_active + embedding_model với tốc độ O(log N) trong Qdrant.
        foreach (var (field, schema) in new[]
        {
            ("document_id", "keyword"),
            ("visibility_roles", "keyword"),
            ("embedding_model", "keyword"),
            ("is_active", "bool")
        })
        {
            using var idx = await http.SendAsync(
                Req(HttpMethod.Put, $"collections/{O.Collection}/index?wait=true", new { field_name = field, field_schema = schema }), ct);
            idx.EnsureSuccessStatusCode();
        }
    }

    public async Task UpsertAsync(IReadOnlyList<VectorPoint> points, CancellationToken ct = default)
    {
        if (points.Count == 0) return;
        var payload = new
        {
            points = points.Select(p => new
            {
                id = p.ChunkId.ToString(),
                vector = p.Vector,
                payload = new Dictionary<string, object?>
                {
                    ["document_id"] = p.DocumentId.ToString(),
                    ["chunk_index"] = p.ChunkIndex,
                    ["title"] = p.Title,
                    ["category"] = p.Category,
                    ["section"] = p.Section,
                    ["content"] = p.Content,
                    ["visibility_roles"] = p.VisibilityRoles,
                    ["is_active"] = p.IsActive,
                    ["embedding_model"] = p.EmbeddingModel
                }
            }).ToArray()
        };
        using var res = await http.SendAsync(Req(HttpMethod.Put, $"collections/{O.Collection}/points?wait=true", payload), ct);
        res.EnsureSuccessStatusCode();
    }

    public async Task SetDocumentActiveAsync(Guid documentId, bool isActive, CancellationToken ct = default)
    {
        var body = new
        {
            payload = new { is_active = isActive },
            filter = new { must = new[] { new { key = "document_id", match = new { value = documentId.ToString() } } } }
        };
        using var res = await http.SendAsync(Req(HttpMethod.Post, $"collections/{O.Collection}/points/payload?wait=true", body), ct);
        if (res.StatusCode != HttpStatusCode.NotFound) res.EnsureSuccessStatusCode();
    }

    public async Task DeleteByDocumentAsync(Guid documentId, CancellationToken ct = default)
    {
        var body = new
        {
            filter = new { must = new[] { new { key = "document_id", match = new { value = documentId.ToString() } } } }
        };
        using var res = await http.SendAsync(Req(HttpMethod.Post, $"collections/{O.Collection}/points/delete?wait=true", body), ct);
        if (res.StatusCode != HttpStatusCode.NotFound) res.EnsureSuccessStatusCode();
    }

    public async Task ClearAsync(CancellationToken ct = default)
    {
        using var res = await http.SendAsync(Req(HttpMethod.Delete, $"collections/{O.Collection}"), ct);
        if (res.StatusCode != HttpStatusCode.NotFound) res.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<VectorSearchHit>> SearchAsync(float[] queryVector, string role, string embeddingModel, int topK, CancellationToken ct = default)
    {
        var must = new List<object>
        {
            new { key = "is_active", match = new { value = true } },
            new { key = "embedding_model", match = new { value = embeddingModel } }
        };
        if (role != KbVisibility.Admin)
            must.Add(new { key = "visibility_roles", match = new { value = role } });

        var body = new
        {
            vector = queryVector,
            limit = topK,
            with_payload = true,
            filter = new { must }
        };
        using var res = await http.SendAsync(Req(HttpMethod.Post, $"collections/{O.Collection}/points/search", body), ct);
        if (res.StatusCode == HttpStatusCode.NotFound) return [];
        res.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var list = new List<VectorSearchHit>();
        foreach (var item in doc.RootElement.GetProperty("result").EnumerateArray())
        {
            var id = Guid.Parse(item.GetProperty("id").GetString()!);
            var score = item.GetProperty("score").GetDouble();
            var p = item.GetProperty("payload");
            list.Add(new VectorSearchHit(
                id,
                Guid.Parse(p.GetProperty("document_id").GetString()!),
                p.GetProperty("title").GetString() ?? "",
                p.GetProperty("category").GetString() ?? "",
                p.TryGetProperty("section", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null,
                p.GetProperty("content").GetString() ?? "",
                score));
        }
        return list;
    }
}

/// <summary>Kho Vector dự phòng trên SQL Server / EF Core InMemory (dùng cho unit test hoặc khi Qdrant không chạy).</summary>
public sealed class SqlServerVectorStore(IAppDbContext db) : IVectorStore
{
    public string ProviderName => "sqlserver";

    public async Task<VectorStoreHealth> HealthAsync(CancellationToken ct = default)
    {
        var count = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.LongCountAsync(db.KbChunks, ct);
        return new VectorStoreHealth(ProviderName, true, "kb_chunks", count, $"SQL Server fallback ({count} chunks)");
    }

    public Task EnsureCollectionAsync(int dimensions, CancellationToken ct = default) => Task.CompletedTask;
    public Task UpsertAsync(IReadOnlyList<VectorPoint> points, CancellationToken ct = default) => Task.CompletedTask;
    public Task SetDocumentActiveAsync(Guid documentId, bool isActive, CancellationToken ct = default) => Task.CompletedTask;
    public Task DeleteByDocumentAsync(Guid documentId, CancellationToken ct = default) => Task.CompletedTask;
    public Task ClearAsync(CancellationToken ct = default) => Task.CompletedTask;

    public async Task<IReadOnlyList<VectorSearchHit>> SearchAsync(float[] queryVector, string role, string embeddingModel, int topK, CancellationToken ct = default)
    {
        var q = Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(db.KbChunks)
            .Where(c => c.EmbeddingModel == embeddingModel && c.Document.IsActive);
        if (role != KbVisibility.Admin)
        {
            var token = "," + role + ",";
            q = q.Where(c => ("," + c.Document.VisibilityRoles + ",").Contains(token));
        }
        var rows = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
            q.Select(c => new { c.Id, c.DocumentId, c.Document.Title, c.Document.Category, c.MetadataJson, c.Content, c.Embedding }), ct);

        return rows
            .Select(r => new VectorSearchHit(
                r.Id, r.DocumentId, r.Title, r.Category,
                ExtractSection(r.MetadataJson), r.Content,
                Application.Services.Rag.VectorMath.Cosine(queryVector, Application.Services.Rag.VectorMath.FromBytes(r.Embedding))))
            .OrderByDescending(x => x.Score)
            .Take(topK)
            .ToList();
    }

    private static string? ExtractSection(string? metadataJson)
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
