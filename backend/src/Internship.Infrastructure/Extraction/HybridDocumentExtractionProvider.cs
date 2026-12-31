using Internship.Application.Abstractions;
using Internship.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Internship.Infrastructure.Extraction;

/// <summary>
/// Provider Hybrid OCR & Vision: kết hợp Gemini Vision (nhanh, không cold-start) và Modal GPU L4 (zero-retention, PDF scan nặng),
/// kèm fallback tự động khi một provider lỗi/rate-limit/chưa cấu hình. Không ghi dữ liệu ảnh/PII vào log.
/// </summary>
public sealed class HybridDocumentExtractionProvider(
    GeminiVisionDocumentExtractionProvider gemini,
    ModalDocumentExtractionProvider modal,
    ILogger<HybridDocumentExtractionProvider> logger) : IDocumentExtractionProvider
{
    public string ProviderName => "hybrid";
    public bool IsEnabled => gemini.IsEnabled || modal.IsEnabled;

    public async Task<ExtractionProviderResult> ExtractAsync(ExtractionProviderRequest request, CancellationToken ct = default)
    {
        if (!IsEnabled)
            throw new InvalidOperationException("Chế độ hybrid chưa có provider nào khả dụng (cần GEMINI_API_KEY hoặc DocumentExtraction:ModalEndpoint).");

        // KbOcr ưu tiên Modal L4 (tối ưu PDF scan nhiều trang), giấy tờ hành chính ưu tiên Gemini (nhanh, không cold-start GPU).
        IDocumentExtractionProvider primary = request.TaskType == ExtractionTaskType.KbOcr ? modal : gemini;
        IDocumentExtractionProvider secondary = ReferenceEquals(primary, modal) ? gemini : modal;

        if (!primary.IsEnabled)
        {
            logger.LogInformation("Hybrid OCR: {Primary} chưa cấu hình, dùng {Secondary} cho tác vụ {TaskType}",
                primary.ProviderName, secondary.ProviderName, request.TaskType);
            return await secondary.ExtractAsync(request, ct);
        }

        try
        {
            return await primary.ExtractAsync(request, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            if (!secondary.IsEnabled)
            {
                logger.LogWarning("Hybrid OCR: {Primary} thất bại cho {TaskType} và {Secondary} chưa cấu hình ({ErrorType})",
                    primary.ProviderName, request.TaskType, secondary.ProviderName, ex.GetType().Name);
                throw;
            }

            logger.LogWarning("Hybrid OCR: {Primary} thất bại cho {TaskType} ({ErrorType}), chuyển dự phòng sang {Secondary}",
                primary.ProviderName, request.TaskType, ex.GetType().Name, secondary.ProviderName);

            var fallbackResult = await secondary.ExtractAsync(request, ct);
            var note = $"Đã chuyển dự phòng tự động từ {primary.ProviderName} sang {secondary.ProviderName}.";
            var warnings = fallbackResult.Warnings is { Count: > 0 }
                ? [.. fallbackResult.Warnings, note]
                : new[] { note };
            return fallbackResult with { Warnings = warnings };
        }
    }
}
