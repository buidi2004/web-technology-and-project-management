using Internship.Application.Abstractions;

namespace Internship.Infrastructure.Extraction;

/// <summary>
/// Fail-closed provider khi chưa cấu hình dịch vụ OCR thật (Modal GPU L4 hoặc Gemini Vision).
/// Tuyệt đối không trả dữ liệu giả/mock trên môi trường production.
/// </summary>
public sealed class DisabledDocumentExtractionProvider : IDocumentExtractionProvider
{
    public string ProviderName => "disabled";
    public bool IsEnabled => false;

    public Task<ExtractionProviderResult> ExtractAsync(ExtractionProviderRequest request, CancellationToken ct = default) =>
        throw new InvalidOperationException("Dịch vụ OCR chưa được cấu hình (đặt DocumentExtraction:Provider = modal hoặc gemini).");
}
