using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nawah.Application.Abstractions;
using Nawah.Application.Common;
using Nawah.Infrastructure.AI;
using Nawah.Infrastructure.BackgroundJobs;
using Nawah.Infrastructure.Documents;
using Nawah.Infrastructure.Messaging;
using Nawah.Infrastructure.Persistence;
using Nawah.Infrastructure.Security;
using Nawah.Infrastructure.Storage;

namespace Nawah.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<NawahContext>(o => o.UseSqlServer(config.GetConnectionString("Default")));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddSingleton(config.GetSection("App").Get<AppOptions>() ?? new AppOptions());
        services.AddSingleton(config.GetSection("Subscription").Get<SubscriptionOptions>() ?? new SubscriptionOptions());

        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<ISlideExtractor, SlideExtractor>();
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
        await scope.ServiceProvider.GetRequiredService<NawahContext>().Database.EnsureCreatedAsync();
    }
}
