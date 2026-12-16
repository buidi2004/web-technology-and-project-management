using Internship.Application.Services.Rag;

namespace Internship.Application.UnitTests.Rag;

public class TextProcessingTests
{
    [Fact]
    public void Fold_removes_vietnamese_diacritics()
    {
        Assert.Equal("dieu kien tin chi dong thap", VietnameseText.Fold("Điều kiện TÍN CHỈ Đồng Tháp"));
    }

    [Fact]
    public void Tokenize_drops_stop_words_and_keeps_numbers()
    {
        var tokens = VietnameseText.Tokenize("Điều kiện TTTN là gì? Cần 110 tín chỉ");
        Assert.Contains("tttn", tokens);
        Assert.Contains("110", tokens);
        Assert.DoesNotContain("la", tokens);
        Assert.DoesNotContain("gi", tokens);
    }

    [Fact]
    public void Chunker_returns_empty_for_blank_text()
    {
        Assert.Empty(TextChunker.Split("   \n\n "));
    }

    [Fact]
    public void Chunker_keeps_short_document_in_one_chunk_with_heading_as_section()
    {
        var chunks = TextChunker.Split("# Điều 1. Điều kiện\nTTCS yêu cầu 70 tín chỉ.\n\n# Điều 2. Thời lượng\nTTCS kéo dài 6-8 tuần.");
        var c = Assert.Single(chunks);
        Assert.Equal("Điều 1. Điều kiện", c.Section);
        Assert.Contains("70 tín chỉ", c.Content);
        Assert.Contains("6-8 tuần", c.Content);
    }

    [Fact]
    public void Chunker_splits_long_document_within_limits_with_overlap()
    {
        var paragraphs = Enumerable.Range(1, 40).Select(i =>
            $"# Mục {i}. Nội dung số {i}\nĐây là đoạn văn thứ {i} mô tả quy định thực tập chi tiết, gồm nhiều câu để kiểm tra việc chia đoạn. Sinh viên cần đọc kỹ quy định số {i} trước khi đăng ký.");
        var text = string.Join("\n\n", paragraphs);

        var chunks = TextChunker.Split(text, targetChars: 800, maxChars: 1000, overlapChars: 120);

        Assert.True(chunks.Count > 3);
        Assert.All(chunks, c => Assert.True(c.Content.Length <= 1000 + 200, $"chunk {c.Index} dài {c.Content.Length}"));
        Assert.Equal(Enumerable.Range(0, chunks.Count), chunks.Select(c => c.Index));
        Assert.All(chunks, c => Assert.False(string.IsNullOrWhiteSpace(c.Section)));
        // Gối đầu: đoạn sau chứa phần cuối của đoạn trước.
        var tail = chunks[0].Content[^40..];
        Assert.Contains(tail.Trim()[..20], chunks[1].Content);
    }

    [Fact]
    public void Chunker_splits_single_huge_paragraph_by_sentences()
    {
        var text = string.Join(" ", Enumerable.Range(1, 200).Select(i => $"Câu số {i} nói về quy chế thực tập."));
        var chunks = TextChunker.Split(text, targetChars: 500, maxChars: 700, overlapChars: 50);
        Assert.True(chunks.Count >= 5);
        Assert.All(chunks, c => Assert.True(c.Content.Length <= 700 + 60));
    }

    [Fact]
    public void Local_embedding_is_normalized_deterministic_and_semantic_enough()
    {
        var e = new LocalHashingEmbeddingProvider(512);
        var a = e.Embed("Điều kiện tín chỉ để đăng ký thực tập tốt nghiệp");
        var b = e.Embed("Thực tập tốt nghiệp yêu cầu bao nhiêu tín chỉ?");
        var c = e.Embed("Cách xác minh chứng nhận blockchain bằng mã QR");

        Assert.Equal(512, a.Length);
        Assert.Equal(1.0, Math.Sqrt(a.Sum(x => (double)x * x)), 3);
        Assert.Equal(a, e.Embed("Điều kiện tín chỉ để đăng ký thực tập tốt nghiệp"));
        Assert.True(VectorMath.Cosine(a, b) > VectorMath.Cosine(a, c));
        Assert.Equal("local-hash-v2-512", e.Model);
        Assert.Equal(512, e.Dimensions);
    }

