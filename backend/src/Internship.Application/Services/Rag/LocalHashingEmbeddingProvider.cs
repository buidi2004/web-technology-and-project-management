using Internship.Application.Abstractions;

namespace Internship.Application.Services.Rag;

/// <summary>
/// Embedding cục bộ v2 bằng feature hashing đa cấp:
/// unigram + bigram âm tiết tiếng Việt + character 4-gram (chịu lỗi gõ/biến thể) + mở rộng từ đồng nghĩa chuyên ngành,
/// trọng số sublinear 1+log(tf), chuẩn hóa L2. Chạy offline miễn phí; có thể đổi sang OpenAI-compatible qua cấu hình.
/// </summary>
public sealed class LocalHashingEmbeddingProvider(int dimensions = 1024) : IEmbeddingProvider
{
    private readonly int _dim = Math.Clamp(dimensions, 64, 8192);

    public string Model => $"local-hash-v2-{_dim}";
    public int Dimensions => _dim;

    public Task<float[][]> EmbedAsync(IReadOnlyList<string> texts, CancellationToken ct = default) =>
        Task.FromResult(texts.Select(Embed).ToArray());

    public float[] Embed(string text)
    {
        var counts = new Dictionary<string, (int Count, float Mult)>(StringComparer.Ordinal);
        void Add(string key, float mult)
        {
            counts[key] = counts.TryGetValue(key, out var cur) ? (cur.Count + 1, Math.Max(cur.Mult, mult)) : (1, mult);
        }

        var tokens = VietnameseText.Tokenize(text);
        for (var i = 0; i < tokens.Count; i++)
        {
            var t = tokens[i];
            Add(t, 1.0f);
            if (i + 1 < tokens.Count) Add(t + "_" + tokens[i + 1], 1.6f);
            // Character 4-grams cho từ >= 5 ký tự giúp khớp từ gần giống / tiếng Anh (blockchain, certificate, interview...).
            if (t.Length >= 5)
                for (var j = 0; j + 4 <= t.Length; j++)
                    Add("c:" + t.Substring(j, 4), 0.35f);
        }

        var v = new float[_dim];
        foreach (var (feature, (tf, mult)) in counts)
        {
            var h = Fnv1a64(feature);
            var idx = (int)(h % (ulong)_dim);
            var sign = (h >> 63) == 0 ? 1f : -1f;
            var weight = (float)(1.0 + Math.Log(tf)) * mult;
            v[idx] += sign * weight;
        }
        return VectorMath.Normalize(v);
    }

    private static ulong Fnv1a64(string s)
    {
        const ulong offset = 14695981039346656037UL, prime = 1099511628211UL;
        var h = offset;
        foreach (var ch in s)
        {
            h ^= ch;
            h *= prime;
        }
        return h;
    }
}
