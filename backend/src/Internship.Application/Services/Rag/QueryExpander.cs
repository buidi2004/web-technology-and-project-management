using System.Text.RegularExpressions;

namespace Internship.Application.Services.Rag;

public enum ChatIntent { Question, Greeting, Thanks, Capabilities }

public sealed record ExpandedQuery(
    string Original,
    string EffectiveQuery,
    IReadOnlyList<string> CoreTokens,
    IReadOnlyList<string> SynonymTokens,
    IReadOnlyList<string> KeyPhrases,
    bool WasRewritten);

/// <summary>
/// Hiểu truy vấn tiếng Việt chuyên ngành thực tập & tuyển dụng:
/// nhận diện ý định giao tiếp, viết lại câu hỏi nối tiếp nhiều lượt, và mở rộng từ đồng nghĩa/viết tắt hai chiều.
/// </summary>
public static partial class QueryExpander
{
    /// <summary>Nhóm từ đồng nghĩa & từ viết tắt hai chiều (đã bỏ dấu).</summary>
    private static readonly string[][] SynonymGroups =
    [
        ["ttcs", "thuc tap cong so", "thuc tap co so"],
        ["tttn", "thuc tap tot nghiep", "do an tot nghiep"],
        ["gvhd", "giang vien huong dan", "thay huong dan", "co huong dan"],
        ["gvpb", "giang vien phan bien", "phan bien"],
        ["ntd", "nha tuyen dung", "doanh nghiep", "cong ty", "don vi tiep nhan", "doi tac"],
        ["sv", "sinh vien", "thuc tap sinh", "intern", "tts"],
        ["mst", "ma so thue", "xac thuc doanh nghiep"],
        ["offer", "de nghi nhan thuc tap", "de nghi thuc tap", "thu moi thuc tap"],
        ["mentor", "nguoi huong dan doanh nghiep", "can bo huong dan", "huong dan tai doanh nghiep"],
        ["hr", "nhan su", "bo phan tuyen dung"],
        ["cv", "ho so ung tuyen", "so yeu ly lich", "resume"],
        ["rubric", "tieu chi cham diem", "thang diem", "bang diem", "phieu danh gia"],
        ["nhat ky", "nhat ky tuan", "log tuan", "weekly log", "bao cao tuan"],
        ["bao cao cuoi", "bao cao tong ket", "bao cao thuc tap", "final report"],
        ["de cuong", "proposal", "de cuong thuc tap"],
        ["cham tien do", "tre han", "thieu nhat ky", "canh bao tien do", "tre nhat ky"],
        ["chung nhan", "chung chi", "giay chung nhan", "certificate", "bang chung nhan"],
        ["xac minh", "kiem tra tinh hop le", "doi chieu", "verify", "quet qr", "ma qr"],
        ["blockchain", "polygon amoy", "smart contract", "hop dong thong minh", "ma bam", "sha256", "on chain"],
        ["thu hoi", "revoke", "huy chung nhan", "cap lai", "reissue"],
        ["vi phat hanh", "issuer", "issuer role", "vi ky", "quyen phat hanh"],
        ["mo khoa diem", "sua diem", "phuc khao", "unlock"],
        ["doi noi thuc tap", "chuyen cong ty", "doi doanh nghiep", "thay doi noi thuc tap"],
        ["phu cap", "tro cap", "luong thuc tap", "ho tro chi phi"],
        ["nda", "bao mat", "cam ket bao mat"],
        ["bieu mau", "mau don", "giay tiep nhan", "form", "template"],
        ["han nop", "deadline", "thoi han", "moc thoi gian", "lich trinh"],
        ["dieu kien", "tin chi", "yeu cau dau vao", "du dieu kien"],
        ["phong van", "lich phong van", "interview"],
        ["tin tuyen dung", "bai dang tuyen", "vi tri tuyen", "job post", "chi tieu", "quota"],
    ];

    private static readonly string[] GreetingExact =
        ["xin chao", "chao", "chao ban", "chao tro ly", "chao bot", "hello", "hi", "hey", "alo", "chao buoi sang", "chao buoi chieu", "chao buoi toi"];

    private static readonly string[] ThanksExact =
        ["cam on", "cam on ban", "cam on nha", "cam on nhieu", "thank", "thanks", "thank you", "ok cam on", "tuyet voi", "da hieu", "ro roi"];

    private static readonly string[] CapabilityPhrases =
        ["ban lam duoc gi", "ban giup duoc gi", "ban co the giup gi", "ban la ai", "gioi thieu ve ban", "huong dan dung chatbot", "hoi gi duoc"];

    private static readonly string[] FollowUpStarters =
        ["con ", "the con ", "vay con ", "vay ", "the ", "con ve ", "them ve ", "chi tiet hon", "cu the hon", "thi sao", "nhu the nao", "khi nao", "bao nhieu", "o dau"];

