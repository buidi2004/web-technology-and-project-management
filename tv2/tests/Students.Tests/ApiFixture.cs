using System.Net.Http.Json;
using System.Text.Json;
using Internship.DevHost;
using Internship.SharedContracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Students.Tests;

public sealed class ApiFixture : IAsyncLifetime
{
    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public string StorageRoot { get; } = Path.Combine(Path.GetTempPath(), "internhub-m2-tests", Guid.NewGuid().ToString("N"));
    private string Connection { get; set; } = "";
    public static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web) { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };
    public async Task InitializeAsync()
    {
        var raw = Environment.GetEnvironmentVariable("M2_TEST_CONNECTION") ?? throw new InvalidOperationException("Set M2_TEST_CONNECTION to real SQL Server 2022. Never substitute InMemory.");
        var cs = new SqlConnectionStringBuilder(raw) { InitialCatalog = "m2_test_" + Guid.NewGuid().ToString("N") }; Connection = cs.ConnectionString;
        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            { ["ConnectionStrings:SqlServer"] = Connection, ["Dev:Initialize"] = "true", ["Students:StorageRoot"] = StorageRoot, ["Logging:LogLevel:Default"] = "Warning" }));
        });
        using var client = Factory.CreateClient(); var health = await client.GetAsync("/health"); health.EnsureSuccessStatusCode();
    }
    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(Connection).Options;
        await using var db = new AppDbContext(options); await db.Database.EnsureDeletedAsync();
        // Own generated test directory only. Keep files if cleanup fails for diagnostics.
        if (Directory.Exists(StorageRoot)) Directory.Delete(StorageRoot, true);
    }
    public async Task<T> WithDb<T>(Func<AppDbContext, Task<T>> action)
    { await using var scope = Factory.Services.CreateAsyncScope(); return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>()); }
    public async Task<(HttpClient Client, Guid UserId)> User(string role = "STUDENT", string status = "ACTIVE", bool profile = true)
    {
        var id = Guid.NewGuid();
        await WithDb(async db => { db.DevAccounts.Add(new() { Id = id, Role = role, Status = status, StudentCode = "DEMO" + id.ToString("N")[..8] }); return await db.SaveChangesAsync(); });
        var client = Factory.CreateClient(); client.DefaultRequestHeaders.Add("X-Dev-User", id.ToString());
        if (profile && role == "STUDENT" && status == "ACTIVE") (await client.PutAsJsonAsync("/api/v1/students/me", Input(), Json)).EnsureSuccessStatusCode();
        return (client, id);
    }
    public static StudentProfileInput Input(long version = 0) => new("Sinh viên hư cấu", "IT", 4, "Hồ sơ demo", ["GIT", "SQL"], ["HN"], [WorkMode.HYBRID], new DateOnly(2027, 1, 1), 12, version);
    public static byte[] Pdf => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "fixtures/cv-demo-frontend.pdf"));
    public static byte[] PdfAtSize(int length)
    {
        var text = System.Text.Encoding.ASCII.GetString(Pdf); var xref = text.IndexOf("xref\n", StringComparison.Ordinal); var padding = length - text.Length;
        for (var i = 0; i < 4; i++)
        {
            var prefix = text[..xref] + "%" + new string('x', padding - 2) + "\n";
            var suffix = System.Text.RegularExpressions.Regex.Replace(text[xref..], @"startxref\n\d+", "startxref\n" + prefix.Length);
            var bytes = System.Text.Encoding.ASCII.GetBytes(prefix + suffix);
            if (bytes.Length == length) return bytes;
            padding += length - bytes.Length;
        }
        throw new InvalidOperationException("Could not generate exact PDF size.");
    }
    public static Task<HttpResponseMessage> Upload(HttpClient client, byte[]? bytes = null, string filename = "cv-demo.pdf", string type = "application/pdf")
    {
        var form = new MultipartFormDataContent(); var content = new ByteArrayContent(bytes ?? Pdf); content.Headers.ContentType = new(type); form.Add(content, "file", filename);
        return client.PostAsync("/api/v1/students/me/cvs", form);
    }
    public static async Task<T> Read<T>(HttpResponseMessage response) => (await response.Content.ReadFromJsonAsync<T>(Json))!;
    public static async Task<ProfileDto> Profile(HttpClient c) => await Read<ProfileDto>(await c.GetAsync("/api/v1/students/me"));
    public static async Task AssertError(HttpResponseMessage response, int status, string code)
    {
        Assert.Equal(status, (int)response.StatusCode); var body = await Read<ErrorDto>(response); Assert.Equal(code, body.Code); Assert.False(string.IsNullOrWhiteSpace(body.TraceId));
        Assert.DoesNotContain("stack", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }
}
