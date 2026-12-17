// Local development orchestrator: `dotnet run --project src/DddTemplate.AppHost` (or `aspire run`) starts the
// database and the host, and opens the Aspire dashboard with their logs, traces, and metrics. It is never
// deployed; production runs the host on its own.
var builder = DistributedApplication.CreateBuilder(args);

#if (IsBlazorHost)
var host = builder.AddDotnetProject("web", "../DddTemplate.Web/DddTemplate.Web.csproj")
    .WithHttpHealthCheck("/health/ready");
#else
var host = builder.AddDotnetProject("api", "../DddTemplate.Api/DddTemplate.Api.csproj")
    .WithHttpHealthCheck("/health/ready");
#endif

#if (IsPostgres)
// The data volume outlives the container, and Aspire stores the generated password under this project's
// UserSecretsId, so the database survives restarts.
var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("database", databaseName: "dddtemplate");

host.WithReference(database, connectionName: "DefaultConnection")
    .WaitFor(database);
#else
// The host migrates the database at startup and creates the directory, so a fresh clone needs no setup step.
var databasePath = Path.Combine(builder.AppHostDirectory, ".data", "dddtemplate.db");
host.WithEnvironment("ConnectionStrings__DefaultConnection", $"Data Source={databasePath}");
#endif
#if (IsBlazorHost)

// The typed API clients call this host's own /api endpoints at the address Aspire assigns it.
host.WithEnvironment("Api__BaseAddress", host.GetEndpoint("http"));
#endif
#if (IsReactHost)

// Vite serves the app with hot reload and proxies /api to the API (see vite.config.ts).
builder.AddViteApp("web", "../DddTemplate.Web")
    .WithEnvironment("VITE_API_PROXY_TARGET", host.GetEndpoint("http"))
    .WaitFor(host);
#endif

builder.Build().Run();
