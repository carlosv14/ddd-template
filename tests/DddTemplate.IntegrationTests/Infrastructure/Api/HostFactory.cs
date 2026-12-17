using DddTemplate.EntityFrameworkCore;
using DddTemplate.IntegrationTests.Infrastructure.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DddTemplate.IntegrationTests.Infrastructure.Api;

#if (IsBlazorHost)
public sealed class HostFactory : WebApplicationFactory<DddTemplate.Web.Program>, IAsyncLifetime
#else
public sealed class HostFactory : WebApplicationFactory<DddTemplate.Api.Program>, IAsyncLifetime
#endif
{
    private readonly TestDatabase _database = new();

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();

        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await TestDatabase.InitializeSchemaAsync(dbContext);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", _database.ConnectionString);
#if (IsBlazorHost)
        builder.UseSetting("Api:BaseAddress", "http://localhost");
#endif
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}
