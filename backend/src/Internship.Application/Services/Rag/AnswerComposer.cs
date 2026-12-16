using System.Text;
using Internship.Domain.Entities;

namespace Internship.Application.Services.Rag;

public sealed record PickedSentence(string Sentence, Guid DocumentId, string? Section, double Score);

public sealed record ComposedAnswer(string Text, IReadOnlyDictionary<Guid, IReadOnlyList<string>> SectionsByDocument);

/// <summary>
/// Tổng hợp câu trả lời tự nhiên, mạch lạc dựa trên dữ liệu thực tế & trích đoạn tài liệu (100% grounded):
/// - Chấm điểm câu bằng từ khóa gốc + từ đồng nghĩa + cụm khóa + số liệu, khử lặp ý giữa nhiều tài liệu (Jaccard).
/// - Diễn đạt tự nhiên theo ngữ cảnh (có mở đầu ngắn gọn, gộp thông tin hệ thống + quy chế mượt mà, gắn số nguồn [n]).
/// - Trả lời thân thiện cho câu chào hỏi, cảm ơn và giới thiệu khả năng theo đúng vai trò.
/// </summary>
public static class AnswerComposer
{
    public const string NoInfoMessage =
        "Hiện chưa có thông tin về nội dung này trong tài liệu chính thức của Khoa. Bạn vui lòng liên hệ Giáo vụ Khoa (Phòng Đào tạo) để được hướng dẫn chính xác nhé.";

    public static string GreetingFor(string role) => role switch
    {
        KbVisibility.Student => "Chào bạn! Mình là Trợ lý Thực tập dành cho Sinh viên. Bạn có thể hỏi mình về điều kiện tín chỉ TTCS/TTTN, trạng thái hồ sơ, hạn nộp nhật ký – báo cáo, tin tuyển dụng hoặc điểm và chứng nhận số của bạn.",
        KbVisibility.Lecturer => "Kính chào Thầy/Cô! Mình là Trợ lý Thực tập dành cho Giảng viên. Thầy/Cô có thể tra cứu danh sách sinh viên hướng dẫn/phản biện, cảnh báo chậm tiến độ (BR-24), nhật ký – báo cáo chờ duyệt và rubric chấm điểm.",
        KbVisibility.CompanyMember => "Xin chào Quý Doanh nghiệp! Mình là Trợ lý dành cho Nhà tuyển dụng và Mentor. Anh/Chị có thể hỏi nhanh về tình hình tin tuyển dụng, ứng viên, hạn Offer 72 giờ, thực tập sinh chưa gán Mentor, xác nhận nhật ký hay quy trình đánh giá cuối kỳ.",
        KbVisibility.Admin => "Xin chào Giáo vụ! Mình có thể hỗ trợ tra cứu thống kê hồ sơ/doanh nghiệp/tin chờ duyệt, tình trạng chứng nhận Blockchain & ví ISSUER_ROLE cũng như toàn bộ kho quy chế của Khoa.",
        _ => "Xin chào! Mình là Trợ lý ảo Cổng Thực tập số – Trường Đại học Đồng Tháp. Bạn có thể hỏi về các đợt đang mở, tin tuyển dụng công khai, điều kiện thực tập, quy trình hợp tác doanh nghiệp hoặc cách xác minh chứng nhận QR trên Blockchain."
    };

    public static string ThanksFor(string role) => role switch
    {
        KbVisibility.Lecturer => "Rất hân hạnh hỗ trợ Thầy/Cô! Nếu cần tra cứu thêm tiến độ sinh viên hoặc biểu mẫu chấm điểm, Thầy/Cô cứ nhắn mình nhé.",
        KbVisibility.CompanyMember => "Rất vui được đồng hành cùng Quý Doanh nghiệp! Nếu cần kiểm tra thêm ứng viên, hướng dẫn Mentor hay xác minh chứng nhận thực tập, Anh/Chị cứ hỏi tiếp nhé.",
        _ => "Không có chi ạ! Nếu bạn còn thắc mắc nào về quy chế, hồ sơ hay chứng nhận thực tập, cứ hỏi mình bất cứ lúc nào nhé."
    };

