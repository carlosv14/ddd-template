<!--#if (false)-->
> **You are in the template source, not a generated project.** This repository is the `ddd-sln` `dotnet new` template. The conditional blocks in this file and in the code are per-variant alternatives (SQLite or PostgreSQL; API, Blazor, or React host; PWA or not): exactly one of them applies to any generated project, so rules in sibling blocks contradict each other by design. Apply the rule of the variant you are changing, keep every variant correct, and read "Maintaining the template" in `TEMPLATE_README.md` before changing anything. This note is stripped from generated projects.

<!--#endif-->
# DddTemplate

## Definition of Done

A change is done when all of these hold:
- `dotnet build` reports 0 warnings and 0 errors (code style is enforced in the build).
- `dotnet test` is green, and every new behavior has a test at the lowest tier that can express it.
- `dotnet list package --vulnerable --include-transitive` reports nothing.
<!--#if (IsReactHost)-->
- In `src/DddTemplate.Web`: `npm run lint` is clean, `npm run build` (which type-checks) succeeds, `npm run test:e2e` is green, and `npm audit` reports nothing.
<!--#endif-->

## Solution Architecture & Layering Rules

The codebase follows Domain-Driven Design (DDD) layered architecture. Dependencies point inward toward the domain; `tests/DddTemplate.UnitTests/Architecture/LayeringTests.cs` enforces the exact project graph.
- `DddTemplate.Domain.Shared`: Constants, enums (annotated with `[JsonConverter(typeof(JsonStringEnumConverter<TEnum>))]` when serialized over HTTP), shared result primitives (`Error`, `ErrorType`, `OperationResult`), and pure shared rules.
- `DddTemplate.Domain`: Aggregates, owned entities, value objects, domain services, write repository interfaces, `IUnitOfWork`, and the persistence outcomes it raises (`ConcurrencyConflictException`, `UniqueConstraintViolationException`).
- `DddTemplate.Application.Contracts`: Feature-organized contracts with service and read-only `I*Queries` interfaces at `<Feature>/`, response DTOs in `<Feature>/Dtos/`, request/input records in `<Feature>/Requests/`, and the shared paging contracts (`PagedRequest`, `PagedResult<T>`) in `Common/`.
- `DddTemplate.Application`: Write-side application service implementations and unit-of-work orchestration.
<!--#if (IsSqlite)-->
- `DddTemplate.EntityFrameworkCore`: `DomainDbContext` (the persistence conventions every context inherits), `AppDbContext` (with aggregate `DbSet<T>` properties), SQLite mappings, write repository implementations, and read-only `I*Queries` implementations projecting directly onto `Application.Contracts` DTOs.
<!--#endif-->
<!--#if (IsPostgres)-->
- `DddTemplate.EntityFrameworkCore`: `DomainDbContext` (the persistence conventions every context inherits), `AppDbContext` (with aggregate `DbSet<T>` properties), PostgreSQL mappings (snake_case via `EFCore.NamingConventions`), write repository implementations, and read-only `I*Queries` implementations projecting directly onto `Application.Contracts` DTOs.
<!--#endif-->
- `DddTemplate.ServiceDefaults`: Cross-cutting host defaults (the Aspire ServiceDefaults convention): OpenTelemetry, the `/health/live` and `/health/ready` probes, and forwarded headers. It knows nothing about the solution and references no solution project.
- `DddTemplate.AspNetCore`: ASP.NET Core plumbing every host shares: `OperationResult` to HTTP mapping (`OperationResults/`), exception handler backstops (`ExceptionHandling/`), startup migration (`Hosting/`), and their registration (`AddApiErrorHandling()`, `AddDatabaseHosting()` in `DependencyInjection/`). New cross-cutting host code goes here, not into a host.
<!--#if (IsApiHost)-->
- `DddTemplate.Api`: Presentation layer (ASP.NET Core Web API `/api/...` endpoints).
<!--#endif-->
<!--#if (IsReactHost)-->
- `DddTemplate.Api`: Presentation layer (ASP.NET Core Web API `/api/...` endpoints) that also serves the built React app from `wwwroot`.
- `src/DddTemplate.Web`: React client (Vite, React, TypeScript, Tailwind CSS, shadcn/ui) that reaches data only through the `/api` endpoints. It is not a .NET project and is not in the solution file.
<!--#endif-->
<!--#if (IsBlazorHost)-->
- `DddTemplate.Web`: Presentation layer: Blazor Interactive Server pages (`Components/`), the `/api/...` endpoints (`Api/`), and the typed API clients the pages call them through (`ApiClients/`).
<!--#endif-->
- `DddTemplate.AppHost`: Aspire AppHost for local development only (never deployed). It registers the host by path with `AddDotnetProject` and references no solution project; `Aspire.AppHost.Sdk` and `AddProject<T>` are obsolete in Aspire 17, so do not reintroduce them.
- **Visibility**: `public` when a type crosses a project boundary (DI contract, Razor component, DTO, collection fixture); `internal` when it is a project-local helper. Test assemblies see internals through `InternalsVisibleTo` rather than widening production visibility.
- **No Speculative Surface**: An interface method or component parameter needs a production caller; a test alone does not justify it. Gate a page/endpoint instead of adding a `CanManage`-style flag for a caller that cannot reach it, and delete a public seam the moment its last non-test caller disappears.
<!--#if (IsApiHost)-->
- **Template Building Blocks**: `Entity`, `AggregateRoot`, `IUnitOfWork`, `ConcurrencyConflictException`, `UniqueConstraintViolationException`, `DomainDbContext`, `EfRepositoryBase`, `QueryablePagingExtensions`, `Error`, `ErrorType`, `OperationResult`, `PagedRequest`, `PagedResult`, `OperationResultHttpExtensions`, `HealthCheckTags`, and `MutableTimeProvider` are exempt from No Speculative Surface: they are the foundation features build on, so keep them even before their first caller exists.
<!--#endif-->
<!--#if (IsReactHost)-->
- **Template Building Blocks**: `Entity`, `AggregateRoot`, `IUnitOfWork`, `ConcurrencyConflictException`, `UniqueConstraintViolationException`, `DomainDbContext`, `EfRepositoryBase`, `QueryablePagingExtensions`, `Error`, `ErrorType`, `OperationResult`, `PagedRequest`, `PagedResult`, `OperationResultHttpExtensions`, `HealthCheckTags`, `SpaFallbackExtensions`, and `MutableTimeProvider` are exempt from No Speculative Surface: they are the foundation features build on, so keep them even before their first caller exists.
<!--#endif-->
<!--#if (IsBlazorHost)-->
- **Template Building Blocks**: `Entity`, `AggregateRoot`, `IUnitOfWork`, `ConcurrencyConflictException`, `UniqueConstraintViolationException`, `DomainDbContext`, `EfRepositoryBase`, `QueryablePagingExtensions`, `Error`, `ErrorType`, `OperationResult`, `PagedRequest`, `PagedResult`, `MapApi`, `OperationResultHttpExtensions`, `HealthCheckTags`, `ApiTransport`, and `MutableTimeProvider` are exempt from No Speculative Surface: they are the foundation features build on, so keep them even before their first caller exists.
<!--#endif-->
- **Rich Aggregates & Value Objects**: Aggregates, owned entities, and value objects each own their own invariants and return `OperationResult` / `OperationResult<T>` from validation and domain transitions (avoid nullable error returns and avoid duplicating domain validation in application services). Wrap coupled primitives in value objects. `.Application` extension methods on domain entities only project onto DTOs (`LayeringTests.cs` guards this).
- **Identity**: Entities and aggregate roots derive from the non-generic `Entity` / `AggregateRoot`, whose `Guid Id` the domain assigns as a version 7 GUID in the parameterless constructor; the database and the mappings never generate keys. Use `protected Entity(Guid id)` only for an identity assigned elsewhere (it rejects `Guid.Empty`). Equality is same type and same `Id`. Strongly typed IDs are not part of the template.
- **Single Type Per File Rule**: Place exactly one class, enum, interface, or record per `.cs` file, matching the file name (e.g. `Order.cs` for `public class Order`, `OrderStatus.cs` for `public enum OrderStatus`).

