using System.Net.Http.Json;
using Internship.Modules.Students;
using Internship.SharedContracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Students.Tests.ApiFixture;

namespace Students.Tests;
public sealed partial class StudentsApiTests
{
    [Theory][InlineData(null, null)][InlineData("", null)][InlineData("   ", null)][InlineData("  Năm 5  ", "Năm 5")]
    public async Task Other_year_is_optional_and_roundtrips(string? note, string? expected)
    {
        var (c, _) = await f.User();
        (await c.PutAsJsonAsync("/api/v1/students/me", Input(1) with { YearOfStudy = 0, YearOfStudyOther = note }, Json)).EnsureSuccessStatusCode();
        var p = await Profile(c); Assert.Equal(0, p.YearOfStudy); Assert.Equal(expected, p.YearOfStudyOther);
        (await c.PutAsJsonAsync("/api/v1/students/me", Input(p.Version) with { YearOfStudy = 4, YearOfStudyOther = "obsolete" }, Json)).EnsureSuccessStatusCode();
        Assert.Null((await Profile(c)).YearOfStudyOther);
    }
    [Fact] public async Task Legacy_years_still_work_and_other_note_has_a_limit()
    {
        var (c, _) = await f.User();
        (await c.PutAsJsonAsync("/api/v1/students/me", Input(1) with { YearOfStudy = 5 }, Json)).EnsureSuccessStatusCode();
        Assert.Equal(5, (await Profile(c)).YearOfStudy);
        await AssertError(await c.PutAsJsonAsync("/api/v1/students/me", Input(2) with { YearOfStudy = 0, YearOfStudyOther = new('x', 101) }, Json), 400, "VALIDATION_ERROR");
        Assert.Equal(2, (await Profile(c)).Version);
    }
    [Fact] public async Task City_preferences_roundtrip_deduplicate_and_survive_legacy_clients()
    {
        var (c, _) = await f.User();
        var input = Input(1) with { PreferredProvinceCodes = ["DT", "HCM"], PreferredLocations = [
            new("DT", ["DT_CAO_LANH", "DT_CAO_LANH"]), new("HCM", ["HCM_THU_DUC"]) ] };
        (await c.PutAsJsonAsync("/api/v1/students/me", input, Json)).EnsureSuccessStatusCode();
        var p = await Profile(c); Assert.Equal(["DT", "HCM"], p.PreferredProvinceCodes);
        Assert.Equal(["DT_CAO_LANH"], p.PreferredLocations!.Single(x => x.ProvinceCode == "DT").CityCodes);
        // Existing M3/M5 matching port still sees the original province-only projection.
        await using var scope = f.Factory.Services.CreateAsyncScope();
        var port = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<IStudentReadPort>(scope.ServiceProvider);
        Assert.Equal(p.PreferredProvinceCodes, (await port.GetMatchAsync(p.StudentUserId, default))!.PreferredProvinceCodes);
        (await c.PutAsJsonAsync("/api/v1/students/me", Input(2) with { PreferredProvinceCodes = ["DT"] }, Json)).EnsureSuccessStatusCode();
        p = await Profile(c); Assert.Single(p.PreferredLocations!); Assert.Equal(["DT_CAO_LANH"], p.PreferredLocations![0].CityCodes);
        (await c.PutAsJsonAsync("/api/v1/students/me", Input(3) with { PreferredProvinceCodes = [], PreferredLocations = [] }, Json)).EnsureSuccessStatusCode();
        p = await Profile(c); Assert.Empty(p.PreferredLocations!); Assert.Empty(p.PreferredProvinceCodes);
    }
    [Theory][InlineData("wrong-parent")][InlineData("unknown")][InlineData("missing-province")][InlineData("null-cities")][InlineData("null-item")][InlineData("too-many")]
    public async Task Invalid_city_preferences_are_rejected_before_mutation(string kind)
    {
        var (c, _) = await f.User();
        PreferredLocationInput[] locations = kind switch {
            "wrong-parent" => [new("HN", ["DT_CAO_LANH"])], "unknown" => [new("HN", ["XX"])],
            "missing-province" => [new("DT", [])], "null-cities" => [new("HN", null!)],
            "null-item" => [null!], _ => Enumerable.Repeat(new PreferredLocationInput("HN", []), 35).ToArray() };
        await AssertError(await c.PutAsJsonAsync("/api/v1/students/me", Input(1) with { PreferredLocations = locations }, Json), 400, "VALIDATION_ERROR");
        Assert.Equal(1, (await Profile(c)).Version);
    }
    [Fact] public async Task Catalogs_offer_all_34_provinces_and_only_valid_city_parents()
    {
        var provinces = await Read<CatalogItem[]>(await f.Factory.CreateClient().GetAsync("/api/v1/catalogs/provinces"));
        var cities = await Read<CityCatalogItem[]>(await f.Factory.CreateClient().GetAsync("/api/v1/catalogs/cities"));
        Assert.Equal(34, provinces.Length); Assert.Equal(34, provinces.Select(x => x.Code).Distinct().Count());
        Assert.Equal(cities.Length, cities.Select(x => x.Code).Distinct().Count());
        Assert.All(provinces, province => Assert.Contains(cities, city => city.ProvinceCode == province.Code));
        Assert.All(cities, city => Assert.Contains(provinces, province => province.Code == city.ProvinceCode));
    }
    [Fact] public async Task Restore_referenced_cv_preserves_bytes_history_and_requires_explicit_default()
    {
        var (c, id) = await f.User(); var cv = await Read<CvRef>(await Upload(c));
        // Compare persisted datetime2(6) values before/after, rather than the 100ns upload clock.
        var before = Assert.Single((await Read<Page<CvRef>>(await c.GetAsync("/api/v1/students/me/cvs"))).Items);
        (await c.PutAsJsonAsync("/api/v1/students/me/default-cv", new DefaultCvInput(cv.CvId, 2), Json)).EnsureSuccessStatusCode();
        await f.WithDb(async db => { db.DevCvReferences.Add(new() { CvId = cv.CvId }); return await db.SaveChangesAsync(); });
        (await c.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/archive", new VersionInput(3), Json)).EnsureSuccessStatusCode();
        Assert.Equal(204, (int)(await c.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/restore", new VersionInput(4), Json)).StatusCode);
        var p = await Profile(c); Assert.Null(p.DefaultCvId); Assert.Equal(5, p.Version);
        var active = await Read<Page<CvRef>>(await c.GetAsync("/api/v1/students/me/cvs")); Assert.Null(Assert.Single(active.Items).ArchivedAt);
        Assert.Equal(cv.CvId, active.Items[0].CvId); Assert.Equal(before.CreatedAt, active.Items[0].CreatedAt);
        Assert.Equal(Pdf, await (await c.GetAsync($"/api/v1/students/me/cvs/{cv.CvId}/file")).Content.ReadAsByteArrayAsync());
        Assert.True(await f.WithDb(db => db.DevCvReferences.AnyAsync(x => x.CvId == cv.CvId)));
        await AssertError(await c.DeleteAsync($"/api/v1/students/me/cvs/{cv.CvId}?expectedVersion=5"), 409, "CV_IN_USE");
    }
    [Fact] public async Task Restore_checks_owner_role_stale_state_and_quota_without_mutation()
    {
        var (c, _) = await f.User(); var cv = await Read<CvRef>(await Upload(c));
        var route = $"/api/v1/students/me/cvs/{cv.CvId}/restore";
        await AssertError(await c.PostAsJsonAsync(route, new VersionInput(2), Json), 409, "INVALID_STATE_TRANSITION");
        (await c.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/archive", new VersionInput(2), Json)).EnsureSuccessStatusCode();
        await AssertError(await c.PostAsJsonAsync(route, new VersionInput(2), Json), 409, "VERSION_CONFLICT");
        var (other, _) = await f.User(); await AssertError(await other.PostAsJsonAsync(route, new VersionInput(1), Json), 404, "CV_NOT_FOUND");
        var (employer, _) = await f.User("EMPLOYER"); await AssertError(await employer.PostAsJsonAsync(route, new VersionInput(1), Json), 403, "FORBIDDEN");
        await AssertError(await f.Factory.CreateClient().PostAsJsonAsync(route, new VersionInput(1), Json), 401, "UNAUTHENTICATED");
        for (var i = 0; i < 3; i++) (await Upload(c)).EnsureSuccessStatusCode();
        await AssertError(await c.PostAsJsonAsync(route, new VersionInput(6), Json), 409, "CV_LIMIT_REACHED");
        Assert.Equal(6, (await Profile(c)).Version);
        Assert.NotNull((await Read<Page<CvRef>>(await c.GetAsync("/api/v1/students/me/cvs?includeArchived=true"))).Items.Single(x => x.CvId == cv.CvId).ArchivedAt);
    }
    [Fact] public async Task Concurrent_restore_and_upload_cannot_exceed_three_active_cvs()
    {
        var (c, id) = await f.User(); var cv = await Read<CvRef>(await Upload(c));
        (await c.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/archive", new VersionInput(2), Json)).EnsureSuccessStatusCode();
        (await Upload(c)).EnsureSuccessStatusCode(); (await Upload(c)).EnsureSuccessStatusCode();
        var restore = c.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/restore", new VersionInput(5), Json); var upload = Upload(c);
        await Task.WhenAll(restore, upload);
        var status = new[] { (int)(await restore).StatusCode, (int)(await upload).StatusCode };
        Assert.Equal(1, status.Count(s => s is 201 or 204)); Assert.Equal(1, status.Count(s => s == 409));
        Assert.Equal(3, await f.WithDb(db => db.StudentCvs.CountAsync(x => x.StudentUserId == id && x.ArchivedAt == null)));
        Assert.Equal(6, (await Profile(c)).Version);
    }
    [Fact] public async Task Concurrent_restore_of_same_cv_only_increments_version_once()
    {
        var (c, _) = await f.User(); var cv = await Read<CvRef>(await Upload(c));
        (await c.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/archive", new VersionInput(2), Json)).EnsureSuccessStatusCode();
        var responses = await Task.WhenAll(c.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/restore", new VersionInput(3), Json), c.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/restore", new VersionInput(3), Json));
        Assert.Equal([204, 409], responses.Select(x => (int)x.StatusCode).Order()); Assert.Equal(4, (await Profile(c)).Version);
    }
}
