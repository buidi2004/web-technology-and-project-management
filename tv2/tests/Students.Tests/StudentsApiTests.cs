using System.Net.Http.Json;
using System.Text;
using Internship.DevHost;
using Internship.Modules.Students;
using Internship.SharedContracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Xunit;
using static Students.Tests.ApiFixture;

namespace Students.Tests;
public sealed partial class StudentsApiTests(ApiFixture f) : IClassFixture<ApiFixture>
{
    [Fact] public async Task Concurrent_profile_creation_serializes_missing_profile_key()
    {
        var (client, id) = await f.User(profile: false);
        var responses = await Task.WhenAll(client.PutAsJsonAsync("/api/v1/students/me", Input(), Json), client.PutAsJsonAsync("/api/v1/students/me", Input(), Json));
        Assert.Equal([201, 409], responses.Select(response => (int)response.StatusCode).Order());
        Assert.Equal(1, (await Profile(client)).Version);
        Assert.Equal(1, await f.WithDb(db => db.StudentProfiles.CountAsync(profile => profile.UserId == id)));
    }
    [Theory][InlineData("fullName")][InlineData("majorCode")][InlineData("bio")][InlineData("skillCodes")][InlineData("preferredProvinceCodes")][InlineData("preferredWorkModes")]
    public async Task Null_required_profile_field_returns_fluent_validation_details_without_mutation(string field)
    {
        var (client, _) = await f.User();
        var body = System.Text.Json.JsonSerializer.SerializeToNode(Input(1), Json)!; body[field] = null;
        var response = await client.PutAsJsonAsync("/api/v1/students/me", body, Json);
        Assert.Equal(400, (int)response.StatusCode);
        var error = await Read<ErrorDto>(response);
        Assert.Equal("VALIDATION_ERROR", error.Code); Assert.False(string.IsNullOrWhiteSpace(error.TraceId));
        var details = Assert.IsType<System.Text.Json.JsonElement>(error.Details);
        Assert.True(details.TryGetProperty(field, out var messages)); Assert.NotEmpty(messages.EnumerateArray());
        Assert.Equal(1, (await Profile(client)).Version);
    }
    [Fact] public async Task Development_openapi_serves_the_reviewed_contract()
    {
        using var client = f.Factory.CreateClient(); var response = await client.GetAsync("/openapi/v1.json"); response.EnsureSuccessStatusCode();
        using var document = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("3.1.0", document.RootElement.GetProperty("openapi").GetString());
        Assert.True(document.RootElement.GetProperty("paths").TryGetProperty("/students/me/cvs/{id}/usage", out _));
        Assert.True(document.RootElement.GetProperty("components").GetProperty("schemas").TryGetProperty("ErrorDto", out _));
    }
    [Fact] public async Task Scalar_docs_are_available_in_development()
    {
        using var client = f.Factory.CreateClient(); var response = await client.GetAsync("/scalar"); response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("scalar", html, StringComparison.OrdinalIgnoreCase); Assert.Contains("InternHub", html);
        Assert.Contains("\"url\":\"openapi/v1.json\"", html);
    }
    [Fact] public async Task Cv_usage_reports_reference_and_does_not_mutate_profile_or_file()
    {
        var (c, _) = await f.User(); var uploaded = await Upload(c); uploaded.EnsureSuccessStatusCode(); var cv = await Read<CvRef>(uploaded);
        var unused = await Read<CvUsageDto>(await c.GetAsync($"/api/v1/students/me/cvs/{cv.CvId}/usage"));
        Assert.False(unused.IsReferenced); Assert.True(unused.CanDelete); Assert.Equal(cv.CvId, unused.CvId);
        await f.WithDb(async db => { db.DevCvReferences.Add(new() { CvId = cv.CvId }); return await db.SaveChangesAsync(); });
        var used = await Read<CvUsageDto>(await c.GetAsync($"/api/v1/students/me/cvs/{cv.CvId}/usage"));
        Assert.True(used.IsReferenced); Assert.False(used.CanDelete); Assert.Equal(2, (await Profile(c)).Version);
        (await c.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/archive", new VersionInput(2), Json)).EnsureSuccessStatusCode();
        Assert.True((await Read<CvUsageDto>(await c.GetAsync($"/api/v1/students/me/cvs/{cv.CvId}/usage"))).IsReferenced);
        Assert.Equal(Pdf, await (await c.GetAsync($"/api/v1/students/me/cvs/{cv.CvId}/file")).Content.ReadAsByteArrayAsync());
    }
    [Fact] public async Task Cv_usage_hides_another_students_cv()
    {
        var (owner, _) = await f.User(); var uploaded = await Upload(owner); uploaded.EnsureSuccessStatusCode(); var cv = await Read<CvRef>(uploaded);
        var (other, _) = await f.User(); await AssertError(await other.GetAsync($"/api/v1/students/me/cvs/{cv.CvId}/usage"), 404, "CV_NOT_FOUND");
    }
    [Theory][InlineData("EMPLOYER")][InlineData("SCHOOL_ADMIN")][InlineData("SYSTEM_ADMIN")]
    public async Task Cv_usage_requires_student_role(string role)
    { var (c, _) = await f.User(role); await AssertError(await c.GetAsync($"/api/v1/students/me/cvs/{Guid.NewGuid()}/usage"), 403, "FORBIDDEN"); }
    [Fact] public async Task Cv_usage_requires_authentication()
    { await AssertError(await f.Factory.CreateClient().GetAsync($"/api/v1/students/me/cvs/{Guid.NewGuid()}/usage"), 401, "UNAUTHENTICATED"); }
    private sealed class InterruptingStream(bool cancel) : MemoryStream(Pdf)
    {
        private int reads;
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            if (reads++ == 0) return base.ReadAsync(buffer[..Math.Min(32, buffer.Length)], ct);
            return ValueTask.FromException<int>(cancel ? new OperationCanceledException(new CancellationToken(true)) : new IOException("Interrupted test upload."));
        }
    }
    private sealed class FixtureClock : TimeProvider
    { public override DateTimeOffset GetUtcNow() => new(2027, 1, 2, 3, 4, 5, TimeSpan.Zero); }
    [Fact] public void Module_preserves_clock_registered_by_the_shared_host()
    {
        var services = new ServiceCollection(); var clock = new FixtureClock();
        services.AddSingleton<TimeProvider>(clock); services.AddStudentsModule(new StudentsOptions(f.StorageRoot));
        using var provider = services.BuildServiceProvider(); Assert.Same(clock, provider.GetRequiredService<TimeProvider>());
    }
    [Theory][InlineData(false)][InlineData(true)]
    public async Task Interrupted_upload_removes_staging_and_never_inserts_metadata(bool cancel)
    {
        var (_, id) = await f.User(); await using var scope = f.Factory.Services.CreateAsyncScope();
        var storage = scope.ServiceProvider.GetRequiredService<PrivateCvStorage>();
        var staging = Path.Combine(storage.Root, "staging"); var before = Directory.GetFiles(staging).Order().ToArray();
        var service = scope.ServiceProvider.GetRequiredService<StudentsService>(); await using var stream = new InterruptingStream(cancel);
        if (cancel) await Assert.ThrowsAsync<OperationCanceledException>(() => service.UploadAsync(id, stream, "cv.pdf", "application/pdf", default));
        else await Assert.ThrowsAsync<IOException>(() => service.UploadAsync(id, stream, "cv.pdf", "application/pdf", default));
        Assert.Equal(before, Directory.GetFiles(staging).Order());
        Assert.Equal(0, await f.WithDb(db => db.StudentCvs.CountAsync(x => x.StudentUserId == id)));
    }
    [Fact] public async Task Upload_without_profile_leaves_no_staged_file_or_metadata()
    {
        var (c, id) = await f.User(profile: false); var storage = f.Factory.Services.GetRequiredService<PrivateCvStorage>();
        var staging = Path.Combine(storage.Root, "staging"); var before = Directory.GetFiles(staging).Order().ToArray();
        await AssertError(await Upload(c), 404, "NOT_FOUND");
        Assert.Equal(before, Directory.GetFiles(staging).Order());
        Assert.Equal(0, await f.WithDb(db => db.StudentCvs.CountAsync(x => x.StudentUserId == id)));
    }
    [Fact] public async Task Archive_racing_with_apply_consumer_ports_preserves_a_valid_serial_order()
    {
        var (c, id) = await f.User(); var response = await Upload(c); response.EnsureSuccessStatusCode(); var cv = await Read<CvRef>(response);
        async Task<bool> SubmitThroughPorts()
        {
            await using var scope = f.Factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
            await scope.ServiceProvider.GetRequiredService<IUserReadPort>().LockAccountsAsync([id], default);
            Assert.NotNull(await scope.ServiceProvider.GetRequiredService<IStudentReadPort>().LockStudentAsync(id, default));
            try
            {
                Assert.NotNull(await scope.ServiceProvider.GetRequiredService<ICvReadPort>().LockOwnedForApplyAsync(cv.CvId, id, default));
                db.DevCvReferences.Add(new() { CvId = cv.CvId }); await db.SaveChangesAsync(); await transaction.CommitAsync(); return true;
            }
            catch (ModuleError error) when (error.Code == "CV_NOT_SELECTABLE") { return false; }
        }
        var apply = SubmitThroughPorts(); var archive = c.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/archive", new VersionInput(2), Json);
        await Task.WhenAll(apply, archive); Assert.Equal(204, (int)(await archive).StatusCode);
        Assert.Equal(await apply, await f.WithDb(db => db.DevCvReferences.AnyAsync(x => x.CvId == cv.CvId)));
        Assert.NotNull((await Read<Page<CvRef>>(await c.GetAsync("/api/v1/students/me/cvs?includeArchived=true"))).Items.Single().ArchivedAt);
        Assert.Equal(Pdf, await (await c.GetAsync($"/api/v1/students/me/cvs/{cv.CvId}/file")).Content.ReadAsByteArrayAsync());
    }
    [Theory][InlineData("Production")][InlineData("Integration")]
    public void Development_harness_refuses_release_environments(string environment)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment(environment));
        var ex = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
        Assert.Contains("Development-only", ex.Message);
    }
    [Fact] public async Task Anonymous_401() => await AssertError(await f.Factory.CreateClient().GetAsync("/api/v1/students/me"), 401, "UNAUTHENTICATED");
    [Theory][InlineData("EMPLOYER")][InlineData("SCHOOL_ADMIN")][InlineData("SYSTEM_ADMIN")]
    public async Task Wrong_role_403(string role)
    { var (c, _) = await f.User(role); await AssertError(await c.GetAsync("/api/v1/students/me/cvs"), 403, "FORBIDDEN"); }
    [Fact] public async Task Locked_account_401()
    { var (c, _) = await f.User(status: "LOCKED"); await AssertError(await c.GetAsync("/api/v1/students/me"), 401, "UNAUTHENTICATED"); }
    [Fact] public async Task Create_read_update_deduplicates_and_increments_version()
    {
        var (c, id) = await f.User(profile: false); await AssertError(await c.GetAsync("/api/v1/students/me"), 404, "NOT_FOUND");
        var r = await c.PutAsJsonAsync("/api/v1/students/me", Input() with { FullName = "  An Demo  ", SkillCodes = ["GIT", "GIT", "SQL"] }, Json);
        Assert.Equal(201, (int)r.StatusCode); var p = await Read<ProfileDto>(r); Assert.Equal(1, p.Version); Assert.Equal("An Demo", p.FullName); Assert.Equal(2, p.SkillCodes.Length); Assert.True(p.ProfileComplete); Assert.Equal(id, p.StudentUserId);
        var updated = await Read<ProfileDto>(await c.PutAsJsonAsync("/api/v1/students/me", Input(1) with { SkillCodes = ["SQL", "REACT"], PreferredProvinceCodes = [], PreferredWorkModes = [] }, Json));
        Assert.Equal(2, updated.Version); Assert.Equal(["REACT", "SQL"], updated.SkillCodes); Assert.Empty(updated.PreferredProvinceCodes);
    }
    [Fact] public async Task Student_code_in_payload_is_rejected()
    { var (c, _) = await f.User(); var json = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(Input(1), Json))!; json["studentCode"] = "CHANGED"; await AssertError(await c.PutAsync("/api/v1/students/me", new StringContent(json.ToJsonString(), Encoding.UTF8, "application/json")), 400, "VALIDATION_ERROR"); }
    [Fact] public async Task Missing_expected_version_is_400_even_on_create()
    {
        var (c, _) = await f.User(profile: false); var json = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(Input(), Json))!.AsObject(); json.Remove("expectedVersion");
        await AssertError(await c.PutAsync("/api/v1/students/me", new StringContent(json.ToJsonString(), Encoding.UTF8, "application/json")), 400, "VALIDATION_ERROR");
    }
    [Theory][InlineData("name")][InlineData("major")][InlineData("year")][InlineData("bio")][InlineData("skill")][InlineData("province")][InlineData("duration")]
    public async Task Invalid_profile_does_not_change_state(string field)
    {
        var (c, _) = await f.User(); var input = field switch { "name" => Input(1) with { FullName = " " }, "major" => Input(1) with { MajorCode = "UNKNOWN" }, "year" => Input(1) with { YearOfStudy = 9 }, "bio" => Input(1) with { Bio = new('a', 2001) }, "skill" => Input(1) with { SkillCodes = ["INVALID"] }, "province" => Input(1) with { PreferredProvinceCodes = ["XX"] }, _ => Input(1) with { PreferredDurationWeeks = 53 } };
        await AssertError(await c.PutAsJsonAsync("/api/v1/students/me", input, Json), 400, "VALIDATION_ERROR"); Assert.Equal(1, (await Profile(c)).Version);
    }
    [Fact] public async Task Stale_profile_preserves_collections()
    {
        var (c, _) = await f.User(); (await c.PutAsJsonAsync("/api/v1/students/me", Input(1) with { SkillCodes = ["REACT"] }, Json)).EnsureSuccessStatusCode();
        await AssertError(await c.PutAsJsonAsync("/api/v1/students/me", Input(1) with { SkillCodes = ["PYTHON"] }, Json), 409, "VERSION_CONFLICT"); Assert.Equal(["REACT"], (await Profile(c)).SkillCodes);
    }
    [Fact] public async Task Concurrent_profile_updates_exactly_one_succeeds()
    {
        var (c, _) = await f.User(); var results = await Task.WhenAll(c.PutAsJsonAsync("/api/v1/students/me", Input(1) with { SkillCodes = ["REACT"] }, Json), c.PutAsJsonAsync("/api/v1/students/me", Input(1) with { SkillCodes = ["PYTHON"] }, Json));
        Assert.Equal([200, 409], results.Select(r => (int)r.StatusCode).Order()); Assert.Equal(2, (await Profile(c)).Version);
    }
    [Theory][InlineData("signature")][InlineData("parser")][InlineData("extension")][InlineData("mime")][InlineData("empty")]
    public async Task Invalid_PDF_has_no_metadata(string kind)
    {
        var (c, id) = await f.User(); var bytes = kind switch { "signature" => Encoding.UTF8.GetBytes("<html>fake PDF</html>"), "parser" => Encoding.UTF8.GetBytes("%PDF-1.7\nnot a valid pdf\n%%EOF"), "empty" => [], _ => Pdf };
        await AssertError(await Upload(c, bytes, kind == "extension" ? "cv.exe" : "cv.pdf", kind == "mime" ? "text/plain" : "application/pdf"), 400, "VALIDATION_ERROR");
        Assert.Equal(0, await f.WithDb(db => db.StudentCvs.CountAsync(x => x.StudentUserId == id))); Assert.Equal(1, (await Profile(c)).Version);
    }
    [Fact] public async Task Above_5MiB_is_413()
    { var (c, _) = await f.User(); await AssertError(await Upload(c, new byte[5 * 1024 * 1024 + 1]), 413, "FILE_TOO_LARGE"); }
    [Fact] public async Task Exactly_5MiB_valid_pdf_is_accepted()
    { var (c, _) = await f.User(); var response = await Upload(c, PdfAtSize(5 * 1024 * 1024)); Assert.Equal(201, (int)response.StatusCode); }
    [Fact] public async Task Valid_pdf_download_is_private_and_identical()
    {
        var (c, _) = await f.User(); var cv = await Read<CvRef>(await Upload(c)); var r = await c.GetAsync($"/api/v1/students/me/cvs/{cv.CvId}/file");
        Assert.Equal(Pdf, await r.Content.ReadAsByteArrayAsync()); Assert.Equal("application/pdf", r.Content.Headers.ContentType?.MediaType); Assert.Equal("attachment", r.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single()); Assert.Contains("no-store", r.Headers.CacheControl!.ToString());
        var json = await (await c.GetAsync("/api/v1/students/me/cvs")).Content.ReadAsStringAsync(); Assert.DoesNotContain("fileKey", json); Assert.DoesNotContain("sha256", json); Assert.Contains("\"page\":1", json); Assert.Contains("Z\"", json);
    }
    [Fact] public async Task Ownership_hidden_for_download_default_archive_delete()
    {
        var (owner, _) = await f.User(); var cv = await Read<CvRef>(await Upload(owner)); var (other, _) = await f.User();
        await AssertError(await other.GetAsync($"/api/v1/students/me/cvs/{cv.CvId}/file"), 404, "CV_NOT_FOUND");
        await AssertError(await other.PutAsJsonAsync("/api/v1/students/me/default-cv", new DefaultCvInput(cv.CvId, 1), Json), 404, "CV_NOT_FOUND");
        await AssertError(await other.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/archive", new VersionInput(1), Json), 404, "CV_NOT_FOUND");
        await AssertError(await other.DeleteAsync($"/api/v1/students/me/cvs/{cv.CvId}?expectedVersion=1"), 404, "CV_NOT_FOUND");
    }
    [Fact] public async Task Archive_referenced_default_preserves_bytes_and_blocks_apply_delete()
    {
        var (c, id) = await f.User(); var cv = await Read<CvRef>(await Upload(c));
        (await c.PutAsJsonAsync("/api/v1/students/me/default-cv", new DefaultCvInput(cv.CvId, 2), Json)).EnsureSuccessStatusCode();
        await f.WithDb(async db => { db.DevCvReferences.Add(new() { CvId = cv.CvId }); return await db.SaveChangesAsync(); });
        Assert.Equal(204, (int)(await c.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/archive", new VersionInput(3), Json)).StatusCode);
        Assert.Null((await Profile(c)).DefaultCvId); Assert.Empty((await Read<Page<CvRef>>(await c.GetAsync("/api/v1/students/me/cvs"))).Items);
        Assert.Single((await Read<Page<CvRef>>(await c.GetAsync("/api/v1/students/me/cvs?includeArchived=true"))).Items);
        Assert.Equal(Pdf, await (await c.GetAsync($"/api/v1/students/me/cvs/{cv.CvId}/file")).Content.ReadAsByteArrayAsync());
        await AssertError(await c.DeleteAsync($"/api/v1/students/me/cvs/{cv.CvId}?expectedVersion=4"), 409, "CV_IN_USE");
        await AssertError(await c.PutAsJsonAsync("/api/v1/students/me/default-cv", new DefaultCvInput(cv.CvId, 4), Json), 409, "CV_NOT_SELECTABLE");
        await using var scope = f.Factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); await using var tx = await db.Database.BeginTransactionAsync();
        var port = scope.ServiceProvider.GetRequiredService<ICvReadPort>(); var ex = await Assert.ThrowsAsync<ModuleError>(() => port.LockOwnedForApplyAsync(cv.CvId, id, default)); Assert.Equal("CV_NOT_SELECTABLE", ex.Code);
    }
    [Fact] public async Task Two_uploads_at_active_limit_only_one_commits()
    {
        var (c, id) = await f.User(); (await Upload(c)).EnsureSuccessStatusCode(); (await Upload(c)).EnsureSuccessStatusCode();
        var results = await Task.WhenAll(Upload(c), Upload(c)); Assert.Equal([201, 409], results.Select(x => (int)x.StatusCode).Order());
        Assert.Equal(3, await f.WithDb(db => db.StudentCvs.CountAsync(x => x.StudentUserId == id && x.ArchivedAt == null))); Assert.Equal(4, (await Profile(c)).Version);
    }
    [Fact] public async Task Total_quota_includes_archived_and_serializes_uploads()
    {
        var (c, id) = await f.User();
        // Metadata boundary fixture: ten archived rows of <=5MiB totaling 49MiB; actual request PDFs are 1MiB.
        await f.WithDb(async db => { for (var i = 0; i < 10; i++) db.StudentCvs.Add(new StudentCv { Id = Guid.NewGuid(), StudentUserId = id, Filename = "quota-fixture.pdf", FileKey = Guid.NewGuid().ToString("N"), Sha256 = new('a', 64), SizeBytes = (i == 9 ? 4 : 5) * 1024 * 1024, CreatedAt = DateTime.UtcNow, ArchivedAt = DateTime.UtcNow }); return await db.SaveChangesAsync(); });
        var bytes = PdfAtSize(1024 * 1024);
        var results = await Task.WhenAll(Upload(c, bytes), Upload(c, bytes)); Assert.Equal([201, 409], results.Select(x => (int)x.StatusCode).Order());
        Assert.Equal(50 * 1024 * 1024, await f.WithDb(db => db.StudentCvs.Where(x => x.StudentUserId == id).SumAsync(x => x.SizeBytes)));
    }
    [Fact] public async Task Delete_unused_default_clears_FK_and_removes_metadata()
    {
        var (c, _) = await f.User(); var cv = await Read<CvRef>(await Upload(c)); (await c.PutAsJsonAsync("/api/v1/students/me/default-cv", new DefaultCvInput(cv.CvId, 2), Json)).EnsureSuccessStatusCode();
        Assert.Equal(204, (int)(await c.DeleteAsync($"/api/v1/students/me/cvs/{cv.CvId}?expectedVersion=3")).StatusCode);
        Assert.Null((await Profile(c)).DefaultCvId); Assert.Equal(4, (await Profile(c)).Version); await AssertError(await c.GetAsync($"/api/v1/students/me/cvs/{cv.CvId}/file"), 404, "CV_NOT_FOUND");
    }
    [Fact] public async Task Stale_cv_operations_do_not_change_metadata()
    {
        var (c, _) = await f.User(); var cv = await Read<CvRef>(await Upload(c));
        await AssertError(await c.PutAsJsonAsync("/api/v1/students/me/default-cv", new DefaultCvInput(cv.CvId, 1), Json), 409, "VERSION_CONFLICT");
        await AssertError(await c.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/archive", new VersionInput(1), Json), 409, "VERSION_CONFLICT");
        await AssertError(await c.DeleteAsync($"/api/v1/students/me/cvs/{cv.CvId}?expectedVersion=1"), 409, "VERSION_CONFLICT"); Assert.Equal(2, (await Profile(c)).Version);
    }
    [Fact] public async Task Changing_default_does_not_change_referenced_cv()
    {
        var (c, _) = await f.User(); var a = await Read<CvRef>(await Upload(c)); var b = await Read<CvRef>(await Upload(c));
        await f.WithDb(async db => { db.DevCvReferences.Add(new() { CvId = a.CvId }); return await db.SaveChangesAsync(); });
        (await c.PutAsJsonAsync("/api/v1/students/me/default-cv", new DefaultCvInput(b.CvId, 3), Json)).EnsureSuccessStatusCode();
        Assert.True(await f.WithDb(db => db.DevCvReferences.AnyAsync(x => x.CvId == a.CvId))); Assert.Equal(Pdf, await (await c.GetAsync($"/api/v1/students/me/cvs/{a.CvId}/file")).Content.ReadAsByteArrayAsync());
    }
    [Theory][InlineData("page=0")][InlineData("pageSize=101")][InlineData("includeArchived=oops")][InlineData("page=abc")]
    public async Task Invalid_paging_is_400(string query)
    { var (c, _) = await f.User(); await AssertError(await c.GetAsync("/api/v1/students/me/cvs?" + query), 400, "VALIDATION_ERROR"); }
    [Fact] public async Task Ports_missing_is_null_and_lock_requires_transaction()
    {
        await using var scope = f.Factory.Services.CreateAsyncScope(); var student = scope.ServiceProvider.GetRequiredService<IStudentReadPort>();
        Assert.Null(await student.GetMatchAsync(Guid.NewGuid(), default)); Assert.Null(await student.GetSummaryAsync(Guid.NewGuid(), default));
        await Assert.ThrowsAsync<InvalidOperationException>(() => student.LockStudentAsync(Guid.NewGuid(), default));
        var cv = scope.ServiceProvider.GetRequiredService<ICvReadPort>(); Assert.Null(await cv.GetOwnedAsync(Guid.NewGuid(), Guid.NewGuid(), default)); Assert.Null(await cv.OpenContentAsync(Guid.NewGuid(), default));
    }
    [Fact] public async Task Cleanup_preserves_existing_metadata_then_deletes_after_commit()
    {
        var (c, _) = await f.User(); var uploaded = await Upload(c); uploaded.EnsureSuccessStatusCode(); var cv = await Read<CvRef>(uploaded);
        var key = await f.WithDb(db => db.StudentCvs.Where(x => x.Id == cv.CvId).Select(x => x.FileKey).SingleAsync());
        await using var scope = f.Factory.Services.CreateAsyncScope(); var storage = scope.ServiceProvider.GetRequiredService<PrivateCvStorage>(); var cleanup = scope.ServiceProvider.GetRequiredService<CvCleanupService>();
        storage.QueueDeletion(key); await cleanup.SweepAsync(default); await using (var content = storage.Open(key)) Assert.NotNull(content);
        Assert.Contains(key, storage.PendingKeys());
        Assert.Equal(204, (int)(await c.DeleteAsync($"/api/v1/students/me/cvs/{cv.CvId}?expectedVersion=2")).StatusCode);
        await cleanup.SweepAsync(default); Assert.Null(storage.Open(key)); Assert.DoesNotContain(key, storage.PendingKeys());
    }
    private sealed class FalseReferencePort : IApplicationReadPort
    { public Task<bool> IsCvReferencedAsync(Guid cvId, CancellationToken ct) => Task.FromResult(false); }
    [Fact] public async Task Foreign_key_RESTRICT_rolls_back_even_if_reference_port_is_wrong()
    {
        var (c, id) = await f.User(); var upload = await Upload(c); upload.EnsureSuccessStatusCode(); var cv = await Read<CvRef>(upload);
        await f.WithDb(async db => { db.DevCvReferences.Add(new() { CvId = cv.CvId }); return await db.SaveChangesAsync(); });
        using var factory = f.Factory.WithWebHostBuilder(b => b.ConfigureServices(s => s.AddScoped<IApplicationReadPort, FalseReferencePort>()));
        using var client = factory.CreateClient(); client.DefaultRequestHeaders.Add("X-Dev-User", id.ToString());
        await AssertError(await client.DeleteAsync($"/api/v1/students/me/cvs/{cv.CvId}?expectedVersion=2"), 409, "CV_IN_USE");
        Assert.Equal(2, (await Profile(c)).Version);
        Assert.Equal(Pdf, await (await c.GetAsync($"/api/v1/students/me/cvs/{cv.CvId}/file")).Content.ReadAsByteArrayAsync());
    }
    [Fact] public async Task Cleanup_retries_IO_failure_without_starving_other_jobs()
    {
        await using var scope = f.Factory.Services.CreateAsyncScope(); var storage = scope.ServiceProvider.GetRequiredService<PrivateCvStorage>(); var cleanup = scope.ServiceProvider.GetRequiredService<CvCleanupService>();
        var blocked = Guid.NewGuid().ToString("N"); var available = Guid.NewGuid().ToString("N");
        var blockedPath = Path.Combine(storage.Root, blocked + ".pdf"); Directory.CreateDirectory(blockedPath);
        await File.WriteAllTextAsync(Path.Combine(storage.Root, available + ".pdf"), "orphan cleanup test fixture");
        storage.QueueDeletion(blocked); storage.QueueDeletion(available); await cleanup.SweepAsync(default);
        Assert.Contains(blocked, storage.PendingKeys()); Assert.DoesNotContain(available, storage.PendingKeys());
        Directory.Delete(blockedPath); await cleanup.SweepAsync(default); Assert.DoesNotContain(blocked, storage.PendingKeys());
    }
}
