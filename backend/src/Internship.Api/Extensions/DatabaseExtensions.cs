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
            {
                await EnsureMissingTablesAsync(db, logger);
                await EnsureApplicationSchemaAsync(db, logger);
                await EnsureExtractionSchemaAsync(db, logger);
                await EnsureMissingIndexesAsync(db, logger);
                await EnsureScorePrecisionAsync(db, logger);
            }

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

    /// <summary>Bổ sung các index hiệu năng mới trên SQL Server cũ mà không làm thay đổi schema bảng đang có.</summary>
    private static async Task EnsureMissingIndexesAsync(AppDbContext db, ILogger logger)
    {
        var existingTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var existingIndexes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var conn = db.Database.GetDbConnection();
        var close = conn.State != System.Data.ConnectionState.Open;
        if (close) await conn.OpenAsync();
        try
        {
            await using (DbCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE'";
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync()) existingTables.Add(reader.GetString(0));
            }
            await using (DbCommand idxCmd = conn.CreateCommand())
            {
                idxCmd.CommandText = "SELECT name FROM sys.indexes WHERE name IS NOT NULL";
                await using var reader = await idxCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync()) existingIndexes.Add(reader.GetString(0));
            }
        }
        finally
        {
            if (close) await conn.CloseAsync();
        }

        var batches = GoRegex().Split(db.Database.GenerateCreateScript())
            .Select(b => b.Trim().TrimEnd(';').Trim())
            .Where(b => b.Length > 0);
        var created = new List<string>();
        foreach (var batch in batches)
        {
            var m = CreateIndexRegex().Match(batch);
            if (!m.Success) continue;
            var tableName = m.Groups["t"].Value;
            var indexName = m.Groups["idx"].Value;
            if (!existingTables.Contains(tableName) || existingIndexes.Contains(indexName)) continue;
            await db.Database.ExecuteSqlRawAsync(batch);
            existingIndexes.Add(indexName);
            created.Add(indexName);
        }
        if (created.Count > 0)
            logger.LogInformation("Đã bổ sung {Count} index tối ưu hiệu năng: {Names}", created.Count, string.Join(", ", created));
    }

    private static async Task EnsureApplicationSchemaAsync(AppDbContext db, ILogger logger)
    {
        if (!db.Database.IsSqlServer()) return;

        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.Applications', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH(N'dbo.Applications', N'OfferPositionTitle') IS NULL
                    ALTER TABLE [dbo].[Applications] ADD [OfferPositionTitle] nvarchar(200) NULL;
                IF COL_LENGTH(N'dbo.Applications', N'OfferMentorUserId') IS NULL
                    ALTER TABLE [dbo].[Applications] ADD [OfferMentorUserId] uniqueidentifier NULL;
                IF COL_LENGTH(N'dbo.Applications', N'OfferMentorName') IS NULL
                    ALTER TABLE [dbo].[Applications] ADD [OfferMentorName] nvarchar(200) NULL;
                IF COL_LENGTH(N'dbo.Applications', N'OfferStartDate') IS NULL
                    ALTER TABLE [dbo].[Applications] ADD [OfferStartDate] datetime2 NULL;
                IF COL_LENGTH(N'dbo.Applications', N'OfferEndDate') IS NULL
                    ALTER TABLE [dbo].[Applications] ADD [OfferEndDate] datetime2 NULL;
                UPDATE a
                SET [OfferPositionTitle] = COALESCE(a.[OfferPositionTitle], p.[Title]),
                    [OfferMentorName] = COALESCE(a.[OfferMentorName], c.[RepresentativeName]),
                    [OfferStartDate] = COALESCE(a.[OfferStartDate], ip.[StartDate]),
                    [OfferEndDate] = COALESCE(a.[OfferEndDate], ip.[EndDate])
                FROM [dbo].[Applications] a
                INNER JOIN [dbo].[JobPosts] p ON p.[Id] = a.[JobPostId]
                INNER JOIN [dbo].[Companies] c ON c.[Id] = p.[CompanyId]
                INNER JOIN [dbo].[Periods] ip ON ip.[Id] = p.[PeriodId]
                WHERE a.[Status] = N'Offered';
            END
            """);
        logger.LogInformation("Đã kiểm tra schema điều khoản Offer trên bảng Applications");
    }

    private static async Task EnsureExtractionSchemaAsync(AppDbContext db, ILogger logger)
    {
        if (!db.Database.IsSqlServer()) return;

        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.kb_documents', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH(N'dbo.kb_documents', N'ExtractionMode') IS NULL
                    ALTER TABLE [dbo].[kb_documents] ADD [ExtractionMode] nvarchar(20) NOT NULL CONSTRAINT DF_kb_docs_ExtractionMode DEFAULT N'Digital';
                IF COL_LENGTH(N'dbo.kb_documents', N'OcrStatus') IS NULL
                    ALTER TABLE [dbo].[kb_documents] ADD [OcrStatus] nvarchar(30) NOT NULL CONSTRAINT DF_kb_docs_OcrStatus DEFAULT N'Ready';
                IF COL_LENGTH(N'dbo.kb_documents', N'OcrPageCount') IS NULL
                    ALTER TABLE [dbo].[kb_documents] ADD [OcrPageCount] int NOT NULL CONSTRAINT DF_kb_docs_OcrPageCount DEFAULT 0;
                IF COL_LENGTH(N'dbo.kb_documents', N'LastExtractionJobId') IS NULL
                    ALTER TABLE [dbo].[kb_documents] ADD [LastExtractionJobId] uniqueidentifier NULL;
            END
            """);
        logger.LogInformation("Đã kiểm tra schema OCR (P1.3A) trên bảng kb_documents");
    }

    private static async Task EnsureScorePrecisionAsync(AppDbContext db, ILogger logger)
    {
        if (!db.Database.IsSqlServer()) return;

        await db.Database.ExecuteSqlRawAsync("""
            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Internships') AND name = N'CompanyScore' AND scale < 2)
                ALTER TABLE dbo.Internships ALTER COLUMN CompanyScore decimal(4,2) NULL;
            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Internships') AND name = N'ProcessScore' AND scale < 2)
                ALTER TABLE dbo.Internships ALTER COLUMN ProcessScore decimal(4,2) NULL;
            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Internships') AND name = N'ReportScore' AND scale < 2)
                ALTER TABLE dbo.Internships ALTER COLUMN ReportScore decimal(4,2) NULL;
            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Internships') AND name = N'ReviewerScore' AND scale < 2)
                ALTER TABLE dbo.Internships ALTER COLUMN ReviewerScore decimal(4,2) NULL;
            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Evaluations') AND name = N'Score' AND scale < 2)
                ALTER TABLE dbo.Evaluations ALTER COLUMN Score decimal(4,2) NOT NULL;
            """);
        logger.LogInformation("Đã kiểm tra độ chính xác điểm thành phần trên SQL Server");
    }

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex GoRegex();

    /// <summary>Bảng đích của CREATE TABLE / CREATE [UNIQUE] INDEX ... ON / ALTER TABLE.</summary>
    [GeneratedRegex(@"^(CREATE\s+TABLE\s+\[(?<t>[^\]]+)\]|CREATE\s+(UNIQUE\s+)?(NONCLUSTERED\s+)?INDEX\s+\[[^\]]+\]\s+ON\s+\[(?<t>[^\]]+)\]|ALTER\s+TABLE\s+\[(?<t>[^\]]+)\])", RegexOptions.IgnoreCase)]
    private static partial Regex TargetTableRegex();

    [GeneratedRegex(@"^CREATE\s+(UNIQUE\s+)?(NONCLUSTERED\s+)?INDEX\s+\[(?<idx>[^\]]+)\]\s+ON\s+\[(?<t>[^\]]+)\]", RegexOptions.IgnoreCase)]
    private static partial Regex CreateIndexRegex();
}