## Persistence

- **Unit of work**: One use case commits once, through `IUnitOfWork.SaveChangesAsync` in the application service. Repositories only stage changes (`Add`, `Remove`, mutations on tracked aggregates). One aggregate changes per transaction.
- **Optimistic concurrency**: Every aggregate root carries `long Version` (`0` until first saved), the concurrency token that `DomainDbContext` advances by one on every save that changes the root or any of its owned entities or owned collections. A stale update or delete surfaces from `IUnitOfWork.SaveChangesAsync` as `ConcurrencyConflictException`; the application service catches it, calls `IUnitOfWork.Reset()`, and either retries the use case (reload and reapply) or returns a feature `Conflict` result. The check needs tracked aggregates (`FindByIdAsync` / `Query()`): attaching a detached aggregate with `Update()` bypasses it. To reject edits made against stale client data, compare `aggregate.Version` with the version the client read (e.g. an `If-Match` ETag). The host's `ConcurrencyConflictExceptionHandler` is only a backstop that answers an unhandled conflict with `409` (`persistence.concurrency_conflict`) and logs a warning naming the fix.
- **Unique constraint races**: A unique index or primary key that rejects a write (two requests racing past an existence check) surfaces from `IUnitOfWork.SaveChangesAsync` as `UniqueConstraintViolationException`; the application service catches it and returns the matching feature `Conflict` result (e.g. `OrderErrors.NumberTaken`) instead of letting it become a 500. Keep the existence check too: it gives the common case a precise error, and the index makes the race safe. `DomainDbContext` translates the provider error (`Extensions/DbUpdateExceptionExtensions.cs`) on every `SaveChanges` overload; the host's `UniqueConstraintViolationExceptionHandler` is only a backstop that answers an unmapped violation with `409` (`persistence.unique_constraint_violation`) and logs a warning naming the fix.
- **Command/Query Separation (CQS)**: Keep reads and writes in separate methods and endpoints (avoid combined `GetOrCreate` / `GetOrInitialize` endpoints). `GET` endpoints query `I*Queries` directly. Create/update/transition write methods on `I*AppService` return only the entity ID (`OperationResult<Guid>`), and their endpoints return only the resource URL in the `Location` header (`ToCreatedHttpResult` → `201 Created`, `ToUpdatedHttpResult` → `204 No Content`) so clients fetch the updated DTO via `GET` (cross-origin API consumers require `Access-Control-Expose-Headers: Location` in CORS to read `Location`). Deletes and commands with no resulting resource return plain `OperationResult` → `result.ToHttpResult()` (`204 No Content` without `Location`).
- **Write repositories vs. projected queries (CQRS-lite)**: Load aggregates tracked through `I*Repository` (`FindByIdAsync` or `Query()`) when mutating state. Domain repositories stay write-focused and never accept `Expression<Func<...>>` selectors or return `IQueryable<T>` (`LayeringTests.cs` enforces this), and leave paging to queries (Domain cannot reference the paging contracts). Serve reads through `I*Queries` (`Application.Contracts/<Feature>/`, implemented in `EntityFrameworkCore/Queries/`) projecting `AsNoTracking().Select(...)` directly onto DTOs inside `EntityFrameworkCore`. Expose `DbSet<T>` properties on `AppDbContext` for aggregate roots.
- **Whole aggregates & owned mappings**: `FindByIdAsync` loads the root plus owned and auto-included navigations only. Map owned child collections with `OwnsMany` (using strongly typed FK/key properties instead of shadow strings, and `UsePropertyAccessMode(PropertyAccessMode.Field)` over `_camelCase` backing fields) and owned value objects with `OwnsOne`, or load child collections via `Query().Include(...)` so invariants are checked against the full aggregate.
- **Deterministic paging**: `QueryablePagingExtensions.ToPagedResultAsync` is used in `EntityFrameworkCore/Queries/` (not repositories) and takes an `IOrderedQueryable`; end the ordering with a unique key (`.OrderBy(x => x.Name).ThenBy(x => x.Id)`) so rows cannot repeat or vanish between pages. Searching and sorting belong on a query record derived from `PagedRequest` (`Application.Contracts/Common/`), with typed filters and a sort enum.
- **Mappings**: Entity configuration lives in `IEntityTypeConfiguration<T>` classes in `.EntityFrameworkCore` (picked up by `ApplyConfigurationsFromAssembly`); domain types stay persistence-ignorant. Never configure key generation or the `Version` token: `DomainDbContext`'s conventions (`Conventions/`) make every `Entity.Id` never-generated and every `AggregateRoot.Version` a concurrency token. Any other context derives from `DomainDbContext`, and the provider is configured only in `UseConfiguredDatabase` (`Extensions/DbContextOptionsBuilderExtensions.cs`).
<!--#if (IsPostgres)-->
- **Naming**: snake_case table and column names are applied automatically; write mappings with C# names.
<!--#endif-->
- **Migrations**: Schema changes go through `dotnet tool restore` and then `dotnet ef migrations add <Name> --project src/DddTemplate.EntityFrameworkCore --startup-project src/<host project>`. Migration files are generated (each aggregate table gets its `Version` column); regenerate them instead of hand-editing (`.editorconfig` marks `Migrations/*.cs` as `generated_code`, so code style skips them).
<!--#if (IsSqlite)-->
- **Startup migration**: The host applies pending migrations before it serves requests (`DddTemplate.AspNetCore/Hosting/DatabaseInitializationHostedService.cs`, registered by `AddDatabaseHosting()`), creating the SQLite file's directory first (`Hosting/SqliteDatabasePathResolver.cs`), so a fresh deployment or volume needs no separate migration step. A model change without a migration stops startup: add the migration rather than working around it.
<!--#endif-->
<!--#if (IsPostgres)-->
- **Startup migration**: The host applies pending migrations before it serves requests (`DddTemplate.AspNetCore/Hosting/DatabaseInitializationHostedService.cs`, registered by `AddDatabaseHosting()`), so a fresh deployment needs no separate migration step. A model change without a migration stops startup: add the migration rather than working around it.
<!--#endif-->

