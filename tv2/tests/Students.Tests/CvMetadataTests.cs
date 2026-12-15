using System.Net.Http.Json;
using System.Text.Json;
using Internship.SharedContracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Students.Tests.ApiFixture;

namespace Students.Tests;
public sealed partial class StudentsApiTests
{
    [Theory][InlineData(false)][InlineData(true)]
    public async Task Cv_metadata_roundtrips_privately_without_changing_pdf_or_references(bool archived)
    {
        var (c, id) = await f.User();var cv=await Read<CvRef>(await Upload(c));
        var before=await f.WithDb(db=>db.StudentCvs.AsNoTracking().SingleAsync(x=>x.Id==cv.CvId));
        await f.WithDb(async db=>{db.DevCvReferences.Add(new(){CvId=cv.CvId});return await db.SaveChangesAsync();});
        (await c.PutAsJsonAsync("/api/v1/students/me/default-cv",new DefaultCvInput(cv.CvId,2),Json)).EnsureSuccessStatusCode();
        if(archived)(await c.PostAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/archive",new VersionInput(3),Json)).EnsureSuccessStatusCode();
        var version=archived?4:3;
        var result=await c.PutAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/metadata",new CvMetadataInput("  CV Frontend React  ","  Ghi chú riêng\nDự án React  ",version),Json);
        Assert.Equal(200,(int)result.StatusCode);var owned=await Read<OwnerCvDto>(result);
        Assert.Equal("CV Frontend React",owned.DisplayName);Assert.Equal("Ghi chú riêng\nDự án React",owned.PrivateNote);
        Assert.Equal(cv.OriginalFilename,owned.OriginalFilename);
        var list=await Read<Page<OwnerCvDto>>(await c.GetAsync("/api/v1/students/me/cvs?includeArchived=true"));
        Assert.Equal(owned,Assert.Single(list.Items));
        var after=await f.WithDb(db=>db.StudentCvs.AsNoTracking().SingleAsync(x=>x.Id==cv.CvId));
        Assert.Equal(before.FileKey,after.FileKey);Assert.Equal(before.Sha256,after.Sha256);Assert.Equal(before.CreatedAt,after.CreatedAt);Assert.Equal(before.SizeBytes,after.SizeBytes);
        Assert.Equal(Pdf,await (await c.GetAsync($"/api/v1/students/me/cvs/{cv.CvId}/file")).Content.ReadAsByteArrayAsync());
        Assert.True(await f.WithDb(db=>db.DevCvReferences.AnyAsync(x=>x.CvId==cv.CvId)));
        var profile=await Profile(c);Assert.Equal(version+1,profile.Version);Assert.Equal(archived?null:cv.CvId,profile.DefaultCvId);
        await using var scope=f.Factory.Services.CreateAsyncScope();var port=scope.ServiceProvider.GetRequiredService<ICvReadPort>();
        var shared=JsonSerializer.Serialize(await port.GetOwnedAsync(cv.CvId,id,default),Json);
        Assert.DoesNotContain("displayName",shared);Assert.DoesNotContain("privateNote",shared);Assert.DoesNotContain("Ghi chú",shared);
        await AssertError(await c.DeleteAsync($"/api/v1/students/me/cvs/{cv.CvId}?expectedVersion={version+1}"),409,"CV_IN_USE");
    }
    [Theory][InlineData(null,null)][InlineData("","  ")]
    public async Task Cv_metadata_can_be_cleared_without_renaming_original_file(string? name,string? note)
    {
        var(c,_)=await f.User();var cv=await Read<CvRef>(await Upload(c));var route=$"/api/v1/students/me/cvs/{cv.CvId}/metadata";
        (await c.PutAsJsonAsync(route,new CvMetadataInput("Tên riêng","Ghi chú",2),Json)).EnsureSuccessStatusCode();
        var updated=await Read<OwnerCvDto>(await c.PutAsJsonAsync(route,new CvMetadataInput(name,note,3),Json));
        Assert.Null(updated.DisplayName);Assert.Null(updated.PrivateNote);Assert.Equal(cv.OriginalFilename,updated.OriginalFilename);
    }
    [Theory][InlineData("name")][InlineData("note")][InlineData("version")]
    public async Task Invalid_cv_metadata_never_changes_state(string field)
    {
        var(c,_)=await f.User();var cv=await Read<CvRef>(await Upload(c));
        var input=new CvMetadataInput(field=="name"?new('x',101):"Tên",field=="note"?new('x',1001):"Ghi chú",field=="version"?0:2);
        await AssertError(await c.PutAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/metadata",input,Json),400,"VALIDATION_ERROR");
        Assert.Equal(2,(await Profile(c)).Version);var row=await f.WithDb(db=>db.StudentCvs.AsNoTracking().SingleAsync(x=>x.Id==cv.CvId));Assert.Null(row.DisplayName);Assert.Null(row.PrivateNote);
    }
    [Theory][InlineData("displayName")][InlineData("privateNote")][InlineData("expectedVersion")]
    public async Task Missing_cv_metadata_fields_cannot_implicitly_clear_other_values(string missing)
    {
        var(c,_)=await f.User();var cv=await Read<CvRef>(await Upload(c));
        var input=new Dictionary<string,object?>{{"displayName","Tên"},{"privateNote","Ghi chú"},{"expectedVersion",2}};input.Remove(missing);
        await AssertError(await c.PutAsJsonAsync($"/api/v1/students/me/cvs/{cv.CvId}/metadata",input,Json),400,"VALIDATION_ERROR");Assert.Equal(2,(await Profile(c)).Version);
    }
    [Fact] public async Task Cv_metadata_requires_owner_active_student_and_current_version()
    {
        var(c,id)=await f.User();var cv=await Read<CvRef>(await Upload(c));var route=$"/api/v1/students/me/cvs/{cv.CvId}/metadata";
        var input=new CvMetadataInput("Tên","Ghi chú",2);var(other,_)=await f.User();
        await AssertError(await other.PutAsJsonAsync(route,input with {ExpectedVersion=1},Json),404,"CV_NOT_FOUND");
        var(employer,_)=await f.User("EMPLOYER");await AssertError(await employer.PutAsJsonAsync(route,input,Json),403,"FORBIDDEN");
        await AssertError(await f.Factory.CreateClient().PutAsJsonAsync(route,input,Json),401,"UNAUTHENTICATED");
        await AssertError(await c.PutAsJsonAsync(route,input with {ExpectedVersion=1},Json),409,"VERSION_CONFLICT");
        await f.WithDb(async db=>{(await db.DevAccounts.SingleAsync(x=>x.Id==id)).Status="SUSPENDED";return await db.SaveChangesAsync();});
        await AssertError(await c.PutAsJsonAsync(route,input,Json),401,"UNAUTHENTICATED");
        Assert.Equal(2,await f.WithDb(db=>db.StudentProfiles.Where(x=>x.UserId==id).Select(x=>x.Version).SingleAsync()));
    }
    [Fact] public async Task Concurrent_cv_metadata_updates_have_one_winner_without_overwriting_other_fields()
    {
        var(c,_)=await f.User();var cv=await Read<CvRef>(await Upload(c));var route=$"/api/v1/students/me/cvs/{cv.CvId}/metadata";
        var responses=await Task.WhenAll(c.PutAsJsonAsync(route,new CvMetadataInput("A","Note A",2),Json),c.PutAsJsonAsync(route,new CvMetadataInput("B","Note B",2),Json));
        Assert.Equal([200,409],responses.Select(x=>(int)x.StatusCode).Order());Assert.Equal(3,(await Profile(c)).Version);
        var row=Assert.Single((await Read<Page<OwnerCvDto>>(await c.GetAsync("/api/v1/students/me/cvs"))).Items);
        Assert.True((row.DisplayName=="A"&&row.PrivateNote=="Note A")||(row.DisplayName=="B"&&row.PrivateNote=="Note B"));
    }
}