    [Fact]
    public void Query_expander_detects_intents_expands_synonyms_and_rewrites_followups()
    {
        Assert.Equal(ChatIntent.Greeting, QueryExpander.DetectIntent("Xin chào!"));
        Assert.Equal(ChatIntent.Thanks, QueryExpander.DetectIntent("Cảm ơn bạn nhiều"));
        Assert.Equal(ChatIntent.Capabilities, QueryExpander.DetectIntent("Bạn làm được gì?"));
        Assert.Equal(ChatIntent.Question, QueryExpander.DetectIntent("Điều kiện TTTN là gì?"));

        var exp = QueryExpander.Expand("NTD gửi Offer bao lâu?");
        Assert.Contains("offer", exp.CoreTokens);
        Assert.Contains("doanh", exp.SynonymTokens);
        Assert.Contains("de nghi nhan thuc tap", exp.KeyPhrases);

        var (rewritten, flag) = QueryExpander.RewriteFollowUp("Còn TTTN thì sao?", "Điều kiện tín chỉ TTCS là gì?");
        Assert.True(flag);
        Assert.Contains("dieu", VietnameseText.Fold(rewritten));
        Assert.Contains("tttn", VietnameseText.Fold(rewritten));
    }

    [Fact]
    public void Bm25_ranks_title_and_synonym_matches_highest()
    {
        var d1 = new Bm25Document(Guid.NewGuid(), "Hướng dẫn Nhà tuyển dụng gửi Offer", "3. Thời hạn Offer", "Đề nghị nhận thực tập có hiệu lực 72 giờ.");
        var d2 = new Bm25Document(Guid.NewGuid(), "Quy chế Blockchain", "1. Xác minh QR", "Quét mã QR để đối chiếu SHA-256 trên Polygon Amoy.");
        var scores = Bm25Scorer.Score(QueryExpander.Expand("Hạn phản hồi đề nghị thực tập NTD?"), [d1, d2]);
        Assert.True(scores.GetValueOrDefault(d1.ChunkId) > scores.GetValueOrDefault(d2.ChunkId));
    }

    [Fact]
    public void Query_cache_invalidates_immediately_on_version_bump()
    {
        var cache = new RagQueryCache();
        List<RetrievedChunk> sample = [new(Guid.NewGuid(), Guid.NewGuid(), "T", "FAQ", null, "C", 0.9)];
        cache.Set("k1", sample, "qdrant", 60);
        Assert.True(cache.TryGet("k1", out var hit, out var backend));
        Assert.Single(hit);
        Assert.Equal("qdrant", backend);

        cache.Invalidate();
        Assert.False(cache.TryGet("k1", out _, out _));
        Assert.True(cache.Stats().Hits >= 1 && cache.Stats().Misses >= 1);
    }

    [Fact]
    public void Vector_bytes_roundtrip()
    {
        float[] v = [0.1f, -2.5f, 3.25f];
        Assert.Equal(v, VectorMath.FromBytes(VectorMath.ToBytes(v)));
        Assert.Empty(VectorMath.FromBytes([1, 2, 3]));
        Assert.Equal(0, VectorMath.Cosine(v, [1f, 2f]));
    }

    [Fact]
    public void Query_expander_normalizes_slang_abbreviations_telex_and_smalltalk()
    {
        Assert.Equal(ChatIntent.SmallTalk, QueryExpander.DetectIntent("tui buoonf"));
        Assert.Equal(ChatIntent.SmallTalk, QueryExpander.DetectIntent("tui buồn"));
        Assert.Equal(ChatIntent.Question, QueryExpander.DetectIntent("Giá vàng hôm nay bao nhiêu một chỉ?"));

        var normAbbrev = QueryExpander.NormalizeCasualVietnamese("sv cntt dk tttn can bnh tc?");
        Assert.Contains("sinh viên", normAbbrev);
        Assert.Contains("công nghệ thông tin", normAbbrev);
        Assert.Contains("điều kiện đăng ký", normAbbrev);
        Assert.Contains("bao nhiêu", normAbbrev);
        Assert.Contains("tín chỉ", normAbbrev);

        var normKhmt = QueryExpander.NormalizeCasualVietnamese("tui sinh vien khmt");
        Assert.Contains("tôi", normKhmt);
        Assert.Contains("khoa học máy tính", normKhmt);

        // English/tech terms must not be corrupted by Telex decoding.
        var normTech = QueryExpander.NormalizeCasualVietnamese("cty remote offer google skills stress ko?");
        Assert.Contains("offer", normTech);
        Assert.Contains("google", normTech);
        Assert.Contains("skills", normTech);
        Assert.Contains("công ty", normTech);
        Assert.Contains("không", normTech);
    }
}