## Errors and Results

- Expected business outcomes (validation, not found, conflict, unauthorized, forbidden) return `OperationResult` / `OperationResult<T>` carrying one or more code-first `Error` values (`Error.Validation`, `Error.NotFound`, `Error.Conflict`, etc.) categorized by `ErrorType`. Exceptions are for bugs and infrastructure failures.
- `Error` is code-first: `Code` is the required stable identifier (e.g. `"orders.not_found"`, `"member.username_too_long"`), `Parameters` carries structured interpolation values (e.g. `{ ["max"] = 50 }`), `Field` identifies the validated property, and `Description` is optional (used for server logs and optional client fallback copy).
- Define reusable domain error catalogs (e.g. `OrderErrors`) using `Error` factory methods, and return them directly via implicit conversion (`return OrderErrors.NotFound(id);`).
- Endpoints return `result.ToHttpResult()`, `result.ToCreatedHttpResult(...)`, or `result.ToUpdatedHttpResult(...)` (`DddTemplate.AspNetCore.OperationResults`), which emit uniform `ProblemDetails` across all 4xx/5xx failures with an `errors` extension array (`{ code, field?, parameters?, description? }`). Any `Unexpected` error makes a logged `500` whose body is only `{ "code": "internal_error" }`; otherwise the status follows the precedence 401 > 403 > 404 > 409 > 400, and the body carries every error of the winning type.
<!--#if (IsBlazorHost)-->
- **Unhandled exceptions**: `AddApiErrorHandling()` answers an exception that escapes an `/api` endpoint with a `500` `ProblemDetails` carrying `errors: [{ "code": "internal_error" }]` in every environment, while pages keep the `/Error` page. Known infrastructure exceptions get exception handler backstops; register a new backstop in `AddApiErrorHandling()`.
<!--#endif-->
<!--#if (IsApiProject)-->
- **Unhandled exceptions**: `AddApiErrorHandling()` answers an exception that escapes an endpoint with a `500` `ProblemDetails` carrying `errors: [{ "code": "internal_error" }]` in every environment. Known infrastructure exceptions get exception handler backstops; register a new backstop in `AddApiErrorHandling()`.
<!--#endif-->

