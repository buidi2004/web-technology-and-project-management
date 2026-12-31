using Internship.Domain.Enums;

namespace Internship.Application.Abstractions;

public sealed record PdfPageInspection(int PageNumber, int CharCount, bool NeedsOcr, string Text);

public sealed record PdfInspectionResult(
    int PageCount,
    int OcrPageCount,
    string Mode,
    string CombinedText,
    IReadOnlyList<int> PagesNeedingOcr,
    IReadOnlyList<PdfPageInspection> Pages);

public sealed record ExtractionProviderRequest(
    ExtractionTaskType TaskType,
    string FileName,
    string ContentType,
    byte[] FileBytes,
    string? ExistingDigitalText,
    IReadOnlyList<int> TargetPages,
    string PromptVersion);

public sealed record ExtractionProviderResult(
    string RawText,
    string StructuredJson,
    string ModelVersion,
    int LatencyMs,
    int PageCount,
    int OcrPageCount,
    IReadOnlyList<string> Warnings);

/// <summary>Phân tích lớp text PDF trên CPU (PdfPig) trước khi quyết định có cần gọi GPU hay không.</summary>
public interface IPdfTextInspector
{
    PdfInspectionResult Inspect(Stream pdfStream, int minCharsPerPage, int maxPages);
}

/// <summary>Nhà cung cấp OCR/Vision stateless (Modal GPU L4 hoặc Mock offline).</summary>
public interface IDocumentExtractionProvider
{
    string ProviderName { get; }
    bool IsEnabled { get; }
    Task<ExtractionProviderResult> ExtractAsync(ExtractionProviderRequest request, CancellationToken ct = default);
}