    public static string SmallTalkFor(string role, string normalizedQuestion)
    {
        var q = VietnameseText.Fold(normalizedQuestion);
        if (VietnameseText.HasAny(q, "buon", "chan", "met", "nan", "huhu", "co don", "khong vui"))
        {
            return role == KbVisibility.Student
                ? "Mình hiểu cảm giác áp lực khi chuẩn bị hoặc đi thực tập — đừng quá lo nhé! Bạn cứ hít thở sâu một chút rồi nhắn mình biết bạn đang vướng ở đâu (chọn công ty, viết CV, phỏng vấn hay hạn nộp nhật ký/báo cáo), mình sẽ hỗ trợ bạn từng bước."
                : "Nghe có vẻ bạn đang hơi mệt hoặc áp lực rồi — cố gắng nghỉ ngơi một chút nhé! Nếu bạn đang lo về kỳ thực tập, tìm công ty phù hợp hoặc chuẩn bị CV/phỏng vấn, cứ nhắn ngành học của bạn để mình gợi ý ngay cho bạn.";
        }
        if (VietnameseText.HasAny(q, "lo lang", "ap luc", "stress", "so rot", "so truot", "so phong van", "hoi hop"))
        {
            return "Đừng quá căng thẳng nhé! Bạn có thể cho mình biết ngành học hoặc câu hỏi bạn đang lo (điều kiện tín chỉ, chọn doanh nghiệp hay câu hỏi phỏng vấn), mình sẽ gợi ý lộ trình và tài liệu chuẩn của Khoa để bạn tự tin hơn.";
        }
        return "Mình luôn sẵn sàng lắng nghe và hỗ trợ bạn! Nếu cần gợi ý công ty thực tập theo ngành, xem điều kiện tín chỉ hay hướng dẫn viết báo cáo, bạn cứ nhắn tự nhiên nhé.";
    }

    public static ComposedAnswer Compose(
        string question,
        IReadOnlyList<RetrievedChunk> chunks,
        IReadOnlyList<BusinessFact> facts,
        IReadOnlyDictionary<Guid, int> citationIndexByDocument,
        IReadOnlyDictionary<string, int> citationIndexBySource,
        string role = KbVisibility.Guest,
        ExpandedQuery? expanded = null)
    {
        var exp = expanded ?? QueryExpander.Expand(question);
        var sb = new StringBuilder();
        var maxSentences = facts.Count > 0 ? 3 : 4;
        var picked = PickSentences(exp, chunks, maxSentences);
        var sections = new Dictionary<Guid, IReadOnlyList<string>>();

        if (facts.Count > 0)
        {
            if (facts.Count == 1)
            {
                var f = facts[0];
                sb.Append(EnsurePeriod(f.Text)).Append(Tag(citationIndexBySource, f.Source));
            }
            else
            {
                sb.AppendLine(LiveIntroFor(role));
                foreach (var f in facts)
                    sb.Append("• ").Append(EnsurePeriod(f.Text)).Append(Tag(citationIndexBySource, f.Source)).AppendLine();
            }
        }

        if (picked.Count > 0)
        {
            if (sb.Length > 0)
            {
                sb.AppendLine().AppendLine();
                sb.AppendLine(facts.Count > 0 ? "Về quy định liên quan trong tài liệu chính thức:" : "");
            }

            if (picked.Count == 1 && facts.Count == 0)
            {
                var p = picked[0];
                sb.Append(EnsurePeriod(p.Sentence)).Append(Tag(citationIndexByDocument, p.DocumentId));
            }
            else if (picked.Count == 2 && facts.Count == 0)
            {
                sb.Append(EnsurePeriod(picked[0].Sentence)).Append(Tag(citationIndexByDocument, picked[0].DocumentId))
                  .Append(' ')
                  .Append(EnsurePeriod(picked[1].Sentence)).Append(Tag(citationIndexByDocument, picked[1].DocumentId));
            }
            else
            {
                if (facts.Count == 0) sb.AppendLine(DocIntroFor(question, role));
                foreach (var p in picked)
                    sb.Append("• ").Append(EnsurePeriod(p.Sentence)).Append(Tag(citationIndexByDocument, p.DocumentId)).AppendLine();
            }

            foreach (var g in picked.GroupBy(p => p.DocumentId))
                sections[g.Key] = g.Select(p => p.Section).OfType<string>().Distinct().ToList();
        }

        return new ComposedAnswer(sb.Length == 0 ? NoInfoMessage : sb.ToString().Trim(), sections);
    }

