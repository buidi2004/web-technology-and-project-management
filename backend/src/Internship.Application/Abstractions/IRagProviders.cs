namespace Internship.Application.Abstractions;

/// <summary>Sinh vector embedding cho đoạn văn / câu hỏi (RAG). Có bản cục bộ (không cần mạng) và bản OpenAI-compatible.</summary>
public interface IEmbeddingProvider
{
    /// <summary>Tên mô hình — lưu kèm từng chunk để biết khi nào phải đánh chỉ mục lại.</summary>
    string Model { get; }
    int Dimensions { get; }
    Task<float[][]> EmbedAsync(IReadOnlyList<string> texts, CancellationToken ct = default);
    async Task<float[]> EmbedQueryAsync(string text, CancellationToken ct = default) =>
        (await EmbedAsync([text], ct))[0];
}

/// <summary>LLM sinh câu trả lời từ ngữ cảnh đã truy xuất. Khi tắt, chatbot dùng bộ tổng hợp tự nhiên dựa trên trích đoạn.</summary>
public interface IChatCompletionProvider
{
    bool IsEnabled { get; }
    string Model { get; }
    Task<string> CompleteAsync(string systemPrompt, IReadOnlyList<(string Role, string Content)> messages, CancellationToken ct = default);
}

/// <summary>Trích xuất văn bản thuần từ tệp tri thức (PDF/DOCX/Markdown/TXT).</summary>
public interface IDocumentTextExtractor
{
    bool CanExtract(string fileName);
    Task<string> ExtractAsync(Stream content, string fileName, CancellationToken ct = default);
}

public sealed record VectorPoint(
    Guid ChunkId,
    Guid DocumentId,
    int ChunkIndex,
    string Title,
    string Category,
    string? Section,
    string Content,
    string[] VisibilityRoles,
    bool IsActive,
    string EmbeddingModel,
    float[] Vector);

public sealed record VectorSearchHit(
    Guid ChunkId,
    Guid DocumentId,
    string Title,
    string Category,
    string? Section,
    string Content,
    double Score);

public sealed record VectorStoreHealth(
    string Provider,
    bool Healthy,
    string Collection,
    long PointCount,
    string Message,
    int VectorSize = 0);

/// <summary>Kho Vector chuyên dụng (Qdrant HNSW) với fallback sang SQL Server khi chạy offline/test.</summary>
public interface IVectorStore
{
    string ProviderName { get; }
    Task<VectorStoreHealth> HealthAsync(CancellationToken ct = default);
    Task EnsureCollectionAsync(int dimensions, CancellationToken ct = default);
    Task UpsertAsync(IReadOnlyList<VectorPoint> points, CancellationToken ct = default);
    Task SetDocumentActiveAsync(Guid documentId, bool isActive, CancellationToken ct = default);
    Task DeleteByDocumentAsync(Guid documentId, CancellationToken ct = default);
    Task ClearAsync(CancellationToken ct = default);
    Task<IReadOnlyList<VectorSearchHit>> SearchAsync(float[] queryVector, string role, string embeddingModel, int topK, CancellationToken ct = default);
}