    public static ChatIntent DetectIntent(string question)
    {
        var f = VietnameseText.Fold(question).Trim();
        var clean = PunctRegex().Replace(f, " ").Trim();
        if (clean.Length == 0) return ChatIntent.Question;
        if (GreetingExact.Any(g => clean == g || (clean.StartsWith(g + " ", StringComparison.Ordinal) && clean.Length <= 24)))
            return ChatIntent.Greeting;
        if (ThanksExact.Any(t => clean == t || (clean.StartsWith(t + " ", StringComparison.Ordinal) && clean.Length <= 28)))
            return ChatIntent.Thanks;
        if (CapabilityPhrases.Any(p => clean.Contains(p, StringComparison.Ordinal)))
            return ChatIntent.Capabilities;
        return ChatIntent.Question;
    }

    /// <summary>Viết lại câu hỏi nối tiếp ngắn (VD: "Còn TTTN thì sao?") dựa vào câu hỏi liền trước trong cùng phiên.</summary>
    public static (string Effective, bool Rewritten) RewriteFollowUp(string question, string? previousUserQuestion)
    {
        if (string.IsNullOrWhiteSpace(previousUserQuestion)) return (question, false);
        var qFold = VietnameseText.Fold(question).Trim();
        var tokens = VietnameseText.Tokenize(question);
        var looksFollowUp = tokens.Count <= 5 &&
            (FollowUpStarters.Any(s => qFold.StartsWith(s, StringComparison.Ordinal) || qFold.EndsWith(s, StringComparison.Ordinal))
             || qFold.Contains("thi sao", StringComparison.Ordinal)
             || qFold.Contains("cua no", StringComparison.Ordinal)
             || qFold.Contains("cai do", StringComparison.Ordinal));
        if (!looksFollowUp) return (question, false);

        // Giữ tối đa 8 token chủ đề từ câu trước, bỏ từ trùng để không loãng truy vấn.
        var curSet = tokens.ToHashSet(StringComparer.Ordinal);
        var carry = VietnameseText.Tokenize(previousUserQuestion).Where(t => !curSet.Contains(t)).Take(6).ToList();
        if (carry.Count == 0) return (question, false);
        return ($"{question} ({string.Join(' ', carry)})", true);
    }

    public static ExpandedQuery Expand(string question, string? previousUserQuestion = null)
    {
        var (effective, rewritten) = RewriteFollowUp(question, previousUserQuestion);
        var folded = VietnameseText.Fold(effective);
        var coreTokens = VietnameseText.Tokenize(effective).Distinct(StringComparer.Ordinal).ToList();
        var coreSet = coreTokens.ToHashSet(StringComparer.Ordinal);

        var synTokens = new HashSet<string>(StringComparer.Ordinal);
        var phrases = new List<string>();

        foreach (var group in SynonymGroups)
        {
            var matched = group.Where(term => ContainsWholePhrase(folded, term)).ToList();
            if (matched.Count == 0) continue;
            foreach (var m in matched)
                if (m.Contains(' ')) phrases.Add(m);
            foreach (var alt in group)
            {
                if (alt.Contains(' ') && !phrases.Contains(alt)) phrases.Add(alt);
                foreach (var tok in VietnameseText.Tokenize(alt))
                    if (!coreSet.Contains(tok)) synTokens.Add(tok);
            }
        }

        // Bổ sung cụm 2-3 âm tiết liên tiếp trong câu hỏi gốc làm cụm khóa ưu tiên.
        var rawTokens = VietnameseText.Tokenize(question);
        for (var i = 0; i + 1 < rawTokens.Count; i++)
        {
            var bg = rawTokens[i] + " " + rawTokens[i + 1];
            if (!phrases.Contains(bg)) phrases.Add(bg);
        }

        return new ExpandedQuery(question, effective, coreTokens, synTokens.ToList(), phrases, rewritten);
    }

    /// <summary>Văn bản đã mở rộng nhẹ (thêm đồng nghĩa trọng số thấp) để tăng recall cho embedding.</summary>
    public static string ToEmbeddingText(ExpandedQuery q) =>
        q.SynonymTokens.Count == 0
            ? q.EffectiveQuery
            : $"{q.EffectiveQuery} {q.EffectiveQuery} {string.Join(' ', q.SynonymTokens.Take(12))}";

    private static bool ContainsWholePhrase(string folded, string phrase)
    {
        var idx = folded.IndexOf(phrase, StringComparison.Ordinal);
        while (idx >= 0)
        {
            var leftOk = idx == 0 || !char.IsLetterOrDigit(folded[idx - 1]);
            var right = idx + phrase.Length;
            var rightOk = right >= folded.Length || !char.IsLetterOrDigit(folded[right]);
            if (leftOk && rightOk) return true;
            idx = folded.IndexOf(phrase, idx + 1, StringComparison.Ordinal);
        }
        return false;
    }

    [GeneratedRegex(@"[^\p{L}\p{N}\s]+")]
    private static partial Regex PunctRegex();
}
