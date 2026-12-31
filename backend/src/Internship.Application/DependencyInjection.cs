using Internship.Application.Services;
using Internship.Application.Services.Rag;
using Microsoft.Extensions.DependencyInjection;

namespace Internship.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<Notifier>();
        services.AddScoped<AuthService>();
        services.AddScoped<AccountService>();
        services.AddScoped<PeriodService>();
        services.AddScoped<CompanyService>();
        services.AddScoped<JobPostService>();
        services.AddScoped<ApplicationService>();
        services.AddScoped<InternshipService>();
        services.AddScoped<FileService>();
        services.AddScoped<TrackingService>();
        services.AddScoped<EvaluationService>();
        services.AddScoped<BlockchainService>();
        services.AddScoped<NotificationService>();
        services.AddScoped<AdminService>();
        services.AddScoped<DashboardService>();
        services.AddSingleton<PublicPortalCache>();
        services.AddScoped<PortalService>();
        services.AddScoped<MaintenanceService>();
        // RAG Chatbot & kho tri thức hiệu năng cao (TV1)
        services.AddSingleton<RagQueryCache>();
        services.AddScoped<KnowledgeIndexer>();
        services.AddScoped<KnowledgeRetriever>();
        services.AddScoped<ChatBusinessContext>();
        services.AddScoped<KnowledgeBaseService>();
        services.AddScoped<RagChatService>();
        // OCR & Vision P1 (Giấy tiếp nhận, GPKD, PDF scan RAG)
        services.AddScoped<DocumentExtractionService>();
        return services;
    }
}
