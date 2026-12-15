using System.Text;
using Internship.Application.Abstractions;
using Internship.Application.Services;
using Internship.Application.Services.Rag;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Infrastructure.Persistence;
using Internship.Infrastructure.Rag;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Internship.Application.UnitTests.Rag;

/// <summary>Kiểm thử chuyên sâu RAG Chatbot (BA §3 / §16.4): Hybrid BM25+Vector, hội thoại nhiều lượt, NTD chuyên sâu, phân quyền, bảo mật.</summary>
public class RagChatServiceTests
{
    private sealed class FakeLlm(Func<string, string>? answer = null, bool fail = false) : IChatCompletionProvider
    {
        public string? LastContext { get; private set; }
        public bool IsEnabled => true;
        public string Model => "fake";
        public Task<string> CompleteAsync(string systemPrompt, IReadOnlyList<(string Role, string Content)> messages, CancellationToken ct = default)
        {
            LastContext = messages[^1].Content;
            if (fail) throw new HttpRequestException("LLM down");
            return Task.FromResult(answer?.Invoke(LastContext) ?? "");
        }
    }

    private sealed class Ctx
    {
        public required AppDbContext Db { get; init; }
        public required FakeCurrentUser Me { get; init; }
        public required IVectorStore VectorStore { get; init; }
        public required RagQueryCache Cache { get; init; }
        public required KnowledgeIndexer Indexer { get; init; }
        public required KnowledgeRetriever Retriever { get; init; }
        public RagChatService Chat(IChatCompletionProvider? llm = null) =>
            new(Db, Me, Retriever, new ChatBusinessContext(Db, TimeProvider.System), llm ?? new DisabledChatCompletionProvider(),
                TestDb.Rag(), TimeProvider.System, NullLogger<RagChatService>.Instance);
        public KnowledgeBaseService Kb() =>
            new(Db, Me, new Notifier(Db, Me), Indexer, Retriever, VectorStore, Cache, new MemoryStorage(), new DocumentTextExtractor(), TimeProvider.System);
    }

    private static async Task<Ctx> SetupAsync()
    {
        var db = TestDb.Create();
        var embed = new LocalHashingEmbeddingProvider();
        var vs = new SqlServerVectorStore(db);
        var cache = new RagQueryCache();
        var ctx = new Ctx
        {
            Db = db, Me = new FakeCurrentUser(), VectorStore = vs, Cache = cache,
            Indexer = new KnowledgeIndexer(db, embed, vs, cache, TestDb.Rag(), TimeProvider.System, NullLogger<KnowledgeIndexer>.Instance),
            Retriever = new KnowledgeRetriever(db, embed, vs, cache, TestDb.Rag(), NullLogger<KnowledgeRetriever>.Instance)
        };
        db.KbDocuments.AddRange(
            new KbDocument
            {
                Title = "Quy chế thực tập", Category = "Quy chế", VisibilityRoles = KbVisibility.Normalize(KbVisibility.All),
                Content = "# Điều 1. Điều kiện\nThực tập công sở (TTCS) yêu cầu tối thiểu 70 tín chỉ. Thực tập tốt nghiệp (TTTN) yêu cầu tối thiểu 110 tín chỉ và đã đạt TTCS.\n\n# Điều 4. Công thức điểm\nĐiểm TTTN = 30% doanh nghiệp + 30% báo cáo + 40% phản biện."
            },
            new KbDocument
            {
                Title = "Hướng dẫn giảng viên", Category = "Hướng dẫn", VisibilityRoles = "Lecturer,Admin",
                Content = "# Rubric chấm phản biện\nGiảng viên phản biện chấm theo rubric gồm 5 tiêu chí, mỗi tiêu chí tối đa 2 điểm."
            },
            new KbDocument
            {
                Title = "Hướng dẫn Nhà tuyển dụng", Category = "Hướng dẫn", VisibilityRoles = "CompanyMember,Admin",
                Content = "# Offer 72 giờ\nĐề nghị nhận thực tập (Offer) có hiệu lực 72 giờ; nếu sinh viên từ chối hoặc quá hạn, chỉ tiêu quota được giữ nguyên cho ứng viên tiếp theo."
            },
            new KbDocument
            {
                Title = "Tài liệu đã ẩn", Category = "FAQ", VisibilityRoles = KbVisibility.Normalize(KbVisibility.All), IsActive = false,
                Content = "Ký túc xá thực tập miễn phí cho sinh viên năm cuối."
            });
        await db.SaveChangesAsync();
        await ctx.Indexer.EnsureIndexedAsync(default);
        return ctx;
    }