    /// <summary>Gợi ý 2–3 câu hỏi nối tiếp tự nhiên dựa trên vai trò và chủ đề vừa trả lời.</summary>
    public static IReadOnlyList<string> FollowUpsFor(string role, string question)
    {
        var q = VietnameseText.Fold(question);
        return role switch
        {
            KbVisibility.CompanyMember => q switch
            {
                _ when VietnameseText.HasAny(q, "offer", "de nghi", "ung vien", "phong van") =>
                    ["Nếu sinh viên hủy Offer thì xử lý sao?", "Thống kê tin đang tuyển và ứng viên?", "Cách mời Mentor đánh giá thực tập sinh?"],
                _ when VietnameseText.HasAny(q, "mentor", "nhat ky", "danh gia", "rubric", "cham") =>
                    ["Phiếu đánh giá cuối kỳ mở khi nào?", "Tiêu chí chấm điểm của doanh nghiệp?", "Muốn mở khóa phiếu đánh giá đã nộp?"],
                _ when VietnameseText.HasAny(q, "mst", "xac thuc", "dang ky", "nda", "hop tac") =>
                    ["Quy trình đăng tin tuyển dụng và duyệt tin?", "Chính sách bảo mật NDA khi tiếp nhận SV?", "Cách xác minh chứng nhận thực tập QR?"],
                _ => ["Tình hình tin tuyển dụng và ứng viên của DN?", "Thực tập sinh nào chưa gán Mentor?", "Hạn phản hồi Offer là bao lâu?"]
            },
            KbVisibility.Student => q switch
            {
                _ when VietnameseText.HasAny(q, "de xuat", "goi y", "cong ty", "tuyen dung", "phu cap", "remote", "doi tac") =>
                    ["Công ty nào làm Remote hoặc phụ cấp cao?", "Lộ trình kỹ năng và CV để ứng tuyển?", "Tôi có đủ điều kiện TTTN không?"],
                _ when VietnameseText.HasAny(q, "bao cao", "slide", "phan bien", "bao ve") =>
                    ["Cấu trúc 4 chương báo cáo nâng cao?", "Cách chuẩn bị slide bảo vệ phản biện?", "Rubric chấm điểm báo cáo & phản biện?"],
                _ when VietnameseText.HasAny(q, "dieu kien", "tin chi", "ttcs", "tttn") =>
                    ["Đề xuất công ty thực tập phù hợp với tôi?", "Đợt nào đang mở đăng ký?", "Cần chuẩn bị biểu mẫu gì khi tự liên hệ?"],
                _ when VietnameseText.HasAny(q, "nhat ky", "de cuong") =>
                    ["Cách viết báo cáo thực tập nâng cao?", "Công thức tính điểm TTCS và TTTN?", "Cách chuẩn bị CV và phỏng vấn?"],
                _ => ["Đề xuất công ty thực tập phù hợp với tôi?", "Tôi có đủ điều kiện TTTN không?", "Cách tải và chia sẻ chứng nhận QR?"]
            },
            KbVisibility.Lecturer => q switch
            {
                _ when VietnameseText.HasAny(q, "cham tien do", "nhat ky", "bao cao") =>
                    ["Có bao nhiêu nhật ký và báo cáo chờ duyệt?", "Rubric chấm điểm báo cáo & phản biện?", "Số lượng sinh viên tôi hướng dẫn?"],
                _ => ["Sinh viên nào đang chậm tiến độ?", "Hạn nộp báo cáo và chấm điểm của đợt?", "Quy định phân công GVHD và GVPB?"]
            },
            KbVisibility.Admin => q switch
            {
                _ when VietnameseText.HasAny(q, "chung nhan", "blockchain", "issuer", "thu hoi") =>
                    ["Cách quản lý ví ISSUER_ROLE?", "Điều kiện mở khóa điểm sau khi đã cấp chứng nhận?", "Thống kê hồ sơ chờ duyệt?"],
                _ => ["Thống kê hồ sơ chờ duyệt?", "Tình trạng chứng nhận Blockchain và ví phát hành?", "Quy trình duyệt doanh nghiệp mới?"]
            },
            _ => q switch
            {
                _ when VietnameseText.HasAny(q, "de xuat", "goi y", "cong ty", "tuyen dung", "phu cap", "remote", "doi tac") =>
                    ["Công ty nào tại Đồng Tháp hoặc Remote?", "Doanh nghiệp nào có phụ cấp cao?", "Cách chuẩn bị CV và phỏng vấn?"],
                _ when VietnameseText.HasAny(q, "bao cao", "slide", "phan bien", "bao ve") =>
                    ["Cấu trúc 4 chương báo cáo thực tập?", "Tiêu chí chấm điểm phản biện TTTN?", "Cách ẩn danh dữ liệu NDA trong báo cáo?"],
                _ when VietnameseText.HasAny(q, "xac minh", "qr", "blockchain", "chung nhan") =>
                    ["Chứng nhận bị thu hồi hiển thị thế nào?", "Đợt nào đang mở đăng ký?", "Doanh nghiệp đăng ký hợp tác thế nào?"],
                _ => ["Đề xuất công ty thực tập CNTT phù hợp?", "Điều kiện TTCS và TTTN là gì?", "Cách viết báo cáo thực tập nâng cao?"]
            }
        };
    }

