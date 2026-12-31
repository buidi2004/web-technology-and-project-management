using System.Text;
using Internship.Application.Abstractions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Internship.Infrastructure.Extraction;

/// <summary>
/// Kiểm tra lớp text PDF trên CPU bằng PdfPig trước khi quyết định gửi trang nào sang GPU OCR.
/// Phân loại: Digital (đủ text), Scanned (thiếu text hầu hết trang), Hybrid (trộn lẫn).
/// </summary>
public sealed class PdfTextInspector : IPdfTextInspector
{
    public PdfInspectionResult Inspect(Stream pdfStream, int minCharsPerPage, int maxPages)
    {
        using var ms = new MemoryStream();
        pdfStream.CopyTo(ms);
        var threshold = Math.Max(20, minCharsPerPage);
        var limit = Math.Max(1, maxPages);

        using var pdf = PdfDocument.Open(ms.ToArray());
        var pages = new List<PdfPageInspection>();
        var pagesNeedingOcr = new List<int>();
        var sb = new StringBuilder();

        var index = 0;
        foreach (var page in pdf.GetPages())
        {
            index++;
            if (index > limit) break;

            var text = ContentOrderTextExtractor.GetText(page)?.Trim() ?? string.Empty;
            var usefulChars = text.Count(c => !char.IsWhiteSpace(c));
            var needsOcr = usefulChars < threshold;
            if (needsOcr) pagesNeedingOcr.Add(index);
            else sb.AppendLine($"<!-- Trang {index} -->").AppendLine(text).AppendLine();

            pages.Add(new PdfPageInspection(index, usefulChars, needsOcr, text));
        }

        var mode = pages.Count == 0 || pagesNeedingOcr.Count == pages.Count
            ? "Scanned"
            : pagesNeedingOcr.Count == 0
                ? "Digital"
                : "Hybrid";

        return new PdfInspectionResult(
            pages.Count,
            pagesNeedingOcr.Count,
            mode,
            sb.ToString().Trim(),
            pagesNeedingOcr,
            pages);
    }
}
