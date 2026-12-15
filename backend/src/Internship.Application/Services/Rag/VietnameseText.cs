using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Internship.Application.Services.Rag;

/// <summary>Chuẩn hóa văn bản tiếng Việt cho truy xuất: bỏ dấu, tách âm tiết, lọc hư từ.</summary>
public static partial class VietnameseText
{
    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "la", "cua", "va", "cac", "nhung", "co", "duoc", "cho", "toi", "minh", "ban", "gi", "nao", "the", "nay", "do", "voi",
        "trong", "khi", "thi", "mot", "de", "o", "tu", "den", "ve", "a", "nhe", "vay", "sao", "ra", "vao", "len", "hay",
        "hoac", "neu", "ma", "nhu", "cung", "da", "dang", "se", "rat", "lam", "bi", "boi", "tai", "theo", "tren", "duoi",
        "em", "anh", "chi", "thay", "xin", "hoi", "giup", "cam", "on", "oi", "ah", "uh", "khong", "chua", "bao", "nhieu"
    };

    /// <summary>Bỏ dấu tiếng Việt và hạ chữ thường ("Điều kiện" → "dieu kien").</summary>
    public static string Fold(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var lower = text.ToLowerInvariant().Replace('đ', 'd');
        var formD = lower.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);
        foreach (var c in formD)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Tách token (âm tiết) đã bỏ dấu, bỏ hư từ. Giữ số (70, 110, 72...).</summary>
    public static List<string> Tokenize(string? text, bool keepStopWords = false)
    {
        var tokens = new List<string>();
        foreach (Match m in TokenRegex().Matches(Fold(text)))
        {
            var t = m.Value;
            if (t.Length < 2 && !char.IsDigit(t[0])) continue;
            if (!keepStopWords && StopWords.Contains(t)) continue;
            tokens.Add(t);
        }
        return tokens;
    }

    /// <summary>Đặc trưng unigram + bigram (âm tiết ghép thành từ tiếng Việt, ví dụ "tin_chi", "nhat_ky").</summary>
    public static IEnumerable<string> Features(string? text)
    {
        var tokens = Tokenize(text);
        for (var i = 0; i < tokens.Count; i++)
        {
            yield return tokens[i];
            if (i + 1 < tokens.Count) yield return tokens[i] + "_" + tokens[i + 1];
        }
    }

    /// <summary>Kiểm tra câu đã bỏ dấu có chứa một trong các cụm từ khóa (đã bỏ dấu).</summary>
    public static bool HasAny(string folded, params string[] phrases) =>
        phrases.Any(p => folded.Contains(p, StringComparison.Ordinal));

    /// <summary>Tách câu đơn giản theo dấu chấm/chấm hỏi/xuống dòng.</summary>
    public static IEnumerable<string> Sentences(string text) =>
        SentenceRegex().Split(text.Replace("\r", ""))
            .Select(s => s.Trim().TrimStart('-', '*', '•', ' ').Trim())
            .Where(s => s.Length > 0);

    [GeneratedRegex(@"[a-z0-9]+")]
    private static partial Regex TokenRegex();

    [GeneratedRegex(@"(?<=[\.\?\!;])\s+(?=[\p{Lu}\d\(""])|\n+")]
    private static partial Regex SentenceRegex();
}
