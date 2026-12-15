using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Internship.Applications;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static TV4.DemoDb;

namespace TV4.Tests;

public sealed class Fixture : IAsyncLifetime
{
    public WebApplication App = null!;
    public async Task InitializeAsync()
    {
        App = await DemoHost.CreateAsync(["--environment=Development", "--TV4_DB=test", "--urls=http://127.0.0.1:0",
            "--Logging:LogLevel:Default=Critical"]);
        await App.StartAsync();
    }

    public async Task DisposeAsync() => await App.DisposeAsync();

    public async Task<HttpClient> Login(int number)
    {
        var http = new HttpClient { BaseAddress = new Uri(App.Urls.Single() + "/api/v1/") };
        if (number != 0)
        {
            var session = await Json(await http.PostAsync($"/dev/session/{number}", null));
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (string?)session["accessToken"]);
        }
        return http;
    }

    public static async Task<JsonNode> Json(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {body}");
        return JsonNode.Parse(body)!;
    }
}

public class ApiTests(Fixture fixture, Xunit.Abstractions.ITestOutputHelper output) : IClassFixture<Fixture>, IAsyncLifetime
{
    private HttpClient student = null!, employer = null!;
    private IServiceScope Scope() => fixture.App.Services.CreateScope();
    public async Task InitializeAsync()
    {
        using var scope = Scope();
        var db = scope.ServiceProvider.GetRequiredService<DemoDb>();
        await db.ResetTestAsync();
        student = await fixture.Login(1);
        employer = await fixture.Login(3);
    }
    public Task DisposeAsync()
    {
        student.Dispose();
        employer.Dispose();
        return Task.CompletedTask;
    }
    private Task<HttpResponseMessage> Apply(int post = 101, int cv = 11) =>
        student.PostAsJsonAsync("applications", new { postId = Key(post), cvId = Key(cv), note = "Ứng tuyển" });
    private Task<HttpResponseMessage> Move(string id, string status, int expectedVersion, string? reason = null) =>
        employer.PatchAsJsonAsync($"applications/{id}/status", new { status, expectedVersion, reason });
    private Task<HttpResponseMessage> Respond(string id, string action, int expectedVersion, string? reason = null) =>
        student.PostAsJsonAsync($"applications/{id}/{action}", new { expectedVersion, reason });
    private static async Task Error(HttpResponseMessage response, int status, string code)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True((int)response.StatusCode == status, $"Expected {status}, received {response.StatusCode}: {body}");
        var error = JsonNode.Parse(body)!;
        Assert.Equal(code, (string?)error["code"]);
        Assert.NotNull(error["traceId"]);
    }
    private static async Task<string> Id(HttpResponseMessage response) =>
        (await Fixture.Json(response))["applicationId"]!.ToString();
    private async Task<string> Offer(int post = 101)
    {
        var id = await Id(await Apply(post));
        await Fixture.Json(await Move(id, "VIEWED", 1));
        await Fixture.Json(await Move(id, "ACCEPTED", 2));
        return id;
    }

    [Fact]
    public async Task ListSmokeWithFiveConcurrentClients()
    {
        for (var i = 101; i <= 120; i++) await Fixture.Json(await Apply(i));
        async Task<double[]> Measure()
        {
            using var client = await fixture.Login(1);
            var times = new double[20];
            for (int i = -2; i < times.Length; i++)
            {
                var start = System.Diagnostics.Stopwatch.GetTimestamp();
                using var response = await client.GetAsync("applications/me");
                var duration = System.Diagnostics.Stopwatch.GetElapsedTime(start);
                var data = await Fixture.Json(response);
                Assert.Equal(20, data["items"]!.AsArray().Count);
                if (i >= 0) times[i] = duration.TotalMilliseconds;
            }
            return times;
        }
        var groups = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Measure()));
        var times = groups.SelectMany(x => x).Order().ToArray();
        output.WriteLine($"GET applications/me n={times.Length} p95={times[94]:F1}ms max={times[^1]:F1}ms");
    }

    [Fact]
    public async Task OpenApiAndValidationEnvelopes()
    {
        var spec = await Fixture.Json(await student.GetAsync("/openapi/v1.json"));
        Assert.NotNull(spec["components"]!["securitySchemes"]!["Bearer"]);
        Assert.NotNull(spec["paths"]!["/api/v1/applications"]!["post"]!["security"]);
        await Error(await student.GetAsync("applications/me?page=no"), 400, "VALIDATION_ERROR");
        await Error(await student.GetAsync("applications/me?status=5"), 400, "VALIDATION_ERROR");
        await Error(await student.GetAsync("applications/not-a-guid"), 400, "VALIDATION_ERROR");
        await Error(await student.PostAsJsonAsync("applications", new { }), 400, "VALIDATION_ERROR");
        await Error(await student.PostAsync("applications", null), 400, "VALIDATION_ERROR");
    }

    [Fact]
    public async Task ConcurrentReviewAndWithdrawLeaveExactlyOneHistoryEntry()
    {
        var id = await Id(await Apply());
        var results = await Task.WhenAll(Move(id, "VIEWED", 1), Respond(id, "withdraw", 1));
        Assert.Single(results, r => r.IsSuccessStatusCode);
        await Error(Assert.Single(results, r => !r.IsSuccessStatusCode), 409, "VERSION_CONFLICT");
        var row = await Fixture.Json(await student.GetAsync($"applications/{id}"));
        Assert.Equal(2, (int)row["version"]!);
        Assert.Equal(2, row["history"]!.AsArray().Count);
    }

    [Fact]
    public async Task DuplicateRaceCreatesExactlyOneSubmissionAndHistory()
    {
        var results = await Task.WhenAll(Apply(), Apply());
        var id = await Id(Assert.Single(results, r => r.StatusCode == HttpStatusCode.Created));
        await Error(Assert.Single(results, r => !r.IsSuccessStatusCode), 409, "APPLICATION_DUPLICATE");
        var row = await Fixture.Json(await student.GetAsync($"applications/{id}"));
        Assert.Single(row["history"]!.AsArray());
        Assert.EndsWith("Z", row["appliedAt"]!.ToString());
        Assert.Equal(1, (int)row["version"]!);
        var page = await Fixture.Json(await employer.GetAsync($"employers/me/posts/{Key(101)}/applications?status=SUBMITTED"));
        Assert.Equal(1, (int)page["totalItems"]!);
        Assert.NotNull(page["items"]![0]!["studentFullName"]);
    }

    [Fact]
    public async Task ConfirmRaceCancelAndChooseAgainUpdatesPorts()
    {
        var a = await Offer();
        var b = await Offer(102);
        var results = await Task.WhenAll(Respond(a, "confirm", 3), Respond(b, "confirm", 3));
        var winner = await Id(Assert.Single(results, x => x.IsSuccessStatusCode));
        var loser = winner == a ? b : a;
        await Error(Assert.Single(results, x => !x.IsSuccessStatusCode), 409, "CONFIRMATION_EXISTS");
        using var scope = Scope();
        var stats = scope.ServiceProvider.GetRequiredService<IApplicationStatsPort>();
        var read = scope.ServiceProvider.GetRequiredService<IApplicationReadPort>();
        Assert.True(await read.IsCvReferencedAsync(Key(11), default));
        Assert.Equal(2, await stats.CountAllAsync(Term, default));
        Assert.Equal(1, await stats.CountConfirmedStudentsAsync(Term, default));
        Assert.Equal(0, await stats.CountConfirmedStudentsAsync("other", default));
        Assert.Equal(new PostApplicationCounts(0, 1), await read.GetCountsByPostAsync(Key(winner == a ? 101 : 102), default));
        await Error(await Move(winner, "REJECTED", 4, "Đủ chỉ tiêu"), 409, "INVALID_STATE_TRANSITION");
        await Error(await Respond(winner, "cancel-confirmation", 4, " "), 400, "VALIDATION_ERROR");
        await Fixture.Json(await Respond(winner, "cancel-confirmation", 4, "Đổi kế hoạch"));
        Assert.Equal(0, await stats.CountConfirmedStudentsAsync(Term, default));
        var next = await Fixture.Json(await Respond(loser, "confirm", 3));
        Assert.Equal(4, next["history"]!.AsArray().Count);
        Assert.False((bool)next["confirmation"]!["needsReview"]!);
    }

    [Fact]
    public async Task OwnershipRolesVersionsAndTerminalCv()
    {
        var id = await Id(await Apply());
        var url = $"applications/{id}";
        foreach (var number in new[] { 0, 2, 4, 5, 6 })
        {
            using var client = await fixture.Login(number);
            var (status, code) = number switch
            {
                0 => (401, "UNAUTHENTICATED"), 2 or 4 => (404, "NOT_FOUND"), _ => (403, "FORBIDDEN")
            };
            await Error(await client.GetAsync(url + "/cv"), status, code);
            await Error(await client.GetAsync(url), status, code);
        }
        await Error(await employer.PostAsJsonAsync(url + "/confirm", new { expectedVersion = 1 }), 403, "FORBIDDEN");
        await Error(await Move(id, "ACCEPTED", 1), 409, "INVALID_STATE_TRANSITION");
        await Error(await Move(id, "REJECTED", 1), 400, "VALIDATION_ERROR");
        await Fixture.Json(await Move(id, "VIEWED", 1));
        await Error(await Move(id, "INTERVIEW", 1), 409, "VERSION_CONFLICT");
        await Fixture.Json(await Move(id, "INTERVIEW", 2));
        var result = await Fixture.Json(await Respond(id, "withdraw", 3));
        Assert.Equal(4, result["history"]!.AsArray().Count);
        await Error(await employer.GetAsync(url + "/cv"), 403, "FORBIDDEN");
        await Error(await Apply(), 409, "APPLICATION_DUPLICATE");
        var cv = await student.GetAsync(url + "/cv");
        Assert.Equal("attachment", cv.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal("application/pdf", cv.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", cv.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(DemoPdf.Bytes, await cv.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task SuspendKeepsExistingConfirmationAndRestrictsCv()
    {
        var id = await Offer();
        var other = await Offer(102);
        using var scope = Scope();
        var db = scope.ServiceProvider.GetRequiredService<DemoDb>();
        var stats = scope.ServiceProvider.GetRequiredService<IApplicationStatsPort>();
        await db.Database.ExecuteSqlRawAsync("UPDATE internship_posts SET status='CLOSED'");
        await Error(await Apply(103), 409, "POST_NOT_AVAILABLE");
        await Fixture.Json(await Respond(id, "confirm", 3));
        Assert.Equal(0, await stats.CountConfirmationsNeedingReviewAsync(Term, DateTime.UtcNow, default));
        await db.Database.ExecuteSqlRawAsync("UPDATE employer_profiles SET verification_status='SUSPENDED'");
        Assert.Equal(1, await stats.CountConfirmationsNeedingReviewAsync(Term, DateTime.UtcNow, default));
        var detail = await Fixture.Json(await student.GetAsync($"applications/{id}"));
        Assert.True((bool)detail["confirmation"]!["needsReview"]!);
        var metadata = await Fixture.Json(await employer.GetAsync($"applications/{id}"));
        Assert.Null(metadata["studentFullName"]);
        Assert.Null(metadata["note"]);
        Assert.Empty(metadata["history"]!.AsArray());
        await Error(await employer.GetAsync($"applications/{id}/cv"), 403, "FORBIDDEN");
        await Error(await Move(other, "REJECTED", 3, "Thu hồi"), 409, "POST_NOT_AVAILABLE");
        await Fixture.Json(await Respond(id, "cancel-confirmation", 4, "Thay đổi"));
        await Error(await Respond(other, "confirm", 3), 409, "CONFIRMATION_NOT_AVAILABLE");
        await Fixture.Json(await Respond(other, "decline", 3));
        Assert.Equal(0, await stats.CountConfirmationsNeedingReviewAsync(Term, DateTime.UtcNow, default));
    }

    [Theory]
    [InlineData("CLOSED", false)]
    [InlineData("SUSPENDED", false)]
    [InlineData("SUSPENDED", true)]
    [InlineData("LOCKED", true)]
    public async Task BlockingCommitIsObservedAfterLockWait(string state, bool confirming)
    {
        var id = confirming ? await Offer() : "";
        using var scope = Scope();
        var db = scope.ServiceProvider.GetRequiredService<DemoDb>();
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM auth_users WHERE id={Key(3)} FOR UPDATE");
        if (state == "LOCKED")
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE auth_users SET status='LOCKED', token_version=token_version+1 WHERE id={Key(3)}");
        else
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE internship_posts SET status={state} WHERE id={Key(101)}");
        var pending = confirming ? Respond(id, "confirm", 3) : Apply();
        await Task.Delay(150);
        Assert.False(pending.IsCompleted);
        await tx.CommitAsync();
        await Error(await pending, 409, confirming ? "CONFIRMATION_NOT_AVAILABLE" : "POST_NOT_AVAILABLE");
        if (state == "LOCKED") await Error(await employer.GetAsync($"applications/{id}/cv"), 401, "UNAUTHENTICATED");
        var stats = scope.ServiceProvider.GetRequiredService<IApplicationStatsPort>();
        Assert.Equal(0, await stats.CountConfirmedStudentsAsync(Term, default));
        Assert.Equal(confirming ? 1 : 0, await stats.CountAllAsync(Term, default));
    }

    [Fact]
    public async Task HistoryWriteFailureRollsBackConfirmationVersionAndState()
    {
        var id = await Offer();
        using var scope = Scope();
        var db = scope.ServiceProvider.GetRequiredService<DemoDb>();
        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE application_status_history ADD CONSTRAINT test_no_confirm CHECK (to_status <> 'CONFIRMED')");
        try
        {
            await Error(await Respond(id, "confirm", 3), 500, "INTERNAL_ERROR");
            var row = await Fixture.Json(await student.GetAsync($"applications/{id}"));
            Assert.Equal(3, (int)row["version"]!);
            Assert.Equal(3, row["history"]!.AsArray().Count);
            Assert.Equal("ACCEPTED", (string?)row["status"]);
            Assert.Null(row["confirmation"]);
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE application_status_history DROP CHECK test_no_confirm");
        }
        await Fixture.Json(await Respond(id, "confirm", 3));
    }

    [Fact]
    public async Task ExpiredPostRejectsOnlyNewSubmissions()
    {
        var id = await Id(await Apply());
        using var scope = Scope();
        var db = scope.ServiceProvider.GetRequiredService<DemoDb>();
        await db.Database.ExecuteSqlRawAsync("UPDATE internship_posts SET deadline_at=UTC_TIMESTAMP()");
        await Error(await Apply(102), 409, "POST_NOT_AVAILABLE");
        await Fixture.Json(await Move(id, "VIEWED", 1));
        await Fixture.Json(await Move(id, "ACCEPTED", 2));
        var row = await Fixture.Json(await Respond(id, "confirm", 3));
        Assert.False((bool)row["confirmation"]!["needsReview"]!);
    }

    [Fact]
    public async Task ValidateInputsAndImmutableArchivedCv()
    {
        await Error(await Apply(cv: 12), 404, "CV_NOT_FOUND");
        await Error(await Apply(cv: 14), 409, "CV_NOT_SELECTABLE");
        await Error(await student.GetAsync("applications/me?pageSize=101"), 400, "VALIDATION_ERROR");
        await Error(await student.PostAsJsonAsync("applications", new { postId = Key(101), cvId = Key(11),
            note = new string('x', 2001) }), 400, "VALIDATION_ERROR");
        var id = await Offer();
        using var scope = Scope();
        var db = scope.ServiceProvider.GetRequiredService<DemoDb>();
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE student_cvs SET archived_at=UTC_TIMESTAMP() WHERE id={Key(11)}");
        await Error(await Apply(102), 409, "CV_NOT_SELECTABLE");
        Assert.Equal(DemoPdf.Bytes, await employer.GetByteArrayAsync($"applications/{id}/cv"));
        await Fixture.Json(await Move(id, "REJECTED", 3, "Hết vị trí"));
        await Error(await Respond(id, "confirm", 4), 409, "INVALID_STATE_TRANSITION");
        await db.Database.ExecuteSqlRawAsync("UPDATE student_profiles SET complete=0");
        await Error(await Apply(102, 13), 409, "PROFILE_INCOMPLETE");
    }
}
