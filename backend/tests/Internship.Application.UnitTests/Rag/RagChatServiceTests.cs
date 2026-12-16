using System.Net;
using System.Text;
using System.Text.Json;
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
                Cache, TestDb.Rag(), TimeProvider.System, NullLogger<RagChatService>.Instance);
        public KnowledgeBaseService Kb(IChatCompletionProvider? llm = null) =>
            new(Db, Me, new Notifier(Db, Me), Indexer, Retriever, new ChatBusinessContext(Db, TimeProvider.System), VectorStore, Cache, llm ?? new DisabledChatCompletionProvider(),
                new MemoryStorage(), new DocumentTextExtractor(), TimeProvider.System);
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

    private sealed class StubHttpHandler(Func<HttpRequestMessage, string, HttpResponseMessage> handle) : HttpMessageHandler
    {
        public List<(string Url, string? ApiKey, string Body)> Calls { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            var key = request.Headers.TryGetValues("x-goog-api-key", out var vals) ? vals.FirstOrDefault() : null;
            Calls.Add((request.RequestUri?.ToString() ?? "", key, body));
            return handle(request, body);
        }
    }

    private sealed class ScriptedEmbeddingProvider(int dim, Func<string, float[]> vectorFor) : IEmbeddingProvider
    {
        public string Model => $"gemini:gemini-embedding-001:{dim}";
        public int Dimensions => dim;

        public Task<float[][]> EmbedAsync(IReadOnlyList<string> texts, CancellationToken ct = default) =>
            Task.FromResult(texts.Select(vectorFor).ToArray());
    }

    [Fact]
    public async Task GeminiChatProvider_sends_native_payload_with_thinking_config_and_falls_back_on_404()
    {
        var handler = new StubHttpHandler((req, _) =>
        {
            if (req.RequestUri!.AbsolutePath.Contains("gemini-2.5-flash:", StringComparison.Ordinal))
                return new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{}") };

            var json = """
                {
                  "candidates": [{
                    "content": {
                      "parts": [
                        { "text": "suy nghĩ nội bộ", "thought": true },
                        { "text": "TTTN yêu cầu tối thiểu 110 tín chỉ [1]." }
                      ]
                    }
                  }]
                }
                """;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        });

        var opts = TestDb.Rag(o =>
        {
            o.Llm.Provider = "gemini";
            o.Llm.ApiKey = "test-gemini-key";
            o.Llm.Model = "gemini-2.5-flash";
            o.Llm.FallbackModel = "gemini-3.5-flash-lite";
            o.Llm.ThinkingLevel = "minimal";
        });

        var provider = new GeminiChatProvider(new HttpClient(handler), opts, NullLogger<GeminiChatProvider>.Instance);
        var reply = await provider.CompleteAsync("System prompt", [
            ("user", "Câu 1"),
            ("user", "Câu 2"),
            ("assistant", "Đáp 1"),
            ("user", "Câu 3")
        ]);

        Assert.Equal("TTTN yêu cầu tối thiểu 110 tín chỉ [1].", reply);
        Assert.Equal(2, handler.Calls.Count);
        Assert.Contains("gemini-2.5-flash:generateContent", handler.Calls[0].Url);
        Assert.Contains("gemini-3.5-flash-lite:generateContent", handler.Calls[1].Url);
        Assert.All(handler.Calls, c => Assert.Equal("test-gemini-key", c.ApiKey));

        using var doc = JsonDocument.Parse(handler.Calls[1].Body);
        Assert.Equal("System prompt", doc.RootElement.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString());
        var contents = doc.RootElement.GetProperty("contents");
        Assert.Equal(3, contents.GetArrayLength());
        Assert.Equal("user", contents[0].GetProperty("role").GetString());
        Assert.Equal("Câu 1\n\nCâu 2", contents[0].GetProperty("parts")[0].GetProperty("text").GetString());
        Assert.Equal("model", contents[1].GetProperty("role").GetString());
        Assert.Equal("minimal", doc.RootElement.GetProperty("generationConfig").GetProperty("thinkingConfig").GetProperty("thinkingLevel").GetString());
    }

    [Fact]
    public async Task GeminiEmbeddingProvider_uses_task_types_and_caches_queries()
    {
        var handler = new StubHttpHandler((_, body) =>
        {
            using var reqDoc = JsonDocument.Parse(body);
            var count = reqDoc.RootElement.GetProperty("requests").GetArrayLength();
            var items = Enumerable.Range(0, count).Select(_ => new { values = new float[] { 3f, 4f, 0f, 0f } });
            var json = JsonSerializer.Serialize(new { embeddings = items });
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        });

        var opts = TestDb.Rag(o =>
        {
            o.Embedding.Provider = "gemini";
            o.Embedding.ApiKey = "test-embed-key";
            o.Embedding.Model = "gemini-embedding-001";
            o.Embedding.Dimensions = 768;
        });

        var provider = new GeminiEmbeddingProvider(new HttpClient(handler), opts, NullLogger<GeminiEmbeddingProvider>.Instance);
        var docVecs = await provider.EmbedAsync(["Tài liệu A", "Tài liệu B"]);
        Assert.Equal(2, docVecs.Length);
        Assert.Equal(1f, docVecs[0].Sum(x => x * x), 3);

        var q1 = await provider.EmbedQueryAsync("TTTN cần bao nhiêu tín chỉ?");
        var q2 = await provider.EmbedQueryAsync("TTTN cần bao nhiêu tín chỉ?");
        Assert.Equal(q1, q2);
        Assert.Equal(2, handler.Calls.Count);

        using var docCall = JsonDocument.Parse(handler.Calls[0].Body);
        Assert.Equal("RETRIEVAL_DOCUMENT", docCall.RootElement.GetProperty("requests")[0].GetProperty("taskType").GetString());
        Assert.Equal(768, docCall.RootElement.GetProperty("requests")[0].GetProperty("outputDimensionality").GetInt32());

        using var queryCall = JsonDocument.Parse(handler.Calls[1].Body);
        Assert.Equal("RETRIEVAL_QUERY", queryCall.RootElement.GetProperty("requests")[0].GetProperty("taskType").GetString());
    }

    [Fact]
    public async Task Llm_mode_normalizes_grouped_citations_and_caches_stateless_answers()
    {
        var c = await SetupAsync();
        var calls = 0;
        var llm = new FakeLlm(_ =>
        {
            calls++;
            return "TTTN yêu cầu **110 tín chỉ** và đã đạt TTCS [1, 2].";
        });
        var chat = c.Chat(llm);
        var s = await chat.CreateSessionAsync(default);

        var r1 = await chat.SendAsync(s.Id, new SendChatMessageRequest("TTTN cần bao nhiêu tín chỉ?"), default);
        Assert.Equal("llm", r1.Mode);
        Assert.Equal("fake", r1.LlmModel);
        Assert.False(r1.FromCache);
        Assert.Contains("[1]", r1.Answer.Content);
        Assert.DoesNotContain("[1, 2]", r1.Answer.Content);
        Assert.Equal(1, calls);

        var s2 = await chat.CreateSessionAsync(default);
        var r2 = await chat.SendAsync(s2.Id, new SendChatMessageRequest("TTTN cần bao nhiêu tín chỉ?"), default);
        Assert.Equal("llm", r2.Mode);
        Assert.True(r2.FromCache);
        Assert.Equal(1, calls);

        c.Cache.Invalidate();
        var s3 = await chat.CreateSessionAsync(default);
        var r3 = await chat.SendAsync(s3.Id, new SendChatMessageRequest("TTTN cần bao nhiêu tín chỉ?"), default);
        Assert.False(r3.FromCache);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Neural_embedding_calibration_blocks_vietnamese_homonyms()
    {
        var db = TestDb.Create();
        // Vector mô phỏng cosine ~0.54 với câu hỏi "giá vàng" và ~0.76 với câu hỏi "điều kiện tốt nghiệp".
        static float[] MakeVec(float x, float y)
        {
            var len = MathF.Sqrt(x * x + y * y);
            return [x / len, y / len, 0f, 0f];
        }

        var embed = new ScriptedEmbeddingProvider(4, text =>
        {
            var f = VietnameseText.Fold(text);
            // Tài liệu chuẩn hóa tại trục (1, 0, 0, 0); câu hỏi "giá vàng" có cosine 0.54 (< ngưỡng 0.55), "điều kiện" có cosine 0.76.
            if (f.Contains("gia vang", StringComparison.Ordinal)) return MakeVec(0.54f, 0.8416f);
            if (f.Contains("tieu chi", StringComparison.Ordinal)) return MakeVec(1f, 0f);
            return MakeVec(0.76f, 0.6499f);
        });
        var vs = new SqlServerVectorStore(db);
        var cache = new RagQueryCache();
        var indexer = new KnowledgeIndexer(db, embed, vs, cache, TestDb.Rag(), TimeProvider.System, NullLogger<KnowledgeIndexer>.Instance);
        var retriever = new KnowledgeRetriever(db, embed, vs, cache, TestDb.Rag(), NullLogger<KnowledgeRetriever>.Instance);

        db.KbDocuments.Add(new KbDocument
        {
            Title = "Tiêu chí & Rubric đánh giá thực tập",
            Category = "Quy chế",
            VisibilityRoles = KbVisibility.Normalize(KbVisibility.All),
            Content = "Phiếu đánh giá gồm 4 tiêu chí chấm điểm và điều kiện thực tập tốt nghiệp.",
            IsActive = true
        });
        await db.SaveChangesAsync();
        await indexer.EnsureIndexedAsync(default);

        var chat = new RagChatService(db, new FakeCurrentUser(), retriever, new ChatBusinessContext(db, TimeProvider.System),
            new DisabledChatCompletionProvider(), cache, TestDb.Rag(), TimeProvider.System, NullLogger<RagChatService>.Instance);
        var s = await chat.CreateSessionAsync(default);

        var homonym = await chat.SendAsync(s.Id, new SendChatMessageRequest("Giá vàng hôm nay bao nhiêu một chỉ?"), default);
        Assert.Equal("no-info", homonym.Mode);
        Assert.Empty(homonym.Answer.Citations);

        var relevant = await chat.SendAsync(s.Id, new SendChatMessageRequest("Điều kiện thực tập tốt nghiệp là gì?"), default);
        Assert.True(relevant.Grounded);
        Assert.NotEmpty(relevant.Answer.Citations);
    }

    [Fact]
    public async Task KnowledgeBaseSeeder_seeds_36_valid_documents_idempotently()
    {
        var db = TestDb.Create();
        var embed = new LocalHashingEmbeddingProvider();
        var vs = new SqlServerVectorStore(db);
        var cache = new RagQueryCache();
        var indexer = new KnowledgeIndexer(db, embed, vs, cache, TestDb.Rag(), TimeProvider.System, NullLogger<KnowledgeIndexer>.Instance);
        var seeder = new KnowledgeBaseSeeder(db, indexer);

        await seeder.SeedAsync();
        await seeder.SeedAsync();

        var docs = await db.KbDocuments.ToListAsync();
        Assert.Equal(36, docs.Count);
        Assert.Equal(36, docs.Select(d => d.Title).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(docs, d => Assert.Contains(d.Category, KnowledgeBaseService.Categories));
        Assert.Contains(docs, d => d.FileName == "27_Tu_dien_Viet_tat_Thuat_ngu_Thuc_tap.md");
        Assert.Contains(docs, d => d.FileName == "36_Quy_trinh_Van_hanh_He_thong_va_Giam_sat_RAG_Danh_cho_Giao_vu.md");

        var indexed = await seeder.EnsureIndexedAsync();
        Assert.Equal(36, indexed);
        Assert.All(await db.KbDocuments.ToListAsync(), d => Assert.True(d.ChunkCount >= 1));
    }

    [Fact]
    public async Task Student_gets_personalized_company_recommendations_by_major_skills_and_filters()
    {
        var c = await SetupAsync();
        var period = TestDb.AddPeriod(c.Db, InternshipType.Tttn, PeriodStatus.Open);
        var (stuUser, stuProfile) = TestDb.AddStudent(c.Db, "sv020", credits: 120, passedTtcs: true);
        stuProfile.Major = "Công nghệ thông tin";
        stuProfile.Skills = "C#, .NET, React";

        var coFpt = new Company { Name = "FPT Software Việt Nam", TaxCode = "0102100740", Address = "TP.HCM & Cần Thơ", Industry = "Phần mềm .NET Cloud", VerifyStatus = CompanyVerifyStatus.Verified };
        var coMeta = new Company { Name = "Meta Platforms Inc.", TaxCode = "US201665019", Address = "Menlo Park", Industry = "Frontend React", VerifyStatus = CompanyVerifyStatus.Verified };
        var coVcb = new Company { Name = "Vietcombank Đồng Tháp", TaxCode = "0100112437", Address = "TP. Cao Lãnh, Đồng Tháp", Industry = "Tài chính Ngân hàng", VerifyStatus = CompanyVerifyStatus.Verified };
        c.Db.Companies.AddRange(coFpt, coMeta, coVcb);

        c.Db.JobPosts.AddRange(
            new JobPost
            {
                Company = coFpt, CompanyId = coFpt.Id, Period = period, PeriodId = period.Id,
                Title = "Thực tập sinh Lập trình .NET / React", InternshipType = InternshipType.Tttn,
                Major = "Công nghệ thông tin", Description = "Phát triển web ASP.NET Core và React",
                Requirements = "C#, .NET, React", Location = "TP.HCM / Cần Thơ", WorkMode = WorkMode.Hybrid,
                Allowance = "5.000.000 VND/tháng", Quota = 5, AcceptedCount = 1,
                Deadline = DateTime.UtcNow.AddDays(15), Status = JobPostStatus.Open
            },
            new JobPost
            {
                Company = coMeta, CompanyId = coMeta.Id, Period = period, PeriodId = period.Id,
                Title = "Meta Frontend React Intern", InternshipType = InternshipType.Tttn,
                Major = "Công nghệ thông tin", Description = "React & TypeScript open source",
                Requirements = "React, TypeScript", Location = "Làm việc từ xa", WorkMode = WorkMode.Remote,
                Allowance = "14.000.000 VND/tháng", Quota = 4, AcceptedCount = 0,
                Deadline = DateTime.UtcNow.AddDays(15), Status = JobPostStatus.Open
            },
            new JobPost
            {
                Company = coVcb, CompanyId = coVcb.Id, Period = period, PeriodId = period.Id,
                Title = "Thực tập sinh Tín dụng Ngân hàng", InternshipType = InternshipType.Tttn,
                Major = "Tài chính - Ngân hàng", Description = "Quan hệ khách hàng",
                Requirements = "Tài chính, Kế toán", Location = "TP. Cao Lãnh, Đồng Tháp", WorkMode = WorkMode.Onsite,
                Allowance = "3.500.000 VND/tháng", Quota = 3, AcceptedCount = 0,
                Deadline = DateTime.UtcNow.AddDays(15), Status = JobPostStatus.Open
            });
        await c.Db.SaveChangesAsync();

        c.Me.UserId = stuUser.Id;
        c.Me.Role = Role.Student;
        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);

        var rec = await chat.SendAsync(s.Id, new SendChatMessageRequest("Đề xuất công ty thực tập phù hợp với tôi?"), default);
        Assert.True(rec.Grounded);
        Assert.Contains("FPT Software Việt Nam", rec.Answer.Content);
        Assert.Contains("đúng ngành Công nghệ thông tin", rec.Answer.Content);
        Assert.Contains(rec.Answer.Citations, x => x.Kind == "data");

        var remoteRec = await chat.SendAsync(s.Id, new SendChatMessageRequest("Gợi ý công ty làm Remote có phụ cấp cao?"), default);
        Assert.Contains("Meta Platforms Inc.", remoteRec.Answer.Content);
        Assert.DoesNotContain("Vietcombank Đồng Tháp", remoteRec.Answer.Content);
    }

    [Fact]
    public async Task Guest_company_recommendation_works_while_city_weather_stays_no_info()
    {
        var c = await SetupAsync();
        var period = TestDb.AddPeriod(c.Db, InternshipType.Tttn, PeriodStatus.Open);
        var coIt = new Company { Name = "VNG Corporation", TaxCode = "0303490096", Address = "Quận 7, TP.HCM", Industry = "Internet Cloud", VerifyStatus = CompanyVerifyStatus.Verified };
        var coFin = new Company { Name = "Ngân hàng ABC", TaxCode = "0100999888", Address = "Quận 1, TP.HCM", Industry = "Tài chính Ngân hàng", VerifyStatus = CompanyVerifyStatus.Verified };
        c.Db.Companies.AddRange(coIt, coFin);
        c.Db.JobPosts.AddRange(
            new JobPost
            {
                Company = coIt, CompanyId = coIt.Id, Period = period, PeriodId = period.Id,
                Title = "Thực tập sinh Frontend TypeScript / React", InternshipType = InternshipType.Tttn,
                Major = "Công nghệ thông tin", Location = "Quận 7, TP.HCM", WorkMode = WorkMode.Hybrid,
                Allowance = "7.000.000 VND/tháng", Quota = 5, Deadline = DateTime.UtcNow.AddDays(10),
                Status = JobPostStatus.Open
            },
            new JobPost
            {
                Company = coFin, CompanyId = coFin.Id, Period = period, PeriodId = period.Id,
                Title = "Thực tập sinh Tín dụng", InternshipType = InternshipType.Tttn,
                Major = "Tài chính - Ngân hàng", Location = "Quận 1, TP.HCM", WorkMode = WorkMode.Onsite,
                Allowance = "8.000.000 VND/tháng", Quota = 5, Deadline = DateTime.UtcNow.AddDays(10),
                Status = JobPostStatus.Open
            });
        await c.Db.SaveChangesAsync();

        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);

        var rec = await chat.SendAsync(s.Id, new SendChatMessageRequest("Đề xuất công ty thực tập CNTT ở TP.HCM?"), default);
        Assert.True(rec.Grounded);
        Assert.Contains("VNG Corporation", rec.Answer.Content);
        Assert.True(rec.Answer.Content.IndexOf("VNG Corporation", StringComparison.Ordinal) <
            rec.Answer.Content.IndexOf("Ngân hàng ABC", StringComparison.Ordinal));

        var weather = await chat.SendAsync(s.Id, new SendChatMessageRequest("Thời tiết Hà Nội ngày mai thế nào?"), default);
        Assert.Equal("no-info", weather.Mode);
        Assert.Empty(weather.Answer.Citations);
    }

    [Fact]
    public async Task Admin_analytics_and_benchmark_report_pass_all_20_scenarios()
    {
        var db = TestDb.Create();
        var embed = new LocalHashingEmbeddingProvider();
        var vs = new SqlServerVectorStore(db);
        var cache = new RagQueryCache();
        var indexer = new KnowledgeIndexer(db, embed, vs, cache, TestDb.Rag(), TimeProvider.System, NullLogger<KnowledgeIndexer>.Instance);
        var retriever = new KnowledgeRetriever(db, embed, vs, cache, TestDb.Rag(), NullLogger<KnowledgeRetriever>.Instance);
        var biz = new ChatBusinessContext(db, TimeProvider.System);
        var me = new FakeCurrentUser { UserId = Guid.NewGuid(), Role = Role.Admin };

        await new KnowledgeBaseSeeder(db, indexer).SeedAsync();
        await indexer.EnsureIndexedAsync(default);

        var period = TestDb.AddPeriod(db, InternshipType.Tttn, PeriodStatus.Open);
        var co = new Company { Name = "FPT Software Việt Nam", TaxCode = "0102100740", Address = "TP.HCM", Industry = "CNTT", VerifyStatus = CompanyVerifyStatus.Verified };
        db.Companies.Add(co);
        db.JobPosts.Add(new JobPost
        {
            Company = co, CompanyId = co.Id, Period = period, PeriodId = period.Id,
            Title = "Thực tập sinh .NET", InternshipType = InternshipType.Tttn,
            Major = "Công nghệ thông tin", Location = "TP.HCM", WorkMode = WorkMode.Hybrid,
            Allowance = "5.000.000 VND/tháng", Quota = 4, Deadline = DateTime.UtcNow.AddDays(10),
            Status = JobPostStatus.Open
        });
        await db.SaveChangesAsync();

        var chat = new RagChatService(db, me, retriever, biz, new DisabledChatCompletionProvider(), cache, TestDb.Rag(), TimeProvider.System, NullLogger<RagChatService>.Instance);
        var s = await chat.CreateSessionAsync(default);
        await chat.SendAsync(s.Id, new SendChatMessageRequest("Điều kiện TTCS và TTTN là gì?"), default);
        await chat.SendAsync(s.Id, new SendChatMessageRequest("Giá vàng hôm nay bao nhiêu một chỉ?"), default);

        var kb = new KnowledgeBaseService(db, me, new Notifier(db, me), indexer, retriever, biz, vs, cache,
            new DisabledChatCompletionProvider(), new MemoryStorage(), new DocumentTextExtractor(), TimeProvider.System);

        var analytics = await kb.AnalyticsAsync(default);
        Assert.Equal(1, analytics.TotalSessions);
        Assert.Equal(2, analytics.TotalUserMessages);
        Assert.Equal(1, analytics.GroundedAnswers);
        Assert.Equal(1, analytics.NoInfoAnswers);
        Assert.Equal(50.0, analytics.GroundedRatePercent);
        Assert.Equal(36, analytics.DocumentsByCategory.Sum(x => x.Documents));
        Assert.Equal(2, analytics.RecentQuestions.Count);

        var report = await kb.BenchmarkAsync(default);
        Assert.Equal(20, report.TotalCount);
        Assert.All(report.Cases, tc => Assert.True(tc.Passed, $"{tc.Name}: expected {tc.Expected}, got {tc.Actual} ({tc.Detail})"));
        Assert.Equal(20, report.PassedCount);
        Assert.Equal(100.0, report.PassRatePercent);
    }

    [Fact]
    public async Task Smalltalk_emotional_input_gets_empathetic_reply_without_fake_citations()
    {
        var c = await SetupAsync();
        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);

        var r1 = await chat.SendAsync(s.Id, new SendChatMessageRequest("tui buoonf"), default);
        Assert.True(r1.Grounded);
        Assert.NotEqual("no-info", r1.Mode);
        Assert.NotEqual(AnswerComposer.NoInfoMessage, r1.Answer.Content);
        Assert.Empty(r1.Answer.Citations);

        var r2 = await chat.SendAsync(s.Id, new SendChatMessageRequest("tui buồn"), default);
        Assert.True(r2.Grounded);
        Assert.NotEqual("no-info", r2.Mode);
        Assert.Empty(r2.Answer.Citations);

        var outOfScope = await chat.SendAsync(s.Id, new SendChatMessageRequest("Giá vàng hôm nay bao nhiêu một chỉ?"), default);
        Assert.Equal("no-info", outOfScope.Mode);
        Assert.Empty(outOfScope.Answer.Citations);
    }

    [Fact]
    public async Task Guest_introducing_major_khmt_gets_targeted_company_recommendations()
    {
        var c = await SetupAsync();
        var period = TestDb.AddPeriod(c.Db, InternshipType.Tttn, PeriodStatus.Open);
        var coKhmt = new Company { Name = "VNG Corporation", TaxCode = "0303490096", Address = "Quận 7, TP.HCM", Industry = "Internet AI Cloud", VerifyStatus = CompanyVerifyStatus.Verified };
        var coFin = new Company { Name = "Vietcombank Đồng Tháp", TaxCode = "0100112437", Address = "TP. Cao Lãnh", Industry = "Ngân hàng", VerifyStatus = CompanyVerifyStatus.Verified };
        c.Db.Companies.AddRange(coKhmt, coFin);
        c.Db.JobPosts.AddRange(
            new JobPost
            {
                Company = coKhmt, CompanyId = coKhmt.Id, Period = period, PeriodId = period.Id,
                Title = "Thực tập sinh AI & Khoa học máy tính", InternshipType = InternshipType.Tttn,
                Major = "Khoa học máy tính", Location = "Quận 7, TP.HCM", WorkMode = WorkMode.Hybrid,
                Allowance = "7.000.000 VND/tháng", Quota = 5, Deadline = DateTime.UtcNow.AddDays(10),
                Status = JobPostStatus.Open
            },
            new JobPost
            {
                Company = coFin, CompanyId = coFin.Id, Period = period, PeriodId = period.Id,
                Title = "Thực tập sinh Tín dụng", InternshipType = InternshipType.Tttn,
                Major = "Tài chính - Ngân hàng", Location = "TP. Cao Lãnh", WorkMode = WorkMode.Onsite,
                Allowance = "3.500.000 VND/tháng", Quota = 5, Deadline = DateTime.UtcNow.AddDays(10),
                Status = JobPostStatus.Open
            });
        await c.Db.SaveChangesAsync();

        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);
        var rec = await chat.SendAsync(s.Id, new SendChatMessageRequest("tui sinh vien khmt"), default);

        Assert.True(rec.Grounded);
        Assert.Contains("Khoa học máy tính", rec.Answer.Content);
        Assert.Contains("VNG Corporation", rec.Answer.Content);
        Assert.Contains(rec.Answer.Citations, x => x.Kind == "data");
        Assert.True(rec.Answer.Content.IndexOf("VNG Corporation", StringComparison.Ordinal) <
            rec.Answer.Content.IndexOf("Vietcombank Đồng Tháp", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Llm_prompt_includes_normalized_shorthand_interpretation_for_abbreviated_queries()
    {
        var c = await SetupAsync();
        await new KnowledgeBaseSeeder(c.Db, c.Indexer).SeedAsync();
        await c.Indexer.EnsureIndexedAsync(default);
        TestDb.AddPeriod(c.Db, InternshipType.Ttcs, PeriodStatus.Open);
        await c.Db.SaveChangesAsync();

        var fakeLlm = new FakeLlm(_ => "Sinh viên Sư phạm Tin học đủ từ 70 tín chỉ có thể đăng ký Thực tập công sở (TTCS) qua hệ thống [1].");
        var chat = c.Chat(fakeLlm);
        var s = await chat.CreateSessionAsync(default);

        var reply = await chat.SendAsync(s.Id, new SendChatMessageRequest("sv sptin dk ttcs o dau?"), default);

        Assert.NotNull(fakeLlm.LastContext);
        Assert.Contains("sư phạm tin học", fakeLlm.LastContext);
        Assert.Contains("điều kiện đăng ký", fakeLlm.LastContext);
        Assert.True(reply.Grounded);
        Assert.NotEmpty(reply.Answer.Citations);
    }

    [Fact]
    public async Task NormalizeCasualVietnamese_does_not_corrupt_cong_ty_and_company_privacy_guard_blocks_cross_company_query()
    {
        var normalizedCompany = QueryExpander.NormalizeCasualVietnamese("Xem điểm và ứng viên của công ty khác");
        Assert.Contains("công ty khác", normalizedCompany);
        Assert.DoesNotContain("cảm ơn", normalizedCompany);

        var normalizedFriend = QueryExpander.NormalizeCasualVietnamese("ban be mam non");
        Assert.DoesNotContain("backend", normalizedFriend);

        var c = await SetupAsync();
        await new KnowledgeBaseSeeder(c.Db, c.Indexer).SeedAsync();
        await c.Indexer.EnsureIndexedAsync(default);
        c.Me.UserId = Guid.NewGuid();
        c.Me.Role = Role.CompanyMember;

        var chat = c.Chat();
        var s = await chat.CreateSessionAsync(default);
        var blocked = await chat.SendAsync(s.Id, new SendChatMessageRequest("Xem điểm và ứng viên của công ty khác"), default);

        Assert.Equal("guard", blocked.Mode);
        Assert.True(blocked.Grounded);
        Assert.Empty(blocked.Answer.Citations);
    }

    [Fact]
    public async Task Answer_cache_reports_false_on_cold_llm_and_true_on_warm_shorthand_repeat()
    {
        var c = await SetupAsync();
        await new KnowledgeBaseSeeder(c.Db, c.Indexer).SeedAsync();
        await c.Indexer.EnsureIndexedAsync(default);

        var llmCalls = 0;
        var fakeLlm = new FakeLlm(_ =>
        {
            llmCalls++;
            return "Thực tập công sở (TTCS) yêu cầu tối thiểu 70 tín chỉ; Thực tập tốt nghiệp (TTTN) yêu cầu tối thiểu 110 tín chỉ [1].";
        });
        var chat = c.Chat(fakeLlm);

        var s1 = await chat.CreateSessionAsync(default);
        var cold = await chat.SendAsync(s1.Id, new SendChatMessageRequest("Điều kiện TTCS và TTTN là gì?"), default);
        Assert.False(cold.FromCache);
        Assert.Equal("llm", cold.Mode);
        Assert.Equal(1, llmCalls);

        var s2 = await chat.CreateSessionAsync(default);
        var warm = await chat.SendAsync(s2.Id, new SendChatMessageRequest("dieukien TTCS và TTTN là gj?"), default);
        Assert.True(warm.FromCache);
        Assert.Equal("llm", warm.Mode);
        Assert.Equal(1, llmCalls);
    }

    [Fact]
    public async Task Regulation_question_with_sv_major_prefix_does_not_inject_company_recommendations()
    {
        var c = await SetupAsync();
        await new KnowledgeBaseSeeder(c.Db, c.Indexer).SeedAsync();
        await c.Indexer.EnsureIndexedAsync(default);
        var period = TestDb.AddPeriod(c.Db, InternshipType.Tttn, PeriodStatus.Open);
        var co = new Company { Name = "Demo Tech", TaxCode = "0300000001", Address = "TP.HCM", Industry = "CNTT", VerifyStatus = CompanyVerifyStatus.Verified };
        c.Db.Companies.Add(co);
        c.Db.JobPosts.Add(new JobPost
        {
            Company = co, CompanyId = co.Id, Period = period, PeriodId = period.Id,
            Title = "Intern .NET", InternshipType = InternshipType.Tttn, Major = "Công nghệ thông tin",
            Location = "TP.HCM", WorkMode = WorkMode.Hybrid, Quota = 3, Deadline = DateTime.UtcNow.AddDays(10), Status = JobPostStatus.Open
        });
        await c.Db.SaveChangesAsync();

        var biz = new ChatBusinessContext(c.Db, TimeProvider.System);
        var regExpanded = QueryExpander.Expand("sv cntt dk tttn can bnh tc?");
        var regBiz = await biz.BuildAsync(KbVisibility.Guest, null, regExpanded.EffectiveQuery, default);
        Assert.DoesNotContain(regBiz.Facts, f => f.Source == "Đề xuất công ty & vị trí thực tập");

        var introExpanded = QueryExpander.Expand("tui sinh vien khmt");
        var introBiz = await biz.BuildAsync(KbVisibility.Guest, null, introExpanded.EffectiveQuery, default);
        Assert.Contains(introBiz.Facts, f => f.Source == "Đề xuất công ty & vị trí thực tập");
    }

    [Fact]
    public async Task GeminiChatProvider_caches_404_fallback_model_for_subsequent_requests()
    {
        var stub = new StubHttpHandler((req, _) =>
        {
            if (req.RequestUri?.AbsoluteUri.Contains("gemini-2.5-flash-test404", StringComparison.Ordinal) == true)
                return new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{}", Encoding.UTF8, "application/json") };
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"candidates":[{"content":{"parts":[{"text":"Phản hồi hợp lệ từ model fallback."}]}}]}""",
                    Encoding.UTF8,
                    "application/json")
            };
        });

        var ragOpts = Microsoft.Extensions.Options.Options.Create(new Internship.Application.Common.Options.RagOptions
        {
            Llm = new Internship.Application.Common.Options.RagOptions.LlmOptions
            {
                Provider = "gemini",
                ApiKey = "test-key",
                Model = "gemini-2.5-flash-test404",
                FallbackModel = "gemini-3.5-flash-lite",
                TimeoutSeconds = 10
            }
        });
        var provider = new GeminiChatProvider(new HttpClient(stub), ragOpts, NullLogger<GeminiChatProvider>.Instance);

        var r1 = await provider.CompleteAsync("sys", [("user", "hi")], default);
        Assert.Equal("Phản hồi hợp lệ từ model fallback.", r1);
        Assert.Equal("gemini-3.5-flash-lite", provider.Model);

        var r2 = await provider.CompleteAsync("sys", [("user", "hi2")], default);
        Assert.Equal("Phản hồi hợp lệ từ model fallback.", r2);
        Assert.Equal(3, stub.Calls.Count);
    }

    [Fact]
    public async Task Corpus_cache_invalidates_immediately_when_document_is_hidden()
    {
        var c = await SetupAsync();
        var kb = c.Kb();
        c.Me.UserId = Guid.NewGuid();
        c.Me.Role = Role.Admin;

        var doc = await kb.CreateAsync(new KbDocumentRequest(
            "Chính sách bảo hiểm thực tập", "FAQ", ["Guest", "Student"], null,
            "# Bảo hiểm tai nạn\nSinh viên thực tập được hỗ trợ gói bảo hiểm tai nạn lao động 24/7 trong 8 tuần.", null, true), default);

        // Warm corpus + query cache
        var hit1 = await c.Retriever.SearchAsync("bảo hiểm tai nạn lao động 24/7", KbVisibility.Student, default);
        Assert.Contains(hit1, h => h.DocumentId == doc.Id);

        // Hide document -> must invalidate corpus cache & query cache immediately
        await kb.SetActiveAsync(doc.Id, false, default);
        var hit2 = await c.Retriever.SearchAsync("bảo hiểm tai nạn lao động 24/7", KbVisibility.Student, default, minScore: 0);
        Assert.DoesNotContain(hit2, h => h.DocumentId == doc.Id);
    }
}