## Time

- Read the current time through the injected `TimeProvider`, never `DateTime.UtcNow` / `DateTimeOffset.UtcNow`. `AddApplication()` registers `TimeProvider.System` only when no clock is registered yet, so tests register their own first. Domain methods take the instant as a parameter instead of a `TimeProvider`. The one exception is `Guid.CreateVersion7()` in `Entity`, which reads the system clock on purpose: it orders IDs and is not business time.

## Configuration and Packages

- Connection strings live in user secrets locally (`dotnet user-secrets set "ConnectionStrings:DefaultConnection" "..." --project src/<host project>`) and in the `ConnectionStrings__DefaultConnection` environment variable elsewhere; under the AppHost, Aspire supplies it. `appsettings*.json` stays free of them.
- `NuGet.config` restores only from nuget.org (`<clear />` plus a `*` package source mapping), so machine or user feeds never leak into a build. A private feed goes there with its own `packageSourceMapping` entry.
- Package versions live only in `Directory.Packages.props` (central package management); a `PackageReference` names the package without a `Version`.

## Hosting and Deployment

- **Host setup**: Every host calls `builder.AddServiceDefaults()`, `AddApiErrorHandling()`, `AddDatabaseHosting()`, `app.UseForwardedHeaders()` (first in the pipeline), and `app.MapDefaultEndpoints()`.
- **Local orchestration**: `DddTemplate.AppHost` (`dotnet run --project src/DddTemplate.AppHost` or `aspire run`) starts the database and the host and opens the Aspire dashboard with their logs, traces, and metrics. It is development only; production runs the host on its own.
- **Reverse proxy**: In production the host runs behind a TLS-terminating reverse proxy (e.g. Caddy). `UseForwardedHeaders` honors `X-Forwarded-For` / `X-Forwarded-Proto` only from loopback plus the proxies listed in `ForwardedHeaders:KnownProxies` (IP addresses) and `ForwardedHeaders:KnownNetworks` (CIDR ranges), each an array or one comma-separated value; an invalid entry stops startup naming the key. Add the proxy's address as the host sees it, rather than widening trust.
- **Health**: `/health/live` reports only that the process answers; `/health/ready` runs every check tagged `HealthCheckTags.Ready` (the `AppDbContext` check from `AddDatabaseHosting()`). Both are mapped in every environment and excluded from traces. Tag a new dependency's check `Ready`, never `Live`.
- **Telemetry**: `AddServiceDefaults()` sets up OpenTelemetry logs, metrics (ASP.NET Core, HttpClient, runtime), and traces (ASP.NET Core, HttpClient, and an `ActivitySource` named after the app). It exports over OTLP only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set (the AppHost sets it); the service name is the app name unless `OTEL_SERVICE_NAME` is set.
<!--#if (IsPostgres)-->
- **Database telemetry**: `AddDatabaseHosting()` adds EF Core's metrics and Npgsql's traces and metrics.
<!--#endif-->
<!--#if (IsSqlite)-->
- **Database telemetry**: `AddDatabaseHosting()` adds EF Core's metrics. EF Core and Microsoft.Data.Sqlite emit no traces, so database commands do not appear as spans.
<!--#endif-->
- **Outgoing HTTP**: No resilience handler or service discovery is configured. When an external HTTP dependency arrives, add `AddStandardResilienceHandler` with `Retry.DisableForUnsafeHttpMethods()` to its client.
<!--#if (IsReactHost)-->
- **Container**: `Dockerfile` builds the web app (`node:24-alpine`) and publishes the API (`dotnet/sdk:10.0`) into a non-root `dotnet/aspnet:10.0` image that serves both on port 8080 with a liveness `HEALTHCHECK` on `/health/live`; `docker-compose.yml` checks readiness on `/health/ready`. It runs with settings from `.env` (copy `.env.example`; never commit `.env`) and publishes the port on `APP_BIND_ADDRESS` (default `127.0.0.1`, for a proxy on the same machine). A proxy on another machine needs `APP_BIND_ADDRESS=0.0.0.0` plus a firewall that admits only the proxy.
- **Trusted proxy**: `FORWARDED_KNOWN_PROXIES` / `FORWARDED_KNOWN_NETWORKS` in `.env` feed `ForwardedHeaders:KnownProxies` / `KnownNetworks`. A proxy on the Docker host reaches the container from the compose network's gateway (e.g. `172.18.0.1`), so `.env.example` suggests `FORWARDED_KNOWN_NETWORKS=172.16.0.0/12`.
<!--#endif-->
<!--#if (IsReactHost && IsSqlite)-->
- **Data**: The container keeps the SQLite database in the `/data` volume (`ConnectionStrings__DefaultConnection=Data Source=/data/dddtemplate.db`); a bind-mounted host directory must be writable by the container user (UID 1654).
<!--#endif-->
<!--#if (IsReactHost && IsPostgres)-->
- **Data**: `docker-compose.yml` runs PostgreSQL next to the app and builds the connection string from `POSTGRES_PASSWORD`.
<!--#endif-->
<!--#if (IsPwa)-->