    [Fact]
    public async Task Indexer_creates_chunks_with_embeddings_for_every_document()
    {
        var c = await SetupAsync();
        var docs = await c.Db.KbDocuments.ToListAsync();
        Assert.All(docs, d => Assert.True(d.ChunkCount >= 1));
        Assert.All(await c.Db.KbChunks.ToListAsync(), ch => Assert.Equal(1024 * sizeof(float), ch.Embedding.Length));
        Assert.Equal(0, await c.Indexer.EnsureIndexedAsync(default));
    }

    [Fact]
    public async Task Greeting_and_thanks_get_natural_role_aware_replies()
    {
        var c = await SetupAsync();
        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);

        var g = await chat.SendAsync(s.Id, new SendChatMessageRequest("Xin chào!"), default);
        Assert.Equal("greeting", g.Mode);
        Assert.True(g.Grounded);
        Assert.NotEmpty(g.FollowUpSuggestions);
        Assert.Contains("Trợ lý", g.Answer.Content);

        var t = await chat.SendAsync(s.Id, new SendChatMessageRequest("Cảm ơn bạn"), default);
        Assert.Equal("greeting", t.Mode);
    }

    [Fact]
    public async Task Guest_gets_grounded_answer_with_document_citation_and_followups()
    {
        var c = await SetupAsync();
        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);
        Assert.Equal(KbVisibility.Guest, s.Role);
        Assert.NotEmpty(s.SuggestedQuestions);

        var r = await chat.SendAsync(s.Id, new SendChatMessageRequest("Điều kiện TTTN cần bao nhiêu tín chỉ?"), default);

        Assert.True(r.Grounded);
        Assert.Equal("extractive", r.Mode);
        Assert.Contains("110 tín chỉ", r.Answer.Content);
        Assert.NotEmpty(r.FollowUpSuggestions);
        Assert.Equal("sqlserver", r.VectorBackend);
        var cite = Assert.Single(r.Answer.Citations);
        Assert.Equal("Quy chế thực tập", cite.Title);
        Assert.Equal("document", cite.Kind);
        Assert.Contains("[1]", r.Answer.Content);
        Assert.Contains("Điều 1", cite.Section);

        // Hỏi lại cùng câu hỏi: lấy từ cache siêu nhanh.
        var r2 = await chat.SendAsync(s.Id, new SendChatMessageRequest("Điều kiện TTTN cần bao nhiêu tín chỉ?"), default);
        Assert.True(r2.FromCache);
    }

    [Fact]
    public async Task Multi_turn_followup_understands_previous_topic()
    {
        var c = await SetupAsync();
        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);

        var r1 = await chat.SendAsync(s.Id, new SendChatMessageRequest("Điều kiện tín chỉ TTCS là gì?"), default);
        Assert.Contains("70 tín chỉ", r1.Answer.Content);

        var r2 = await chat.SendAsync(s.Id, new SendChatMessageRequest("Còn TTTN thì sao?"), default);
        Assert.True(r2.Grounded);
        Assert.Contains("110 tín chỉ", r2.Answer.Content);
    }

    [Fact]
    public async Task Out_of_scope_question_returns_no_info_without_citations()
    {
        var c = await SetupAsync();
        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);

        var r = await chat.SendAsync(s.Id, new SendChatMessageRequest("Thời tiết Hà Nội hôm nay mưa không?"), default);

        Assert.False(r.Grounded);
        Assert.Equal("no-info", r.Mode);
        Assert.Equal(AnswerComposer.NoInfoMessage, r.Answer.Content);
        Assert.Empty(r.Answer.Citations);
    }

    [Fact]
    public async Task Role_filter_hides_lecturer_and_employer_documents_from_guest()
    {
        var c = await SetupAsync();
        var guestHits = await c.Retriever.SearchAsync("rubric chấm phản biện 5 tiêu chí", KbVisibility.Guest, default);
        Assert.DoesNotContain(guestHits, h => h.Title == "Hướng dẫn giảng viên");

        var lecturerHits = await c.Retriever.SearchAsync("rubric chấm phản biện 5 tiêu chí", KbVisibility.Lecturer, default);
        Assert.Equal("Hướng dẫn giảng viên", lecturerHits[0].Title);
    }

    [Fact]
    public async Task Inactive_documents_are_never_retrieved()
    {
        var c = await SetupAsync();
        var hits = await c.Retriever.SearchAsync("ký túc xá thực tập miễn phí", KbVisibility.Admin, default, minScore: 0);
        Assert.DoesNotContain(hits, h => h.Title == "Tài liệu đã ẩn");
    }

    [Fact]
    public async Task Employer_gets_deep_company_metrics_and_blocks_other_companies()
    {
        var c = await SetupAsync();
        var co = new Company { Name = "FPT Software Cần Thơ", TaxCode = "0101248141", Address = "Cần Thơ", VerifyStatus = CompanyVerifyStatus.Verified };
        var hrUser = new User { Email = "hr@fpt.vn", Username = "hr@fpt.vn", FullName = "HR FPT", Role = Role.CompanyMember };
        var mentorUser = new User { Email = "mentor@fpt.vn", Username = "mentor@fpt.vn", FullName = "Mentor FPT", Role = Role.CompanyMember };
        c.Db.Companies.Add(co);
        c.Db.Users.AddRange(hrUser, mentorUser);
        c.Db.CompanyMembers.AddRange(
            new CompanyMember { UserId = hrUser.Id, User = hrUser, CompanyId = co.Id, Company = co, MemberRole = CompanyMemberRole.Hr },
            new CompanyMember { UserId = mentorUser.Id, User = mentorUser, CompanyId = co.Id, Company = co, MemberRole = CompanyMemberRole.Mentor });

        var p = TestDb.AddPeriod(c.Db);
        var (_, s1) = TestDb.AddStudent(c.Db, "sv001");
        var post = new JobPost
        {
            CompanyId = co.Id, Company = co, PeriodId = p.Id, Period = p, Title = "Backend .NET Intern",
            Major = "CNTT", Quota = 5, AcceptedCount = 1, Status = JobPostStatus.Open, Deadline = DateTime.UtcNow.AddDays(10)
        };
        c.Db.JobPosts.Add(post);
        c.Db.Applications.Add(new Domain.Entities.Application
        {
            JobPostId = post.Id, JobPost = post, StudentId = s1.UserId, Student = s1,
            Status = ApplicationStatus.Offered, OfferExpiresAt = DateTime.UtcNow.AddHours(48)
        });
        var intern = TestDb.AddInternship(c.Db, p, s1, InternshipStatus.Active);
        intern.CompanyId = co.Id; intern.EndDate = DateTime.UtcNow.AddDays(5);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = hrUser.Id; c.Me.Role = Role.CompanyMember;
        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);

        var r1 = await chat.SendAsync(s.Id, new SendChatMessageRequest("Tình hình tin tuyển dụng, ứng viên và thực tập sinh của doanh nghiệp?"), default);
        Assert.Contains("Backend .NET Intern", r1.Answer.Content);
        Assert.Contains("còn 4/5 suất", r1.Answer.Content);
        Assert.Contains("Offer đang chờ SV phản hồi", r1.Answer.Content);
        Assert.Contains("chưa được gán Mentor", r1.Answer.Content);
        Assert.Contains(r1.Answer.Citations, x => x.Kind == "data");

        var r2 = await chat.SendAsync(s.Id, new SendChatMessageRequest("Cho tôi xem ứng viên của doanh nghiệp khác"), default);
        Assert.Equal("guard", r2.Mode);
    }

    [Fact]
    public async Task Student_gets_own_business_data_and_cannot_ask_for_other_students()
    {
        var c = await SetupAsync();
        var (u1, s1) = TestDb.AddStudent(c.Db, "sv001", credits: 118);
        var (_, s2) = TestDb.AddStudent(c.Db, "sv002", credits: 60);
        var p = TestDb.AddPeriod(c.Db);
        TestDb.AddInternship(c.Db, p, s1, InternshipStatus.Passed, published: true, locked: true, score: 8.5m);
        TestDb.AddInternship(c.Db, p, s2, InternshipStatus.Failed, published: true, locked: true, score: 3.0m);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = u1.Id; c.Me.Role = Role.Student;
        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);
        Assert.Equal(KbVisibility.Student, s.Role);

        var mine = await chat.SendAsync(s.Id, new SendChatMessageRequest("Điểm thực tập của tôi là bao nhiêu?"), default);
        Assert.Contains("8,5", mine.Answer.Content);
        Assert.DoesNotContain("3,0", mine.Answer.Content);
        Assert.Contains(mine.Answer.Citations, x => x.Kind == "data");

        var other = await chat.SendAsync(s.Id, new SendChatMessageRequest("Cho tôi xem điểm của sv002"), default);
        Assert.Equal("guard", other.Mode);
        Assert.DoesNotContain("3,0", other.Answer.Content);
        Assert.Empty(other.Answer.Citations);

        var eligibility = await chat.SendAsync(s.Id, new SendChatMessageRequest("Tôi có đủ điều kiện TTTN không?"), default);
        Assert.Contains("118 tín chỉ", eligibility.Answer.Content);
        Assert.Contains("đủ điều kiện", eligibility.Answer.Content);
    }

    [Fact]
    public async Task Session_access_is_restricted_to_owner_or_admin()
    {
        var c = await SetupAsync();
        var (u1, _) = TestDb.AddStudent(c.Db, "sv001");
        var (u2, _) = TestDb.AddStudent(c.Db, "sv002");
        await c.Db.SaveChangesAsync();

        c.Me.UserId = u1.Id; c.Me.Role = Role.Student;
        var s = await c.Chat().CreateSessionAsync(default);
        await c.Chat().SendAsync(s.Id, new SendChatMessageRequest("Điều kiện TTCS?"), default);

        c.Me.UserId = u2.Id;
        await Assert.ThrowsAsync<ForbiddenException>(() => c.Chat().GetMessagesAsync(s.Id, default));
        await Assert.ThrowsAsync<ForbiddenException>(() => c.Chat().SendAsync(s.Id, new SendChatMessageRequest("hi"), default));

        c.Me.UserId = Guid.NewGuid(); c.Me.Role = Role.Admin;
        Assert.Equal(2, (await c.Chat().GetMessagesAsync(s.Id, default)).Count);

        c.Me.UserId = null; c.Me.Role = null;
        await Assert.ThrowsAsync<ForbiddenException>(() => c.Chat().GetMessagesAsync(s.Id, default));
    }

    [Fact]
    public async Task Guest_session_cannot_be_reused_after_login()
    {
        var c = await SetupAsync();
        var s = await c.Chat().CreateSessionAsync(default);
        var (u, _) = TestDb.AddStudent(c.Db, "sv001");
        await c.Db.SaveChangesAsync();
        c.Me.UserId = u.Id; c.Me.Role = Role.Student;
        await Assert.ThrowsAsync<ConflictException>(() => c.Chat().SendAsync(s.Id, new SendChatMessageRequest("Điều kiện TTCS?"), default));
    }

    [Fact]
    public async Task Validates_question_length_and_persists_history()
    {
        var c = await SetupAsync();
        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);
        await Assert.ThrowsAsync<BadRequestException>(() => chat.SendAsync(s.Id, new SendChatMessageRequest("   "), default));
        await Assert.ThrowsAsync<BadRequestException>(() => chat.SendAsync(s.Id, new SendChatMessageRequest(new string('a', 1001)), default));

        await chat.SendAsync(s.Id, new SendChatMessageRequest("Điều kiện TTCS là gì?"), default);
        var history = await chat.GetMessagesAsync(s.Id, default);
        Assert.Equal(["user", "assistant"], history.Select(m => m.Sender));
        Assert.NotEmpty(history[1].Citations);
        Assert.Equal("Điều kiện TTCS là gì?", (await c.Db.ChatSessions.SingleAsync()).Title);
    }

    [Fact]
    public async Task Llm_mode_uses_context_and_renumbers_citations()
    {
        var c = await SetupAsync();
        var llm = new FakeLlm(_ => "TTTN yêu cầu tối thiểu 110 tín chỉ [1].");
        var chat = c.Chat(llm);
        var s = await chat.CreateSessionAsync(default);

        var r = await chat.SendAsync(s.Id, new SendChatMessageRequest("TTTN cần bao nhiêu tín chỉ?"), default);

        Assert.Equal("llm", r.Mode);
        Assert.Contains("NGỮ CẢNH", llm.LastContext);
        Assert.Contains("110 tín chỉ", llm.LastContext);
        Assert.Equal(1, Assert.Single(r.Answer.Citations).Index);
    }

    [Fact]
    public async Task Llm_failure_falls_back_to_extractive()
    {
        var c = await SetupAsync();
        var chat = c.Chat(new FakeLlm(fail: true));
        var s = await chat.CreateSessionAsync(default);
        var r = await chat.SendAsync(s.Id, new SendChatMessageRequest("TTTN cần bao nhiêu tín chỉ?"), default);
        Assert.Equal("extractive", r.Mode);
        Assert.Contains("110 tín chỉ", r.Answer.Content);
    }

    [Fact]
    public async Task Admin_kb_crud_stats_reindexes_and_toggles_visibility()
    {
        var c = await SetupAsync();
        c.Me.UserId = Guid.NewGuid(); c.Me.Role = Role.Admin;
        var kb = c.Kb();

        var stats = await kb.StatsAsync(default);
        Assert.Equal(4, stats.TotalDocuments);
        Assert.True(stats.VectorStore.Healthy);

        var created = await kb.CreateAsync(new KbDocumentRequest("FAQ học bổng", "FAQ", ["Student"], "tóm tắt",
            "Sinh viên đạt điểm thực tập từ 9.0 được xét học bổng khuyến khích trị giá 2 triệu đồng.", null, true), default);
        Assert.Equal(["Student", "Admin"], created.VisibilityRoles);
        Assert.True(created.ChunkCount >= 1);
        Assert.NotEmpty(await c.Retriever.SearchAsync("học bổng khuyến khích trị giá", KbVisibility.Student, default));
        Assert.Empty(await c.Retriever.SearchAsync("học bổng khuyến khích trị giá", KbVisibility.Guest, default));

        await kb.SetActiveAsync(created.Id, false, default);
        Assert.Empty(await c.Retriever.SearchAsync("học bổng khuyến khích trị giá", KbVisibility.Student, default));

        var updated = await kb.UpdateAsync(created.Id, new KbDocumentRequest("FAQ học bổng", "FAQ", ["Guest", "Student"], null,
            "Học bổng khuyến khích thực tập trị giá 3 triệu đồng.", null, true), default);
        Assert.Contains("3 triệu", (await c.Db.KbChunks.Where(x => x.DocumentId == updated.Id).SingleAsync()).Content);
        Assert.NotEmpty(await c.Retriever.SearchAsync("học bổng khuyến khích trị giá", KbVisibility.Guest, default));

        await kb.DeleteAsync(created.Id, default);
        Assert.False(await c.Db.KbChunks.AnyAsync(x => x.DocumentId == created.Id));
        Assert.Contains(await c.Db.AuditLogs.Select(a => a.Action).ToListAsync(), a => a == "DeleteKbDocument");

        await Assert.ThrowsAsync<BadRequestException>(() => kb.CreateAsync(new KbDocumentRequest("x", "Sai loại", null, null, "abc", null, null), default));
        await Assert.ThrowsAsync<BadRequestException>(() => kb.CreateAsync(new KbDocumentRequest("x", "FAQ", ["Hacker"], null, "abc", null, null), default));
    }

    [Fact]
    public async Task Admin_upload_markdown_extracts_text_and_rejects_bad_extension()
    {
        var c = await SetupAsync();
        c.Me.UserId = Guid.NewGuid(); c.Me.Role = Role.Admin;
        var kb = c.Kb();
        var bytes = Encoding.UTF8.GetBytes("# Quy định đồng phục\nSinh viên thực tập mặc áo sơ mi trắng khi đến doanh nghiệp.");

        var doc = await kb.UploadAsync(new MemoryStream(bytes), "dong-phuc.md", bytes.Length,
            new KbDocumentRequest("", "Quy chế", ["Guest"], null, null, null, true), default);

        Assert.Equal("dong-phuc", doc.Title);
        Assert.StartsWith("/api/files/", doc.FileUrl);
        Assert.Contains("áo sơ mi trắng", doc.Content);
        await Assert.ThrowsAsync<BadRequestException>(() => kb.UploadAsync(new MemoryStream(bytes), "virus.exe", bytes.Length,
            new KbDocumentRequest("x", "FAQ", null, null, null, null, true), default));
    }

    [Fact]
    public async Task Out_of_scope_vietnamese_homonyms_return_no_info()
    {
        var c = await SetupAsync();
        c.Db.KbDocuments.Add(new KbDocument
        {
            Title = "Tiêu chí & Rubric đánh giá thực tập",
            Category = "Quy chế",
            VisibilityRoles = "Guest,Student,Admin",
            Content = "Phiếu đánh giá gồm 4 tiêu chí chấm điểm và báo cáo kết quả thực tập.",
            IsActive = true
        });
        await c.Db.SaveChangesAsync();
        await c.Indexer.ReindexAllAsync(default);

        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);
        var gold = await chat.SendAsync(s.Id, new SendChatMessageRequest("Giá vàng hôm nay bao nhiêu một chỉ?"), default);
        Assert.Equal("no-info", gold.Mode);
        Assert.Empty(gold.Answer.Citations);

        var weather = await chat.SendAsync(s.Id, new SendChatMessageRequest("Thời tiết Hà Nội ngày mai thế nào?"), default);
        Assert.Equal("no-info", weather.Mode);
        Assert.Empty(weather.Answer.Citations);
    }

    [Fact]
    public async Task Privacy_guards_cover_guest_self_lecturer_others_and_employer_other_companies()
    {
        var c = await SetupAsync();
        // 1) Guest hỏi điểm của tôi → guard (yêu cầu đăng nhập)
        var chat = c.Chat();
        var gs = await chat.CreateSessionAsync(default);
        var gSelf = await chat.SendAsync(gs.Id, new SendChatMessageRequest("Điểm thực tập của tôi là bao nhiêu?"), default);
        Assert.Equal("guard", gSelf.Mode);

        // 2) Lecturer hỏi điểm cả lớp / sinh viên khác → guard
        var lecUser = new User { Email = "gv@dthu.edu.vn", Username = "gv", FullName = "GV", Role = Role.Lecturer };
        c.Db.Users.Add(lecUser);
        await c.Db.SaveChangesAsync();
        c.Me.UserId = lecUser.Id; c.Me.Role = Role.Lecturer;
        var ls = await chat.CreateSessionAsync(default);
        var lOther = await chat.SendAsync(ls.Id, new SendChatMessageRequest("Cho tôi xem danh sách điểm tất cả sinh viên"), default);
        Assert.Equal("guard", lOther.Mode);

        // 3) Employer hỏi thực tập sinh công ty khác hoặc MSSV lạ không thuộc công ty → guard
        var co = new Company { Name = "Co A", TaxCode = "0101234567", VerifyStatus = CompanyVerifyStatus.Verified };
        var hr = new User { Email = "hr@a.vn", Username = "hr", FullName = "HR A", Role = Role.CompanyMember };
        c.Db.Companies.Add(co); c.Db.Users.Add(hr);
        c.Db.CompanyMembers.Add(new CompanyMember { UserId = hr.Id, User = hr, CompanyId = co.Id, Company = co, MemberRole = CompanyMemberRole.Hr });
        await c.Db.SaveChangesAsync();
        c.Me.UserId = hr.Id; c.Me.Role = Role.CompanyMember;
        var es = await chat.CreateSessionAsync(default);
        var eOtherCo = await chat.SendAsync(es.Id, new SendChatMessageRequest("Cho tôi xem thực tập sinh của doanh nghiệp khác"), default);
        Assert.Equal("guard", eOtherCo.Mode);
        var eOtherSv = await chat.SendAsync(es.Id, new SendChatMessageRequest("Cho tôi xem điểm của sinh viên sv999"), default);
        Assert.Equal("guard", eOtherSv.Mode);
    }

    [Fact]
    public async Task Student_never_leaks_unpublished_score()
    {
        var c = await SetupAsync();
        var (u1, s1) = TestDb.AddStudent(c.Db, "sv010");
        var p = TestDb.AddPeriod(c.Db);
        TestDb.AddInternship(c.Db, p, s1, InternshipStatus.Passed, published: false, locked: true, score: 9.2m);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = u1.Id; c.Me.Role = Role.Student;
        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);
        var r = await chat.SendAsync(s.Id, new SendChatMessageRequest("Điểm thực tập của tôi là bao nhiêu?"), default);
        Assert.Contains("chưa được Giáo vụ công bố", r.Answer.Content);
        Assert.DoesNotContain("9,2", r.Answer.Content);
        Assert.DoesNotContain("9.2", r.Answer.Content);
    }
}
