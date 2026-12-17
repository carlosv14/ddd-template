# DddTemplate

A Domain-Driven Design (DDD) layered .NET 10 solution.

## Architecture

- `src/DddTemplate.Domain.Shared`: Constants, enums, `OperationResult`, and `PagedRequest`/`PagedResult`.
- `src/DddTemplate.Domain`: Entities, aggregate roots, value objects, domain services, `IUnitOfWork`, and write repository interfaces.
- `src/DddTemplate.Application.Contracts`: Feature-organized application service interfaces, read-only `I*Queries` interfaces, response DTOs (`Dtos/`), and request records (`Requests/`).
- `src/DddTemplate.Application`: Write-side application service implementations and unit-of-work orchestration.
- `src/DddTemplate.EntityFrameworkCore`: `AppDbContext` (`IUnitOfWork`), EF configurations, `EfRepositoryBase`, write repository implementations, and read-only `I*Queries` projections (`Queries/`).
<!--#if (IsApiHost)-->
- `src/DddTemplate.Api`: ASP.NET Core Web API host, ProblemDetails, OpenAPI (`/openapi/v1.json` in Development), and `/health` DB check.
<!--#endif-->
<!--#if (IsBlazorHost)-->
- `src/DddTemplate.Web`: Blazor Interactive Server host with Error/NotFound pages, `/api` endpoints (`Api/`) that pages call through typed API clients (`ApiClients/`), and `/health` DB check.
<!--#endif-->
- `tests/DddTemplate.UnitTests`: Fast, no-database architecture layering checks (`LayeringTests`) and domain unit tests.
- `tests/DddTemplate.IntegrationTests`: Database, application service, and HTTP host (`WebApplicationFactory`) integration tests with shared collection fixtures.
<!--#if (IncludeE2e)-->
- `tests/e2e`: TypeScript Playwright end-to-end tests with `tests/seed.spec.ts` and `specs/` ready for Playwright Test Agents.
<!--#endif-->

## Getting Started

### Configuration (Connection String)

Database connection strings are intentionally excluded from `appsettings.json` and `appsettings.Development.json`. The host validates `ConnectionStrings:DefaultConnection` at startup and fails fast if it is missing or empty.

For local development, store it in .NET User Secrets:

<!--#if (IsApiHost && IsSqlite)-->
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Data Source=dddtemplate.db" --project src/DddTemplate.Api
```
<!--#endif-->
<!--#if (IsApiHost && IsPostgres)-->
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=dddtemplate;Username=postgres;Password=postgres" --project src/DddTemplate.Api
```
<!--#endif-->
<!--#if (IsBlazorHost && IsSqlite)-->
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Data Source=dddtemplate.db" --project src/DddTemplate.Web
```
<!--#endif-->
<!--#if (IsBlazorHost && IsPostgres)-->
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=dddtemplate;Username=postgres;Password=postgres" --project src/DddTemplate.Web
```
<!--#endif-->

In production or containers, provide it via the `ConnectionStrings__DefaultConnection` environment variable.

The host applies pending EF Core migrations at startup, so a deployed instance needs no separate migration step.
<!--#if (IsBlazorHost)-->

### Configuration (API Base Address)

Pages call the host's own `/api` endpoints over HTTP, so the host needs to know its own URL. `appsettings.Development.json` sets `Api:BaseAddress` to the local launch URL; in production or containers, provide it via the `Api__BaseAddress` environment variable. The host fails fast at startup when it is missing.
<!--#endif-->

### Run Tests

```bash
# Run all .NET tests (unit + integration)
dotnet test

# Run fast unit & architecture tests only (no DB / Docker / host build)
dotnet test tests/DddTemplate.UnitTests
```
<!--#if (IncludeE2e)-->

### End-to-End Tests (Playwright)

```bash
cd tests/e2e
npm install
npx playwright install chromium
npm test
```

To initialize Playwright Test Agents (`planner`, `generator`, `healer`) for your preferred AI coding tool, run the corresponding script from `tests/e2e/`:

```bash
npm run agents:init:claude    # Claude Code
npm run agents:init:vscode    # VS Code
npm run agents:init:codex     # Codex
npm run agents:init:opencode  # OpenCode
```
<!--#endif-->

### Database Migrations

Once your connection string is configured, restore the local `dotnet-ef` tool and run migrations:

```bash
dotnet tool restore
```

<!--#if (IsApiHost)-->
```bash
dotnet ef migrations add InitialCreate --project src/DddTemplate.EntityFrameworkCore --startup-project src/DddTemplate.Api
dotnet ef database update --project src/DddTemplate.EntityFrameworkCore --startup-project src/DddTemplate.Api
```

### Run the Host

```bash
dotnet run --project src/DddTemplate.Api
```
<!--#endif-->
<!--#if (IsBlazorHost)-->
```bash
dotnet ef migrations add InitialCreate --project src/DddTemplate.EntityFrameworkCore --startup-project src/DddTemplate.Web
dotnet ef database update --project src/DddTemplate.EntityFrameworkCore --startup-project src/DddTemplate.Web
```

### Run the Host

```bash
dotnet run --project src/DddTemplate.Web
```
<!--#endif-->
