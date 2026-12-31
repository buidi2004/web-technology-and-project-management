namespace Internship.Application.Common.Options;

/// <summary>Cấu hình dịch vụ OCR & Vision P1 (section "DocumentExtraction" trong appsettings).</summary>
public sealed class DocumentExtractionOptions
{
    public const string SectionName = "DocumentExtraction";

    /// <summary>"disabled" (mặc định fail-closed, không mock), "modal" (GPU L4 zero-retention), "gemini" (Gemini Vision API) hoặc "hybrid" (kết hợp Gemini + Modal kèm fallback tự động).</summary>
    public string Provider { get; set; } = "disabled";
    /// <summary>URL endpoint đồng bộ trên Modal (gọi từ BackgroundService, không mất state khi scale-to-zero).</summary>
    public string ModalEndpoint { get; set; } = "";
    /// <summary>Modal Proxy Auth Token Key (header Modal-Key). Chỉ nạp từ biến môi trường/user-secrets.</summary>
    public string ModalProxyKey { get; set; } = "";
    /// <summary>Modal Proxy Auth Token Secret (header Modal-Secret). Chỉ nạp từ biến môi trường/user-secrets.</summary>
    public string ModalProxySecret { get; set; } = "";
    /// <summary>Tự động lấy từ Ai:GeminiApiKey / GEMINI_API_KEY khi Provider = "gemini".</summary>
    public string GeminiApiKey { get; set; } = "";
    public string GeminiModel { get; set; } = "gemini-2.5-flash";

    public string ModelVersion { get; set; } = "qwen3.5-4b-bf16";
    public string PromptVersion { get; set; } = "p1-v1";
    public int TimeoutSeconds { get; set; } = 180;
    public int MaxRetries { get; set; } = 2;
    public int MaxActiveJobsPerUser { get; set; } = 3;
    public int WorkerPollSeconds { get; set; } = 10;
    public long MaxDocumentBytes { get; set; } = 5L << 20;
    public long MaxKbBytes { get; set; } = 20L << 20;
    public int MaxPdfPages { get; set; } = 30;
    public int KbOcrBatchPages { get; set; } = 8;
    public int MinDigitalCharsPerPage { get; set; } = 80;
    /// <summary>Bắt buộc người dùng xác nhận đồng ý trước khi gửi giấy tờ qua dịch vụ GPU/AI bên ngoài.</summary>
    public bool ConsentRequired { get; set; } = true;
}
