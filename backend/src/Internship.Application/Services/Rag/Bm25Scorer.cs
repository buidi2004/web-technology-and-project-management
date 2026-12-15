namespace Internship.Application.Services.Rag;

public sealed record Bm25Document(Guid ChunkId, string Title, string? Section, string Content);

/// <summary>
/// Chấm điểm Okapi BM25 (k1 = 1.5, b = 0.75) cho tiếng Việt:
/// ưu tiên tiêu đề (×2.2), tiêu đề mục (×1.5), bigram âm tiết (×1.4) và phân biệt từ khóa gốc (×1.0) với từ đồng nghĩa (×0.55).
/// </summary>
public static class Bm25Scorer
{
    private const double K1 = 1.5;
    private const double B = 0.75;

    public static Dictionary<Guid, double> Score(ExpandedQuery query, IReadOnlyList<Bm25Document> docs)
    {
        var scores = new Dictionary<Guid, double>(docs.Count);
        if (docs.Count == 0 || (query.CoreTokens.Count == 0 && query.SynonymTokens.Count == 0)) return scores;

        // Xây bag-of-features cho mỗi tài liệu (title/section được lặp có trọng số).
        var docTerms = new List<Dictionary<string, double>>(docs.Count);
        var docLens = new double[docs.Count];
        var df = new Dictionary<string, int>(StringComparer.Ordinal);

        for (var i = 0; i < docs.Count; i++)
        {
            var d = docs[i];
            var tf = new Dictionary<string, double>(StringComparer.Ordinal);
            AddWeighted(tf, d.Content, 1.0);
            AddWeighted(tf, d.Title, 2.2);
            if (!string.IsNullOrEmpty(d.Section)) AddWeighted(tf, d.Section, 1.5);

            docTerms.Add(tf);
            docLens[i] = Math.Max(1.0, tf.Values.Sum());
            foreach (var term in tf.Keys) df[term] = df.TryGetValue(term, out var c) ? c + 1 : 1;
        }

        var avgDl = docLens.Average();
        var n = docs.Count;

        // Tập truy vấn: từ khóa gốc + bigram gốc (1.0 / 1.4) + đồng nghĩa (0.55).
        var qWeights = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var t in query.CoreTokens) qWeights[t] = 1.0;
        for (var i = 0; i + 1 < query.CoreTokens.Count; i++)
            qWeights[query.CoreTokens[i] + "_" + query.CoreTokens[i + 1]] = 1.4;
        foreach (var s in query.SynonymTokens)
            if (!qWeights.ContainsKey(s)) qWeights[s] = 0.55;

        for (var i = 0; i < docs.Count; i++)
        {
            var tf = docTerms[i];
            var dl = docLens[i];
            double total = 0;
            foreach (var (term, qWeight) in qWeights)
            {
                if (!tf.TryGetValue(term, out var f) || f <= 0) continue;
                var docFreq = df.GetValueOrDefault(term, 0);
                var idf = Math.Log(1.0 + (n - docFreq + 0.5) / (docFreq + 0.5));
                var num = f * (K1 + 1.0);
                var den = f + K1 * (1.0 - B + B * (dl / avgDl));
                total += qWeight * idf * (num / den);
            }
            if (total > 0) scores[docs[i].ChunkId] = total;
        }
        return scores;
    }

    private static void AddWeighted(Dictionary<string, double> tf, string text, double weight)
    {
        foreach (var feat in VietnameseText.Features(text))
        {
            var w = feat.Contains('_') ? weight * 1.2 : weight;
            tf[feat] = tf.TryGetValue(feat, out var cur) ? cur + w : w;
        }
    }
}
