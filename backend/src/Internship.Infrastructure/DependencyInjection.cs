using Internship.Application.Abstractions;
using Internship.Application.Common.Options;
using Internship.Infrastructure.BackgroundJobs;
using Internship.Infrastructure.Blockchain;
using Internship.Infrastructure.Identity;
using Internship.Infrastructure.Storage;
using Internship.Infrastructure.Persistence;
using Internship.Infrastructure.Rag;
using Internship.Infrastructure.Services;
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

        AddRag(services, configuration);

        return services;
    }

    /// <summary>RAG Chatbot: embedding cục bộ (mặc định) hoặc OpenAI-compatible; LLM tùy chọn.</summary>
    private static void AddRag(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(RagOptions.SectionName);
        services.Configure<RagOptions>(section);
        var rag = section.Get<RagOptions>() ?? new RagOptions();

        services.AddSingleton<IDocumentTextExtractor, DocumentTextExtractor>();

        if (string.Equals(rag.VectorStore.Provider, "qdrant", StringComparison.OrdinalIgnoreCase))
            services.AddHttpClient<IVectorStore, QdrantVectorStore>(c => c.Timeout = TimeSpan.FromSeconds(Math.Clamp(rag.VectorStore.TimeoutSeconds, 2, 30)));
        else
            services.AddScoped<IVectorStore, SqlServerVectorStore>();

        if (string.Equals(rag.Embedding.Provider, "openai", StringComparison.OrdinalIgnoreCase))
            services.AddHttpClient<IEmbeddingProvider, OpenAiCompatibleEmbeddingProvider>(c => c.Timeout = TimeSpan.FromSeconds(60));
        else
            services.AddSingleton<IEmbeddingProvider>(sp =>
                new LocalHashingEmbeddingProvider(sp.GetRequiredService<IOptions<RagOptions>>().Value.Embedding.Dimensions));

        if (string.Equals(rag.Llm.Provider, "openai", StringComparison.OrdinalIgnoreCase))
            services.AddHttpClient<IChatCompletionProvider, OpenAiCompatibleChatProvider>(c => c.Timeout = TimeSpan.FromSeconds(Math.Max(10, rag.Llm.TimeoutSeconds + 5)));
        else
            services.AddSingleton<IChatCompletionProvider, DisabledChatCompletionProvider>();
    }
}
