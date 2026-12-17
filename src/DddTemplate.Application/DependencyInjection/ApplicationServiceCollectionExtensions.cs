using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DddTemplate.Application.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Application services read "now" through TimeProvider; tests register their own clock first.
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
