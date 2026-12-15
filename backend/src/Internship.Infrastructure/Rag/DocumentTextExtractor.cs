using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Internship.Application.Abstractions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Internship.Infrastructure.Rag;

/// <summary>Trích văn bản từ PDF (PdfPig), DOCX (đọc word/document.xml, giữ tiêu đề dạng Markdown), MD/TXT.</summary>
public sealed class DocumentTextExtractor : IDocumentTextExtractor
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    public bool CanExtract(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() is ".pdf" or ".docx" or ".md" or ".markdown" or ".txt";

    public async Task<string> ExtractAsync(Stream content, string fileName, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".md" or ".markdown" or ".txt" => await new StreamReader(content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true).ReadToEndAsync(ct),
            ".docx" => ExtractDocx(content),
            ".pdf" => ExtractPdf(content),
            _ => throw new NotSupportedException($"Không hỗ trợ định dạng {ext}")
        };
    }

    private static string ExtractPdf(Stream content)
    {
        using var ms = new MemoryStream();
        content.CopyTo(ms);
        using var pdf = PdfDocument.Open(ms.ToArray());
        var sb = new StringBuilder();
        foreach (var page in pdf.GetPages())
        {
            var text = ContentOrderTextExtractor.GetText(page);
            if (!string.IsNullOrWhiteSpace(text)) sb.AppendLine(text.Trim()).AppendLine();
        }
        return sb.ToString().Trim();
    }

    private static string ExtractDocx(Stream content)
    {
        using var zip = new ZipArchive(content, ZipArchiveMode.Read, leaveOpen: true);
        var entry = zip.GetEntry("word/document.xml") ?? throw new InvalidDataException("Tệp DOCX không hợp lệ");
        using var s = entry.Open();
        var xml = XDocument.Load(s);
        var sb = new StringBuilder();
        foreach (var p in xml.Descendants(W + "p"))
        {
            var text = string.Concat(p.Descendants().Where(e => e.Name == W + "t" || e.Name == W + "tab")
                .Select(e => e.Name == W + "tab" ? "\t" : e.Value)).Trim();
            if (text.Length == 0) { sb.AppendLine(); continue; }
            var style = p.Element(W + "pPr")?.Element(W + "pStyle")?.Attribute(W + "val")?.Value ?? "";
            var level = style.StartsWith("Heading", StringComparison.OrdinalIgnoreCase) && int.TryParse(style[7..], out var lv) ? lv
                : style.Equals("Title", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            if (level > 0) sb.AppendLine().Append(new string('#', Math.Min(level, 6))).Append(' ').AppendLine(text).AppendLine();
            else sb.AppendLine(text).AppendLine();
        }
        return sb.ToString().Trim();
    }
}