## React PWA

- **Layout**: `src/DddTemplate.Web` is a Vite + React + TypeScript app styled with Tailwind CSS v4 and shadcn/ui, made installable by `vite-plugin-pwa` (Workbox service worker, manifest in `vite.config.ts`).
<!--#endif-->
<!--#if (IsReactHost && !IsPwa)-->

## React App

- **Layout**: `src/DddTemplate.Web` is a Vite + React + TypeScript single-page app styled with Tailwind CSS v4 and shadcn/ui.
<!--#endif-->
<!--#if (IsReactHost)-->
- **Data access**: The app talks only to this API's `/api` endpoints. In development Vite proxies `/api` to the API's `http` launch profile (`VITE_API_PROXY_TARGET` overrides the target, which the AppHost sets), so the browser sees one origin, as in production.
- **Routing**: Feature endpoints live under `/api` and are mapped before `MapSpaFallback()`, which answers unknown `/api` routes with a `404` problem response and serves `index.html` for every other extension-less `GET`, so client routes deep-link.
<!--#endif-->
<!--#if (IsPwa)-->
- **Service worker**: Workbox's `navigateFallbackDenylist` keeps `/api`, `/health`, and `/openapi` (and everything under them) out of the service worker's app-shell fallback.
- **Caching**: Hashed `/assets/` files are cached as immutable; `index.html`, the service worker, and the manifest are served `no-cache` (`SpaFallbackExtensions`), so a deploy reaches installed apps on their next launch.
<!--#endif-->
<!--#if (IsReactHost && !IsPwa)-->
- **Caching**: Hashed `/assets/` files are cached as immutable and `index.html` is served `no-cache` (`SpaFallbackExtensions`), so a deploy reaches every browser on its next visit.
<!--#endif-->
<!--#if (IsReactHost)-->
- **Design system**: shadcn/ui is initialized with its stock theme (`components.json`, the tokens in `src/index.css`, `cn` in `src/lib/utils.ts`) and no components. The app owns its design: add components with `npx shadcn@latest add <component>` and change the tokens rather than styling around them.
<!--#endif-->
<!--#if (IsPwa)-->
- **Icons**: `public/` holds placeholder icons (`favicon.svg`, `apple-touch-icon.png` at 180x180, `pwa-192x192.png`, `pwa-512x512.png`). Replace them at the same sizes with opaque backgrounds (iOS fills transparency with black), keeping the 512 artwork inside the maskable safe zone.
<!--#endif-->
<!--#if (IsReactHost && !IsPwa)-->
- **Icons**: `public/favicon.svg` is a placeholder; replace it.
<!--#endif-->
<!--#if (IsBlazorHost)-->

