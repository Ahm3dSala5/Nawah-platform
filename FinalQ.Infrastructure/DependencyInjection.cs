using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FinalQ.Application.Abstractions;
using FinalQ.Application.Common;
using FinalQ.Infrastructure.AI;
using FinalQ.Infrastructure.BackgroundJobs;
using FinalQ.Infrastructure.Documents;
using FinalQ.Infrastructure.Messaging;
using FinalQ.Infrastructure.Persistence;
using FinalQ.Infrastructure.Security;
using FinalQ.Infrastructure.Storage;

namespace FinalQ.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<FinalQContext>(o => o.UseSqlServer(config.GetConnectionString("Default")));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddSingleton(config.GetSection("App").Get<AppOptions>() ?? new AppOptions());
        services.AddSingleton(config.GetSection("Subscription").Get<SubscriptionOptions>() ?? new SubscriptionOptions());

        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<ISlideExtractor, SlideExtractor>();
        services.AddSingleton<IDocumentConverter, LibreOfficeConverter>();
        services.AddSingleton<IJobQueue, JobQueue>();
        services.AddHostedService<JobWorker>();

        services.AddHttpClient<IAiClient, AnthropicAiClient>(c => c.Timeout = TimeSpan.FromMinutes(5));
        services.AddHttpClient<IGoogleTokenVerifier, GoogleTokenVerifier>();
        return services;
    }

    // Creates the schema on a developer machine. Production should use migrations.
    public static async Task InitializeDatabaseAsync(this IServiceProvider provider, IConfiguration config)
    {
        if (!config.GetValue<bool>("Database:AutoCreate")) return;
        using var scope = provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<FinalQContext>().Database.EnsureCreatedAsync();
    }
}
