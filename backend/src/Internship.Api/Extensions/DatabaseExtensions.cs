using System.Data.Common;
using System.Text.RegularExpressions;
using Internship.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Internship.Api.Extensions;

public static partial class DatabaseExtensions
{
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("Database");

        try
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (db.Database.GetMigrations().Any())
                await db.Database.MigrateAsync();
            else if (!await db.Database.EnsureCreatedAsync())
                await EnsureMissingTablesAsync(db, logger);

            if (app.Configuration.GetValue("Seed:Enabled", true))
            {
                await scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync();
                await scope.ServiceProvider.GetRequiredService<KnowledgeBaseSeeder>().SeedAsync();
            }

            logger.LogInformation("Database đã sẵn sàng");
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Không kết nối/migrate được database. Kiểm tra ConnectionStrings:Default hoặc chạy docker compose up -d.");
            throw;
        }

        // Đánh chỉ mục kho tri thức RAG; lỗi (ví dụ API embedding từ xa không phản hồi) không chặn khởi động.
        try
        {
            var n = await scope.ServiceProvider.GetRequiredService<KnowledgeBaseSeeder>().EnsureIndexedAsync();
            if (n > 0) logger.LogInformation("Đã đánh chỉ mục {Count} tài liệu tri thức RAG", n);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Chưa đánh chỉ mục được kho tri thức RAG; Giáo vụ có thể chạy lại tại /api/admin/kb/reindex");
        }
    }

    /// <summary>
    /// Dự án dùng EnsureCreated (chưa có migration) nên DB cũ không tự có bảng mới. Tạo các bảng còn thiếu
    /// (ví dụ kb_documents, kb_chunks, chat_sessions, chat_messages) từ script tạo schema của EF, không đụng bảng đã có.
    /// </summary>
    private static async Task EnsureMissingTablesAsync(AppDbContext db, ILogger logger)
    {
        var expected = db.Model.GetEntityTypes().Select(t => t.GetTableName()).OfType<string>().Distinct().ToList();
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var conn = db.Database.GetDbConnection();
        var close = conn.State != System.Data.ConnectionState.Open;
        if (close) await conn.OpenAsync();
        try
        {
            await using DbCommand cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE'";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync()) existing.Add(reader.GetString(0));
        }
        finally
        {
            if (close) await conn.CloseAsync();
        }

        var missing = expected.Where(t => !existing.Contains(t)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (missing.Count == 0) return;

        var batches = GoRegex().Split(db.Database.GenerateCreateScript())
            .Select(b => b.Trim().TrimEnd(';').Trim())
            .Where(b => b.Length > 0);
        var executed = 0;
        foreach (var batch in batches)
        {
            var target = TargetTableRegex().Match(batch);
            if (!target.Success || !missing.Contains(target.Groups["t"].Value)) continue;
            await db.Database.ExecuteSqlRawAsync(batch);
            executed++;
        }
        logger.LogInformation("Đã tạo {Tables} bảng còn thiếu ({Statements} câu lệnh): {Names}", missing.Count, executed, string.Join(", ", missing));
    }

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex GoRegex();

    /// <summary>Bảng đích của CREATE TABLE / CREATE [UNIQUE] INDEX ... ON / ALTER TABLE.</summary>
    [GeneratedRegex(@"^(CREATE\s+TABLE\s+\[(?<t>[^\]]+)\]|CREATE\s+(UNIQUE\s+)?(NONCLUSTERED\s+)?INDEX\s+\[[^\]]+\]\s+ON\s+\[(?<t>[^\]]+)\]|ALTER\s+TABLE\s+\[(?<t>[^\]]+)\])", RegexOptions.IgnoreCase)]
    private static partial Regex TargetTableRegex();
}