## Blazor Server

- **Components call the API, endpoints call the application**: Pages and components reach data only through typed API clients in `ApiClients/` that call this host's `/api` endpoints. Only the endpoints in `Api/` use application services and query interfaces, so every operation runs in its own request scope; a circuit keeps one DI scope for the user's whole session, which would make a component-held `DbContext` long-lived and shared. `WebLayeringTests.ComponentsReachDataOnlyThroughApiClients` enforces this.
- **Endpoints**: Each feature maps its endpoints onto the group returned by `MapApi()` (e.g. `api.MapOrderEndpoints()` in `Api/Orders/OrderEndpoints.cs`). `GET` endpoints query `I*Queries` directly; write endpoints call `I*AppService` and return `result.ToHttpResult()`, `result.ToCreatedHttpResult(...)`, or `result.ToUpdatedHttpResult(...)`. The `/api` prefix keeps their error responses out of the HTML not-found page.
- **API clients**: Each feature gets its own client (e.g. `ApiClients/Orders/OrdersApiClient.cs`) that builds the `HttpRequestMessage` and delegates to `ApiTransport` (`SendAsync` for reads/bodyless commands and `SendForLocationAsync` for writes returning a `Location` header), which maps the response back to `OperationResult` / `OperationResult<T>` (field errors and error codes intact, server errors logged and hidden). Clients are their own types: implementing an `I*AppService` or `I*Queries` would replace the real service in the shared container and make the endpoints call themselves.
- **Prerendering**: Interactive pages run `OnInitializedAsync` once during prerender and again when the circuit connects; persist loaded data with `[PersistentState]` so each page load calls the API once.
- **Base address**: `Api:BaseAddress` points the clients at this host (set in `appsettings.Development.json`, `Api__BaseAddress` elsewhere); the host fails fast at startup when it is missing.
- Run production-like checks from `dotnet publish` output: framework static assets such as `blazor.web.js` are served from build output only in the Development environment.
<!--#endif-->

