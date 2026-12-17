namespace DddTemplate.Web.ApiClients;

internal static class ApiClientServiceCollectionExtensions
{
    private const string BaseAddressKey = "Api:BaseAddress";

    /// <summary>
    /// Registers <see cref="ApiTransport"/> as a typed <see cref="HttpClient"/> aimed at this host's own
    /// <c>/api</c> endpoints. Feature API clients take <see cref="ApiTransport"/> as a dependency. When
    /// authentication arrives, attach the identity-forwarding <c>DelegatingHandler</c> here.
    /// </summary>
    internal static IServiceCollection AddApiClients(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var configured = configuration[BaseAddressKey];
        if (!Uri.TryCreate(configured, UriKind.Absolute, out var baseAddress))
        {
            throw new InvalidOperationException(
                $"'{BaseAddressKey}' is missing or not an absolute URI. Set it to this host's own URL in " +
                "appsettings.Development.json locally, or via the environment variable Api__BaseAddress.");
        }

        services.AddHttpClient<ApiTransport>(client => client.BaseAddress = baseAddress);

        return services;
    }
}
