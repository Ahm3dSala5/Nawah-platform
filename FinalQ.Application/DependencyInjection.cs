using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FinalQ.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        // Every application service ends with one of these suffixes.
        var suffixes = new[] { "Service", "Generator", "Runner", "Reader" };
        foreach (var type in typeof(DependencyInjection).Assembly.GetTypes().Where(t =>
                     t is { IsClass: true, IsAbstract: false, IsPublic: true } && suffixes.Any(t.Name.EndsWith)))
            services.AddScoped(type);
        return services;
    }
}
