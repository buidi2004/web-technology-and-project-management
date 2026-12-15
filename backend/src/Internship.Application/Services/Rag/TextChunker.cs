using System.Text;
using System.Text.RegularExpressions;

namespace Internship.Application.Services.Rag;

public sealed record TextChunk(int Index, string Content, string? Section, int StartOffset);

/// <summary>
/// Chia tài liệu thành đoạn ~500–800 token (BA §3.3): ưu tiên ranh giới đoạn văn/tiêu đề, đoạn quá dài thì cắt theo câu,
/// có phần gối đầu (overlap) để không mất ngữ cảnh giữa hai đoạn.
/// </summary>
public static partial class TextChunker
{
    public static IReadOnlyList<TextChunk> Split(string? text, int targetChars = 2400, int maxChars = 3200, int overlapChars = 300)
    {
        targetChars = Math.Max(200, targetChars);
        maxChars = Math.Max(targetChars, maxChars);
        overlapChars = Math.Clamp(overlapChars, 0, targetChars / 2);

        var normalized = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        if (normalized.Length == 0) return [];

        // 1) Tách khối theo dòng trống, ghi nhận tiêu đề gần nhất cho mỗi khối.
        var blocks = new List<(string Text, string? Section, int Offset)>();
        string? section = null;
        var offset = 0;
        foreach (var raw in BlankLineRegex().Split(normalized))
        {
            var block = raw.Trim();
            var at = normalized.IndexOf(block, offset, StringComparison.Ordinal);
            if (at >= 0) offset = at + block.Length;
            if (block.Length == 0) continue;

            var firstLine = block.Split('\n', 2)[0].Trim();
            if (IsHeading(firstLine))
            {
                section = firstLine.TrimStart('#', ' ').Trim();
                var rest = block.Length > firstLine.Length ? block[firstLine.Length..].Trim() : "";
                if (rest.Length == 0) continue;
                block = firstLine + "\n" + rest;
            }

            if (block.Length <= maxChars) blocks.Add((block, section, Math.Max(at, 0)));
            else foreach (var piece in SplitLong(block, targetChars)) blocks.Add((piece, section, Math.Max(at, 0)));
        }

        // 2) Gộp khối liền kề tới ngưỡng mục tiêu.
        var chunks = new List<TextChunk>();
        var sb = new StringBuilder();
        string? chunkSection = null;
        var chunkStart = 0;
        var hasContent = false; // false khi sb chỉ chứa phần gối đầu của đoạn trước
        foreach (var (blockText, blockSection, blockOffset) in blocks)
        {
            if (hasContent && sb.Length + blockText.Length + 2 > targetChars)
            {
                var content = sb.ToString().Trim();
                chunks.Add(new TextChunk(chunks.Count, content, chunkSection, chunkStart));
                sb.Clear();
                var tail = Tail(content, overlapChars);
                if (tail.Length > 0) sb.Append(tail).Append("\n\n");
                hasContent = false;
            }
            if (!hasContent)
            {
                chunkSection = blockSection;
                chunkStart = blockOffset;
            }
            sb.Append(blockText).Append("\n\n");
            hasContent = true;
        }
        if (hasContent) chunks.Add(new TextChunk(chunks.Count, sb.ToString().Trim(), chunkSection, chunkStart));
        return chunks;
    }

    public static bool IsHeading(string line) =>
        line.Length is > 0 and <= 120 &&
        (line.StartsWith('#') || HeadingRegex().IsMatch(line));

    private static IEnumerable<string> SplitLong(string block, int target)
    {
        var sb = new StringBuilder();
        foreach (var sentence in VietnameseText.Sentences(block))
        {
            if (sb.Length > 0 && sb.Length + sentence.Length + 1 > target)
            {
                yield return sb.ToString().Trim();
                sb.Clear();
            }
            if (sentence.Length > target)
            {
                // Câu cực dài (bảng, danh sách không dấu câu): cắt cứng theo khoảng trắng.
                for (var i = 0; i < sentence.Length; i += target)
                    yield return sentence.Substring(i, Math.Min(target, sentence.Length - i));
                continue;
            }
            sb.Append(sentence).Append(' ');
        }
        if (sb.Length > 0) yield return sb.ToString().Trim();
    }

    /// <summary>Lấy phần cuối ~n ký tự, bắt đầu ở đầu câu/từ để gối đầu cho đoạn sau.</summary>
    private static string Tail(string content, int n)
    {
        if (n <= 0 || content.Length <= n) return n <= 0 ? "" : content;
        var start = content.Length - n;
        var sentenceStart = content.IndexOfAny(['.', '!', '?', '\n'], start);
        if (sentenceStart >= 0 && sentenceStart < content.Length - 20) start = sentenceStart + 1;
        else
        {
            var space = content.IndexOf(' ', start);
            if (space >= 0) start = space + 1;
        }
        return content[start..].Trim();
    }

    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex BlankLineRegex();

    [GeneratedRegex(@"^((Chương|Điều|Mục|Phần|CHƯƠNG|ĐIỀU|MỤC|PHẦN)\s+[\dIVXLC]+|\d+(\.\d+)*\.?\s+\p{Lu})")]
    private static partial Regex HeadingRegex();
}