## Workflow

- All work belongs on feature branches; `develop` and `main` change only through merges.

## Testing Standards & Conventions

### Where to Put Tests
Tests are split into three .NET test projects so fast unit/architecture tests stay decoupled from EF Core, ASP.NET Core, Aspire, and Docker:
- `tests/DddTemplate.UnitTests/`: Fast, no-database tests (`Architecture/`, `Domain/`).
  - `Architecture/`: Project dependency, framework boundary, and rich-aggregate architecture checks (`LayeringTests.cs`).
  - `Domain/`: Pure domain unit tests and value-object/converter tests (no database needed).
  - `Infrastructure/`: Test-only domain types (probe entities) for testing the building blocks.
- `tests/DddTemplate.IntegrationTests/`: Database and host integration tests (`Data/`, `Application/`, `Api/`, `Infrastructure/`).
<!--#if (IsBlazorHost)-->
  - `Architecture/`: Blazor component boundary checks (`WebLayeringTests.cs`).
<!--#endif-->
  - `Data/`: `AppDbContext` mappings, concurrency, and schema constraint tests. Persistence conventions (domain-assigned keys, aggregate versions, `SaveChanges` translation) are tested through the test-only `ProbeDbContext : DomainDbContext` (`Infrastructure/Data/`), whose tables `DataFixture` creates next to `AppDbContext`'s.
  - `Application/`: Use-case and aggregate invariant tests through application service interfaces.
<!--#if (IsApiProject)-->
  - `Api/`: HTTP integration tests against the host (`WebApplicationFactory`), covering `/api` endpoints, the error contract, health probes, forwarded headers, and telemetry (OpenTelemetry in-memory exporter).
<!--#endif-->
<!--#if (IsBlazorHost)-->
  - `Api/`: HTTP integration tests against the host (`WebApplicationFactory`), covering `/api` endpoints, page status codes, the error contract, health probes, forwarded headers, and telemetry (OpenTelemetry in-memory exporter).
<!--#endif-->
  - `Infrastructure/`: Shared fixtures, `[CollectionDefinition]` classes, test-data builders, and test doubles such as `ThrowingEndpointStartupFilter` (`Api/`), which makes an `/api` endpoint throw through the real pipeline. This folder holds test infrastructure only; test classes live in the tier folders.
