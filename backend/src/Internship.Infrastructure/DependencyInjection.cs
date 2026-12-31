using Internship.Application.Abstractions;
using Internship.Application.Common.Options;
using Internship.Infrastructure.BackgroundJobs;
using Internship.Infrastructure.Blockchain;
using Internship.Infrastructure.Extraction;
using Internship.Infrastructure.Identity;
using Internship.Infrastructure.Storage;
using Internship.Infrastructure.Persistence;
using Internship.Infrastructure.Rag;
using Internship.Infrastructure.Services;
using Internship.Infrastructure.Email;
using Internship.Application.Services.Rag;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Internship.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Thiếu ConnectionStrings:Default trong cấu hình");

        services.AddDbContextPool<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()),
            poolSize: 128);

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<DbSeeder>();
        services.AddScoped<KnowledgeBaseSeeder>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<GmailSmtpOptions>(configuration.GetSection(GmailSmtpOptions.SectionName));

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtService, JwtService>();

        services.AddSingleton<IFileStorage, LocalFileStorage>();
        var useSimulation = configuration.GetValue("Blockchain:UseSimulation", false);
        if (useSimulation)
        {
            services.AddSingleton<IBlockchainGateway, SimulatedBlockchainGateway>();
        }
        else
        {
            services.AddSingleton<IBlockchainGateway, PolygonAmoyBlockchainGateway>();
        }
        services.AddHostedService<BlockchainWorker>();
        services.AddHostedService<MaintenanceWorker>();
        services.AddScoped<INotificationEmailSender, GmailSmtpEmailSender>();
        services.AddHostedService<NotificationEmailWorker>();

        AddRag(services, configuration);
        AddDocumentExtraction(services, configuration);

        return services;
    }

    /// <summary>OCR & Vision P1: chỉ provider thật (modal / gemini / hybrid) hoặc fail-closed (disabled). Không bao giờ mock ở production.</summary>
    private static void AddDocumentExtraction(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(DocumentExtractionOptions.SectionName);
        services.Configure<DocumentExtractionOptions>(section);
        services.PostConfigure<DocumentExtractionOptions>(o => ApplyExtractionDefaults(o, configuration));

        var opts = section.Get<DocumentExtractionOptions>() ?? new DocumentExtractionOptions();
        ApplyExtractionDefaults(opts, configuration);

        services.AddSingleton<IPdfTextInspector, PdfTextInspector>();

        var hasModal = !string.IsNullOrWhiteSpace(opts.ModalEndpoint);
        var hasGemini = !string.IsNullOrWhiteSpace(opts.GeminiApiKey);

        if (string.Equals(opts.Provider, "hybrid", StringComparison.OrdinalIgnoreCase) && (hasModal || hasGemini))
        {
            services.AddHttpClient<GeminiVisionDocumentExtractionProvider>(
                c => c.Timeout = TimeSpan.FromSeconds(Math.Clamp(opts.TimeoutSeconds + 15, 45, 210)));
            services.AddHttpClient<ModalDocumentExtractionProvider>(
                c => c.Timeout = TimeSpan.FromSeconds(Math.Clamp(opts.TimeoutSeconds + 15, 45, 330)));
            services.AddTransient<IDocumentExtractionProvider, HybridDocumentExtractionProvider>();
        }
        else if (string.Equals(opts.Provider, "modal", StringComparison.OrdinalIgnoreCase) && hasModal)
        {
            services.AddHttpClient<IDocumentExtractionProvider, ModalDocumentExtractionProvider>(
                c => c.Timeout = TimeSpan.FromSeconds(Math.Clamp(opts.TimeoutSeconds + 15, 45, 330)));
        }
        else if (string.Equals(opts.Provider, "gemini", StringComparison.OrdinalIgnoreCase) && hasGemini)
        {
            services.AddHttpClient<IDocumentExtractionProvider, GeminiVisionDocumentExtractionProvider>(
                c => c.Timeout = TimeSpan.FromSeconds(Math.Clamp(opts.TimeoutSeconds + 15, 45, 210)));
        }
        else
        {
            services.AddSingleton<IDocumentExtractionProvider, DisabledDocumentExtractionProvider>();
        }

        services.AddHostedService<DocumentExtractionWorker>();
    }

    private static void ApplyExtractionDefaults(DocumentExtractionOptions o, IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(o.GeminiApiKey))
        {
            var key = configuration["Ai:GeminiApiKey"];
            if (string.IsNullOrWhiteSpace(key)) key = configuration["GEMINI_API_KEY"];
            if (!string.IsNullOrWhiteSpace(key)) o.GeminiApiKey = key;
        }
    }

    /// <summary>RAG Chatbot: embedding cục bộ/Gemini/OpenAI-compatible; LLM Gemini/OpenAI-compatible hoặc extractive.</summary>
    private static void AddRag(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(RagOptions.SectionName);
        services.Configure<RagOptions>(section);
        services.PostConfigure<RagOptions>(o => ApplyGeminiDefaults(o, configuration));

        var rag = section.Get<RagOptions>() ?? new RagOptions();
        ApplyGeminiDefaults(rag, configuration);

        services.AddSingleton<IDocumentTextExtractor, DocumentTextExtractor>();

        if (string.Equals(rag.VectorStore.Provider, "qdrant", StringComparison.OrdinalIgnoreCase))
            services.AddHttpClient<IVectorStore, QdrantVectorStore>(c => c.Timeout = TimeSpan.FromSeconds(Math.Clamp(rag.VectorStore.TimeoutSeconds, 2, 30)));
        else
            services.AddScoped<IVectorStore, SqlServerVectorStore>();

        if (string.Equals(rag.Embedding.Provider, "gemini", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(rag.Embedding.ApiKey))
            services.AddHttpClient<IEmbeddingProvider, GeminiEmbeddingProvider>(c => c.Timeout = TimeSpan.FromSeconds(60));
        else if (string.Equals(rag.Embedding.Provider, "openai", StringComparison.OrdinalIgnoreCase))
            services.AddHttpClient<IEmbeddingProvider, OpenAiCompatibleEmbeddingProvider>(c => c.Timeout = TimeSpan.FromSeconds(60));
        else
            services.AddSingleton<IEmbeddingProvider>(sp =>
                new LocalHashingEmbeddingProvider(sp.GetRequiredService<IOptions<RagOptions>>().Value.Embedding.Dimensions));

        if (string.Equals(rag.Llm.Provider, "gemini", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(rag.Llm.ApiKey))
            services.AddHttpClient<IChatCompletionProvider, GeminiChatProvider>(c => c.Timeout = TimeSpan.FromSeconds(Math.Max(10, rag.Llm.TimeoutSeconds + 5)));
        else if (string.Equals(rag.Llm.Provider, "openai", StringComparison.OrdinalIgnoreCase))
            services.AddHttpClient<IChatCompletionProvider, OpenAiCompatibleChatProvider>(c => c.Timeout = TimeSpan.FromSeconds(Math.Max(10, rag.Llm.TimeoutSeconds + 5)));
        else
            services.AddSingleton<IChatCompletionProvider, DisabledChatCompletionProvider>();
    }

    private static void ApplyGeminiDefaults(RagOptions o, IConfiguration configuration)
    {
        var geminiKey = configuration["Ai:GeminiApiKey"];
        if (string.IsNullOrWhiteSpace(geminiKey)) geminiKey = configuration["GEMINI_API_KEY"];
        var geminiModel = configuration["Ai:GeminiModel"];

        if (!string.IsNullOrWhiteSpace(geminiKey))
        {
            if (string.IsNullOrWhiteSpace(o.Llm.ApiKey))
                o.Llm.ApiKey = geminiKey;
            if (string.IsNullOrWhiteSpace(o.Llm.Provider) || string.Equals(o.Llm.Provider, "none", StringComparison.OrdinalIgnoreCase))
                o.Llm.Provider = "gemini";
            if (!string.IsNullOrWhiteSpace(geminiModel) &&
                (string.IsNullOrWhiteSpace(o.Llm.Model) || string.Equals(o.Llm.Model, "gpt-4o-mini", StringComparison.OrdinalIgnoreCase)))
            {
                o.Llm.Model = geminiModel;
            }
            else if (string.IsNullOrWhiteSpace(o.Llm.Model) || string.Equals(o.Llm.Model, "gpt-4o-mini", StringComparison.OrdinalIgnoreCase))
            {
                o.Llm.Model = string.IsNullOrWhiteSpace(o.Llm.FallbackModel) ? "gemini-3.5-flash-lite" : o.Llm.FallbackModel;
            }
        }

        if (string.IsNullOrWhiteSpace(configuration["Rag:Embedding:Provider"]) && !string.IsNullOrWhiteSpace(geminiKey))
        {
            o.Embedding.Provider = "gemini";
            if (string.IsNullOrWhiteSpace(o.Embedding.Model)
                || o.Embedding.Model.StartsWith("local-", StringComparison.OrdinalIgnoreCase)
                || o.Embedding.Model.Contains("text-embedding-3", StringComparison.OrdinalIgnoreCase))
                o.Embedding.Model = "gemini-embedding-001";
            if (o.Embedding.Dimensions <= 0 || o.Embedding.Dimensions == 1024)
                o.Embedding.Dimensions = 768;
        }

        if (string.Equals(o.Embedding.Provider, "gemini", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(o.Embedding.ApiKey))
            o.Embedding.ApiKey = !string.IsNullOrWhiteSpace(o.Llm.ApiKey) ? o.Llm.ApiKey : (geminiKey ?? "");
    }
}
