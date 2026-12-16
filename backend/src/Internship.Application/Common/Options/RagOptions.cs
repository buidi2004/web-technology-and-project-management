namespace Internship.Application.Common.Options;

/// <summary>Cấu hình RAG Chatbot hiệu năng cao (section "Rag" trong appsettings).</summary>
public sealed class RagOptions
{
    public const string SectionName = "Rag";

    /// <summary>Số đoạn truy xuất tối đa sau khi Rerank (BA §3.1: top_k = 5).</summary>
    public int TopK { get; set; } = 5;
    /// <summary>Số ứng viên mỗi nhánh (Dense Vector & BM25) trước khi trộn RRF + Rerank.</summary>
    public int CandidatePoolSize { get; set; } = 20;
    /// <summary>Ngưỡng điểm tương đồng tổng hợp tối thiểu (0..1); dưới ngưỡng coi như ngoài phạm vi.</summary>
    public double MinScore { get; set; } = 0.28;
    /// <summary>Độ dài mục tiêu mỗi đoạn (~650 ký tự giúp cắt gọn theo từng mục/điều khoản để Qdrant HNSW & BM25 định vị chính xác).</summary>
    public int ChunkTargetChars { get; set; } = 650;
    public int ChunkMaxChars { get; set; } = 1100;
    public int ChunkOverlapChars { get; set; } = 120;
    public int MaxQuestionLength { get; set; } = 1000;
    public int MaxMessagesPerSession { get; set; } = 200;
    /// <summary>Thời gian lưu cache truy vấn (giây). Cache tự vô hiệu hóa ngay khi kho tri thức thay đổi.</summary>
    public int CacheSeconds { get; set; } = 60;

    public VectorStoreOptions VectorStore { get; set; } = new();
    public EmbeddingOptions Embedding { get; set; } = new();
    public LlmOptions Llm { get; set; } = new();

    public sealed class VectorStoreOptions
    {
        /// <summary>"qdrant" (Vector DB HNSW chạy Docker, tự fallback sang SQL nếu tắt) hoặc "sqlserver".</summary>
        public string Provider { get; set; } = "qdrant";
        public string Endpoint { get; set; } = "http://localhost:6333";
        public string ApiKey { get; set; } = "";
        public string Collection { get; set; } = "internship_kb_chunks";
        public int TimeoutSeconds { get; set; } = 5;
    }

    public sealed class EmbeddingOptions
    {
        /// <summary>"local" (băm đặc trưng đa cấp unigram+bigram+char-ngram, chạy offline), "gemini" (native batchEmbedContents) hoặc "openai".</summary>
        public string Provider { get; set; } = "local";
        public string BaseUrl { get; set; } = "https://api.openai.com/v1";
        public string ApiKey { get; set; } = "";
        public string Model { get; set; } = "text-embedding-3-small";
        /// <summary>Số chiều cho bộ embedding cục bộ hoặc Gemini outputDimensionality.</summary>
        public int Dimensions { get; set; } = 1024;
    }

    public sealed class LlmOptions
    {
        /// <summary>"none" (tổng hợp tự nhiên dựa trên trích đoạn, grounded 100%), "gemini" (Google AI Studio native) hoặc "openai" (chat/completions).</summary>
        public string Provider { get; set; } = "none";
        public string BaseUrl { get; set; } = "https://api.openai.com/v1";
        public string ApiKey { get; set; } = "";
        public string Model { get; set; } = "gpt-4o-mini";
        public string FallbackModel { get; set; } = "gemini-3.5-flash-lite";
        public string ThinkingLevel { get; set; } = "minimal";
        public int MaxOutputTokens { get; set; } = 768;
        public double Temperature { get; set; } = 0.15;
        public int TimeoutSeconds { get; set; } = 30;
    }
}