- `tests/DddTemplate.AppHostTests/`: AppHost application-model tests (`DistributedApplicationTestingBuilder`): resources, references, environment, and health checks, read in publish form through `ExecutionConfigurationBuilder` without starting any container or process.
<!--#if (IsPwa)-->
- `src/DddTemplate.Web/e2e/`: TypeScript Playwright end-to-end tests that run in WebKit with iPhone device profiles (`playwright.config.ts`), against the production build: `e2e/start-api.mjs` runs `vite build` into a temp directory and serves it from the API (`ASPNETCORE_WEBROOT`, Production environment) on a throwaway database, so the SPA fallback, cache headers, service worker, and offline app shell are tested as deployed. Run them with `npm run test:e2e` after `npx playwright install webkit`.
<!--#endif-->
<!--#if (IsReactHost && !IsPwa)-->
- `src/DddTemplate.Web/e2e/`: TypeScript Playwright end-to-end tests that run in desktop Chromium (`playwright.config.ts`), against the production build: `e2e/start-api.mjs` runs `vite build` into a temp directory and serves it from the API (`ASPNETCORE_WEBROOT`, Production environment) on a throwaway database, so the SPA fallback and cache headers are tested as deployed. Run them with `npm run test:e2e` after `npx playwright install chromium`.
<!--#endif-->
<!--#if (IncludeE2e)-->
- `tests/e2e/`: TypeScript Playwright end-to-end tests (`tests/`, `specs/`, `playwright.config.ts`), ready for Playwright Test Agents (`planner`, `generator`, `healer`) via `tests/seed.spec.ts`. The suite starts the host itself and waits for `/health/ready`.
<!--#endif-->
<!--#if (IsReactHost && IsPostgres)-->
- With PostgreSQL, set `ConnectionStrings__DefaultConnection` to a disposable database before running the React suite; it writes to it.
<!--#endif-->

Namespaces match the folder structure in every test project (e.g. `Infrastructure/Api/ApiCollection.cs` uses `DddTemplate.IntegrationTests.Infrastructure.Api`, and `Infrastructure/Common/` uses `DddTemplate.IntegrationTests.Infrastructure.Common`).

### How to Write Tests
- **Outcome-Based Test Naming**: Name test methods in PascalCase stating the observable outcome (e.g., `PlacingAnEmptyOrderReturnsValidationFailure`, `UnknownRouteReturnsNotFoundPage`), never `Method_Condition_Expected` with underscores.
- **Seam-Based & Single-Tier Assertions**: Assert behavior through public interfaces (`I*AppService`, `I*Queries`, HTTP endpoints) without mocking internal collaborators. Assert each fact at the lowest tier that can express it and do not repeat it at higher tiers.
- **Shared Fixtures, Scoped Isolation**: Tests that need the database or the host share one fixture per tier through a named `[Collection]`. A test class in such a collection implements `IAsyncDisposable`, creates `_scope = fixture.Services.CreateAsyncScope()` in its constructor, resolves services from `_scope.ServiceProvider`, and disposes the scope, so `DbContext` state never leaks across tests.
- **Test Configuration**: Point the host at a test database with `UseSetting("ConnectionStrings:DefaultConnection", ...)` on the `WebApplicationFactory`'s web host builder, as `Infrastructure/Api/HostFactory.cs` does, so tests never touch a developer's database.
<!--#if (IsSqlite)-->
- **Test Databases**: SQLite tests use a unique temp-file database per fixture (`Data Source=<temp path>`) and delete it on dispose; build the schema with `MigrateAsync` once migrations exist (`EnsureCreatedAsync` bypasses migrations).
<!--#endif-->
<!--#if (IsPostgres)-->
- **Test Databases**: PostgreSQL tests run against a container (`Testcontainers.PostgreSql`) started once per collection fixture; build the schema with `MigrateAsync` (`EnsureCreatedAsync` bypasses migrations).
<!--#endif-->
- **Pinned Time**: Code under test reads time from `TimeProvider`; pin it with `MutableTimeProvider` (`Infrastructure/Common/`) instead of the system clock. `ApplicationFixture` registers one at `ApplicationFixture.UtcNow` (`fixture.Clock`); advancing it moves "now" for later tests in the collection, so assert relative to `UtcNow` where you can.
- **Collision-Free Test Data**: Tests share a database within each collection, so generate unique markers per test (`Guid.NewGuid()` or deterministic sequential counters in `Infrastructure/Common/`). `Random.Shared` values are a birthday-paradox collision against a shared database, not a marker.
- **Shared Test Data & Builders**: Put unique-value generators and DTO builders in `tests/DddTemplate.IntegrationTests/Infrastructure/Common/` and call them from every tier instead of copying a private `Unique…`/`New…`/`Create…` helper into each test class.
- **Cancellation**: Pass `TestContext.Current.CancellationToken` to every async call in a test, so a cancelled or timed-out run stops promptly.