    /// <summary>
    /// Chọn câu sát câu hỏi nhất (từ khóa gốc + đồng nghĩa + cụm khóa + số liệu + điểm chunk),
    /// khử các câu trùng/gần trùng ý (Jaccard ≥ 0.62) để câu trả lời cô đọng, không lặp.
    /// </summary>
    public static List<PickedSentence> PickSentences(ExpandedQuery query, IReadOnlyList<RetrievedChunk> chunks, int maxTotal)
    {
        if (chunks.Count == 0) return [];
        var coreSet = query.CoreTokens.ToHashSet(StringComparer.Ordinal);
        var synSet = query.SynonymTokens.ToHashSet(StringComparer.Ordinal);
        var queryNumbers = query.CoreTokens.Where(t => t.All(char.IsDigit)).ToHashSet(StringComparer.Ordinal);

        var candidates = new List<(PickedSentence P, HashSet<string> Tokens, int ChunkRank, int Order)>();
        PickedSentence? fallback = null;

        for (var rank = 0; rank < chunks.Count; rank++)
        {
            var c = chunks[rank];
            var heading = c.Section;
            var order = 0;
            foreach (var rawLine in c.Content.Replace("\r", "").Split('\n'))
            {
                var line = rawLine.Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith('#') || TextChunker.IsHeading(line))
                {
                    heading = line.TrimStart('#', ' ').Trim();
                    continue;
                }
                foreach (var s in VietnameseText.Sentences(line))
                {
                    order++;
                    if (s.Length < 18) continue;
                    var folded = VietnameseText.Fold(s);
                    var sTokens = VietnameseText.Tokenize(folded).ToHashSet(StringComparer.Ordinal);
                    if (sTokens.Count == 0) continue;

                    var headingFold = VietnameseText.Fold(heading);
                    double matchScore = 0;
                    foreach (var t in coreSet) if (sTokens.Contains(t)) matchScore += 1.0;
                    foreach (var t in synSet) if (sTokens.Contains(t)) matchScore += 0.55;
                    if (query.KeyPhrases.Any(p => folded.Contains(p, StringComparison.Ordinal))) matchScore += 1.4;
                    if (queryNumbers.Count > 0 && queryNumbers.Any(sTokens.Contains)) matchScore += 0.8;
                    if (coreSet.Any(t => t.Length >= 3 && headingFold.Contains(t, StringComparison.Ordinal))) matchScore += 0.45;

                    var picked = new PickedSentence(s, c.DocumentId, heading, matchScore / Math.Sqrt(sTokens.Count + 2) + c.Score * 1.15);
                    if (rank == 0) fallback ??= picked;
                    if (matchScore <= 0) continue;

                    candidates.Add((picked, sTokens, rank, order));
                }
            }
        }

