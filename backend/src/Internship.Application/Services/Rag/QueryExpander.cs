using System.Text.RegularExpressions;

namespace Internship.Application.Services.Rag;

public enum ChatIntent { Question, Greeting, Thanks, Capabilities, SmallTalk }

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
        ["de xuat", "goi y", "tu van", "chon cong ty", "phu hop", "recommend", "top cong ty"],
        ["bao cao nang cao", "viet bao cao", "slide bao ve", "thuyet trinh", "hoi dong phan bien"],
        ["phuc khao", "bao luu", "tam hoan", "mien giam"],
        ["tu lien he", "ngoai he thong", "thu gioi thieu"],
        ["ky nang", "tech stack", "lo trinh", "backend", "frontend", "fullstack", "mobile", "devops", "qa", "ai", "data"],
        ["doi tac", "mang luoi doanh nghiep", "tap doan", "fpt", "viettel", "vnpt", "vng", "bosch", "momo", "deloitte"],
        ["khmt", "khoa hoc may tinh"],
        ["cntt", "cong nghe thong tin"],
        ["ktpm", "ky thuat phan mem"],
        ["tcnh", "tai chinh ngan hang"],
        ["qtkd", "quan tri kinh doanh"],
        ["dtvt", "ky thuat dien dien tu"],
    ];

    private static readonly Dictionary<string, string> CasualTokenMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["tui"] = "tôi",
        ["mk"] = "mình",
        ["mik"] = "mình",
        ["bn"] = "bạn",
        ["mn"] = "mọi người",
        ["ko"] = "không",
        ["k"] = "không",
        ["kh"] = "không",
        ["hok"] = "không",
        ["khum"] = "không",
        ["dc"] = "được",
        ["đc"] = "được",
        ["ntn"] = "như thế nào",
        ["bnh"] = "bao nhiêu",
        ["j"] = "gì",
        ["gj"] = "gì",
        ["vs"] = "với",
        ["cx"] = "cũng",
        ["cg"] = "cũng",
        ["bh"] = "bao giờ",
        ["cty"] = "công ty",
        ["dn"] = "doanh nghiệp",
        ["sv"] = "sinh viên",
        ["tts"] = "thực tập sinh",
        ["gv"] = "giảng viên",
        ["bc"] = "báo cáo",
        ["nk"] = "nhật ký",
        ["tc"] = "tín chỉ",
        ["dk"] = "điều kiện đăng ký",
        ["dthu"] = "đại học đồng tháp",
        ["tphcm"] = "tp.hcm",
        ["hcm"] = "tp.hcm",
        ["sg"] = "tp.hcm",
        ["cntt"] = "cntt công nghệ thông tin",
        ["khmt"] = "khmt khoa học máy tính",
        ["ktpm"] = "ktpm kỹ thuật phần mềm",
        ["httt"] = "httt hệ thống thông tin",
        ["attt"] = "attt an toàn thông tin an ninh mạng",
        ["ttnt"] = "ttnt trí tuệ nhân tạo ai",
        ["khdl"] = "khdl khoa học dữ liệu data",
        ["dtvt"] = "dtvt kỹ thuật điện điện tử",
        ["ktdt"] = "dtvt kỹ thuật điện điện tử",
        ["qtkd"] = "qtkd quản trị kinh doanh",
        ["kdqt"] = "kdqt kinh doanh quốc tế",
        ["tcnh"] = "tcnh tài chính ngân hàng",
        ["nna"] = "nna ngôn ngữ anh",
        ["nntq"] = "nntq ngôn ngữ trung quốc",
        ["vnh"] = "vnh việt nam học",
        ["cnsh"] = "cnsh công nghệ sinh học",
        ["cntp"] = "cntp công nghệ thực phẩm",
        ["nnts"] = "nnts nuôi trồng thủy sản",
        ["cnnn"] = "cnnn công nghệ nông nghiệp",
        ["qldd"] = "qldd quản lý đất đai",
        ["ktxd"] = "ktxd kỹ thuật xây dựng",
        ["ctxh"] = "ctxh công tác xã hội",
        ["tlh"] = "tlh tâm lý học giáo dục",
        ["sptin"] = "sư phạm tin học",
        ["sptoan"] = "sư phạm toán học",
        ["spanh"] = "sư phạm tiếng anh",
        ["spvan"] = "sư phạm ngữ văn",
        ["gdth"] = "giáo dục tiểu học",
        ["gdmn"] = "giáo dục mầm non",
        ["fe"] = "frontend",
        ["fs"] = "fullstack",
        ["hd"] = "hướng dẫn",
        ["tt"] = "thực tập",
        ["qt"] = "quy trình",
        ["kn"] = "kinh nghiệm",
        ["pv"] = "phỏng vấn",
        ["tb"] = "thông báo",
        ["tks"] = "cảm ơn",
        ["thx"] = "cảm ơn",
        ["svien"] = "sinh viên",
        ["dnghiep"] = "doanh nghiệp",
        ["thuctap"] = "thực tập",
        ["baocao"] = "báo cáo",
        ["nhatky"] = "nhật ký",
        ["tinchi"] = "tín chỉ",
        ["dieukien"] = "điều kiện",
        ["chungnhan"] = "chứng nhận",
        ["xacminh"] = "xác minh",
        ["phongvan"] = "phỏng vấn",
        ["phucap"] = "phụ cấp",
        ["cantho"] = "cần thơ",
        ["dongthap"] = "đồng tháp",
        ["caolanh"] = "cao lãnh",
        ["hanoi"] = "hà nội",
        ["saigon"] = "tp.hcm",
    };

    private static readonly Dictionary<string, string> TelexTypoMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["buoonf"] = "buồn",
        ["buonf"] = "buồn",
        ["chaof"] = "chào",
        ["naof"] = "nào",
        ["khoong"] = "không",
        ["dduwowcj"] = "được",
        ["duocj"] = "được",
        ["thuwcj"] = "thực",
        ["taapj"] = "tập",
        ["coong"] = "công",
        ["thoong"] = "thông",
        ["tieengs"] = "tiếng",
        ["baos"] = "báo",
        ["caos"] = "cáo",
        ["caoo"] = "cáo",
        ["kieenj"] = "kiện",
        ["ddieefu"] = "điều",
        ["ddieemr"] = "điểm",
        ["bieets"] = "biết",
        ["giups"] = "giúp",
        ["meetj"] = "mệt",
        ["chans"] = "chán",
        ["nhaajt"] = "nhật",
        ["luwowng"] = "lương",
        ["nganhf"] = "ngành",
        ["chuyeen"] = "chuyên",
        ["nhieeuf"] = "nhiều",
        ["minhf"] = "mình",
        ["tooi"] = "tôi",
        ["khoer"] = "khỏe",
        ["ddowtj"] = "đợt",
        ["hoof"] = "hồ",
        ["sow"] = "sơ",
        ["vieejc"] = "việc",
        ["laamf"] = "làm",
        ["truowfng"] = "trường",
        ["ddawng"] = "đăng",
        ["kyf"] = "kỳ",
        ["nhaajn"] = "nhận",
        ["muoons"] = "muốn",
        ["hoir"] = "hỏi",
        ["trinhf"] = "trình",
        ["nghieepj"] = "nghiệp",
    };

    private static readonly HashSet<string> EnglishTechSkipSet = new(StringComparer.OrdinalIgnoreCase)
    {
        "offer", "proof", "google", "good", "book", "tool", "pool", "boot", "root", "need", "week",
        "deep", "keep", "meet", "free", "tree", "feed", "seed", "screen", "green", "speed", "class",
        "pass", "staff", "address", "access", "success", "process", "express", "session", "error",
        "issue", "issuer", "arrow", "array", "coffee", "cookie", "follow", "allow", "yellow", "footer",
        "header", "button", "bottom", "buffer", "commit", "common", "connect", "current", "effect",
        "effort", "fresher", "github", "gitlab", "hidden", "hybrid", "intern", "letter", "logger",
        "mapper", "matter", "member", "mentor", "method", "middle", "offset", "office", "offline",
        "online", "onsite", "option", "passed", "period", "please", "portal", "prefix", "pretty",
        "prompt", "public", "python", "qdrant", "record", "remote", "render", "report", "resume",
        "return", "review", "revoke", "rubric", "runner", "salary", "sample", "schema", "school",
        "script", "scroll", "search", "second", "secret", "select", "sender", "senior", "server",
        "shadow", "shield", "should", "signal", "simple", "single", "skills", "slider", "smooth",
        "social", "socket", "source", "speech", "spring", "sprint", "square", "stable", "static",
        "status", "steady", "stream", "street", "stress", "strict", "string", "stripe", "strong",
        "studio", "submit", "subtle", "summer", "sunday", "supply", "survey", "switch", "symbol",
        "syntax", "system", "tablet", "talent", "target", "thanks", "theory", "thesis", "thread",
        "ticket", "tiktok", "toggle", "toward", "travel", "trends", "triple", "tunnel", "typing",
        "unique", "unless", "unlike", "unlock", "update", "upload", "urgent", "useful", "vacuum",
        "valley", "vector", "vendor", "verify", "versus", "viewer", "vision", "visual", "volume",
        "wallet", "weekly", "weight", "widget", "window", "winner", "winter", "wisdom", "within",
        "wizard", "wonder", "worker", "writer"
    };

    private static readonly string[] SmallTalkPhrases =
    [
        "toi buon", "minh buon", "em buon", "buon qua", "chan qua", "met qua", "met moi",
        "stress", "ap luc", "lo lang", "so rot", "so truot", "so phong van", "nan qua",
        "huhu", "haha", "hehe", "co don", "hoi hop", "khong vui", "khoe khong",
        "ban co khoe khong", "ke chuyen", "tam su"
    ];

    private static readonly string[] SpecificDomainKeywords =
    [
        "dieu kien", "tin chi", "cong ty", "doanh nghiep", "tuyen dung", "diem", "ho so",
        "nhat ky", "bao cao", "chung nhan", "blockchain", "offer", "mentor", "rubric",
        "giang vien", "gia vang", "thoi tiet", "dang ky", "ung tuyen", "de xuat", "goi y",
        "luong", "phu cap", "xac minh"
    ];

    private static readonly string[] GreetingExact =
        ["xin chao", "chao", "chao ban", "chao tro ly", "chao bot", "hello", "hi", "hey", "alo", "chao buoi sang", "chao buoi chieu", "chao buoi toi"];

    private static readonly string[] ThanksExact =
        ["cam on", "cam on ban", "cam on nha", "cam on nhieu", "thank", "thanks", "thank you", "ok cam on", "tuyet voi", "da hieu", "ro roi"];

    private static readonly string[] CapabilityPhrases =
        ["ban lam duoc gi", "ban giup duoc gi", "ban co the giup gi", "ban la ai", "gioi thieu ve ban", "huong dan dung chatbot", "hoi gi duoc"];

    private static readonly string[] FollowUpStarters =
        ["con ", "the con ", "vay con ", "vay ", "the ", "con ve ", "them ve ", "chi tiet hon", "cu the hon", "thi sao", "nhu the nao", "khi nao", "bao nhieu", "o dau", "so sanh", "cong ty nao", "yeu cau gi", "phu cap"];

    /// <summary>Chuẩn hóa tiếng Việt gõ tắt, telex thô và tiếng lóng sinh viên (giữ nguyên số/mã kỹ thuật).</summary>
    public static string NormalizeCasualVietnamese(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        return WordSegmentRegex().Replace(raw, m =>
        {
            var tok = m.Value;
            var lower = tok.ToLowerInvariant();
            if (CasualTokenMap.TryGetValue(lower, out var casual)) return casual;
            if (TelexTypoMap.TryGetValue(lower, out var typo)) return typo;
            var decoded = DecodeTelexToken(lower);
            if (!string.Equals(decoded, lower, StringComparison.Ordinal))
            {
                if (CasualTokenMap.TryGetValue(decoded, out var mappedAfterDecode)) return mappedAfterDecode;
                return decoded;
            }
            return tok;
        });
    }

    private static string DecodeTelexToken(string lower)
    {
        if (lower.Length < 3 || EnglishTechSkipSet.Contains(lower) || lower.Any(char.IsDigit))
            return lower;

        var hasTelexModifier = lower.Contains("uw", StringComparison.Ordinal)
            || lower.Contains("ow", StringComparison.Ordinal)
            || lower.Contains("aw", StringComparison.Ordinal)
            || lower.Contains("aa", StringComparison.Ordinal)
            || lower.Contains("ee", StringComparison.Ordinal)
            || lower.Contains("oo", StringComparison.Ordinal);
        var hasDd = lower.StartsWith("dd", StringComparison.Ordinal);
        var hasImpossibleCodaTone = ImpossibleCodaToneRegex().IsMatch(lower);

        if (!hasTelexModifier && !hasImpossibleCodaTone && !hasDd)
            return lower;
        if (hasDd && !hasTelexModifier && !hasImpossibleCodaTone && !"fsrxj".Contains(lower[^1]))
            return lower;

        var s = lower;
        if (hasDd) s = "đ" + s[2..];
        s = s.Replace("uw", "u", StringComparison.Ordinal)
             .Replace("ow", "o", StringComparison.Ordinal)
             .Replace("aw", "a", StringComparison.Ordinal)
             .Replace("aa", "a", StringComparison.Ordinal)
             .Replace("ee", "e", StringComparison.Ordinal)
             .Replace("oo", "o", StringComparison.Ordinal);

        if (s.Length >= 3 && (hasImpossibleCodaTone || (hasTelexModifier && "fsrxj".Contains(s[^1])) || (hasDd && "frxj".Contains(s[^1]))))
        {
            if ("frxj".Contains(s[^1]) || (s[^1] == 's' && hasTelexModifier))
                s = s[..^1];
        }
        return s;
    }

    public static ChatIntent DetectIntent(string question)
    {
        var normalized = NormalizeCasualVietnamese(question);
        var f = VietnameseText.Fold(normalized).Trim();
        var clean = PunctRegex().Replace(f, " ").Trim();
        if (clean.Length == 0) return ChatIntent.Question;
        if (GreetingExact.Any(g => clean == g || (clean.StartsWith(g + " ", StringComparison.Ordinal) && clean.Length <= 24)))
            return ChatIntent.Greeting;
        if (ThanksExact.Any(t => clean == t || (clean.StartsWith(t + " ", StringComparison.Ordinal) && clean.Length <= 28)))
            return ChatIntent.Thanks;
        if (CapabilityPhrases.Any(p => clean.Contains(p, StringComparison.Ordinal)))
            return ChatIntent.Capabilities;
        if (SmallTalkPhrases.Any(p => clean.Contains(p, StringComparison.Ordinal)) &&
            !SpecificDomainKeywords.Any(k => clean.Contains(k, StringComparison.Ordinal)))
            return ChatIntent.SmallTalk;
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
        var normalizedQ = NormalizeCasualVietnamese(question);
        var normalizedPrev = string.IsNullOrWhiteSpace(previousUserQuestion) ? null : NormalizeCasualVietnamese(previousUserQuestion);
        var (effective, rewritten) = RewriteFollowUp(normalizedQ, normalizedPrev);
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

        // Bổ sung cụm 2-3 âm tiết liên tiếp trong câu hỏi đã chuẩn hóa làm cụm khóa ưu tiên.
        var rawTokens = VietnameseText.Tokenize(normalizedQ);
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

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex WordSegmentRegex();

    [GeneratedRegex(@"(?:nh|ng|[nmtcp])[frxj]$")]
    private static partial Regex ImpossibleCodaToneRegex();
}