        if (candidates.Count == 0) return fallback is null ? [] : [fallback];

        // Chọn câu điểm cao nhất, bỏ câu gần trùng ý (Jaccard >= 0.62) và tối đa 3 câu/tài liệu để đa dạng thông tin.
        var chosen = new List<(PickedSentence P, HashSet<string> Tokens, int ChunkRank, int Order)>();
        var perDoc = new Dictionary<Guid, int>();
        foreach (var cand in candidates.OrderByDescending(x => x.P.Score))
        {
            if (chosen.Count >= maxTotal) break;
            if (perDoc.GetValueOrDefault(cand.P.DocumentId) >= 3) continue;
            if (chosen.Any(x => Jaccard(x.Tokens, cand.Tokens) >= 0.62)) continue;
            chosen.Add(cand);
            perDoc[cand.P.DocumentId] = perDoc.GetValueOrDefault(cand.P.DocumentId) + 1;
        }

        return chosen
            .OrderBy(x => x.ChunkRank).ThenBy(x => x.Order)
            .Select(x => x.P)
            .ToList();
    }

    private static string LiveIntroFor(string role) => role switch
    {
        KbVisibility.CompanyMember => "Dựa trên dữ liệu doanh nghiệp của Anh/Chị trên hệ thống hiện tại:",
        KbVisibility.Lecturer => "Theo dữ liệu quản lý sinh viên của Thầy/Cô trên hệ thống:",
        KbVisibility.Admin => "Tình hình tổng hợp trên hệ thống hiện tại:",
        KbVisibility.Student => "Thông tin mới nhất từ hồ sơ của bạn:",
        _ => "Thông tin mới nhất trên hệ thống:"
    };

    private static string DocIntroFor(string question, string role)
    {
        var q = VietnameseText.Fold(question);
        if (VietnameseText.HasAny(q, "quy trinh", "cach ", "lam sao", "nhu the nao", "huong dan", "cac buoc"))
            return role == KbVisibility.CompanyMember ? "Anh/Chị thực hiện theo hướng dẫn sau:" : "Bạn thực hiện theo quy trình sau:";
        if (VietnameseText.HasAny(q, "dieu kien", "yeu cau", "quy dinh"))
            return "Theo quy chế chính thức của Khoa, các yêu cầu gồm:";
        if (VietnameseText.HasAny(q, "diem", "cong thuc", "rubric", "tieu chi"))
            return "Về cách tính điểm và tiêu chí đánh giá:";
        return "Theo tài liệu chính thức của Khoa:";
    }

    private static double Jaccard(HashSet<string> a, HashSet<string> b)
    {
        var inter = a.Count(b.Contains);
        var union = a.Count + b.Count - inter;
        return union == 0 ? 0 : (double)inter / union;
    }

    private static string Tag<TKey>(IReadOnlyDictionary<TKey, int> map, TKey key) where TKey : notnull =>
        map.TryGetValue(key, out var n) ? $" [{n}]" : "";

    private static string EnsurePeriod(string s) => s.Length > 0 && ".!?:;".Contains(s[^1]) ? s : s + ".";
}
