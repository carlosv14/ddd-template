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
<!--#if (IsReactHost)-->
- `src/DddTemplate.Api`: ASP.NET Core Web API host, ProblemDetails, OpenAPI (`/openapi/v1.json` in Development), `/health` DB check, and the built React app served from `wwwroot` with client-side routing fallback.
<!--#endif-->
<!--#if (IsPwa)-->
- `src/DddTemplate.Web`: React PWA (Vite, React, TypeScript, Tailwind CSS v4, shadcn/ui, vite-plugin-pwa) with Playwright WebKit end-to-end tests in `e2e/`.
<!--#endif-->
<!--#if (IsReactHost && !IsPwa)-->
- `src/DddTemplate.Web`: React single-page app (Vite, React, TypeScript, Tailwind CSS v4, shadcn/ui) with Playwright end-to-end tests in `e2e/`.
<!--#endif-->
<!--#if (IsReactHost)-->
- `Dockerfile`, `docker-compose.yml`, `.env.example`: Container build and deployment of the API and the web app as one image.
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

<!--#if (IsApiProject && IsSqlite)-->
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Data Source=dddtemplate.db" --project src/DddTemplate.Api
```
<!--#endif-->
<!--#if (IsApiProject && IsPostgres)-->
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

Packages restore only from nuget.org (`NuGet.config`), regardless of the feeds configured on the machine.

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
<!--#if (IsReactHost)-->

### Web App

Run the API, then the Vite dev server, which proxies `/api` to the API's `http` launch profile:

```bash
dotnet run --project src/DddTemplate.Api --launch-profile http
cd src/DddTemplate.Web
npm install
npm run dev
```

Other scripts in `src/DddTemplate.Web`: `npm run build` (type-check and production build into `dist/`), `npm run lint` (oxlint), and `npm run typecheck`.

shadcn/ui is initialized with its stock theme and no components; add what the app needs with `npx shadcn@latest add <component>`. Replace the placeholder icons in `public/` before shipping.
<!--#endif-->
<!--#if (IsPwa)-->

### End-to-End Tests (Playwright, WebKit)

The suite starts the API on a throwaway database and the Vite dev server, then runs in WebKit with iPhone device profiles:

```bash
cd src/DddTemplate.Web
npx playwright install webkit
npm run test:e2e
```
<!--#endif-->
<!--#if (IsReactHost && !IsPwa)-->

### End-to-End Tests (Playwright, Chromium)

The suite starts the API on a throwaway database and the Vite dev server, then runs in desktop Chromium:

```bash
cd src/DddTemplate.Web
npx playwright install chromium
npm run test:e2e
```
<!--#endif-->
<!--#if (IsReactHost && IsPostgres)-->

Set `ConnectionStrings__DefaultConnection` to a disposable PostgreSQL database before running the suite.
<!--#endif-->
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

<!--#if (IsApiProject)-->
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
<!--#if (IsReactHost)-->

### Deploy with Docker

The `Dockerfile` builds the web app and the API into one non-root image that serves both on port 8080, with a `HEALTHCHECK` on `/health`.

```bash
cp .env.example .env   # then edit .env
docker compose up -d --build
```

Put a TLS-terminating reverse proxy (e.g. Caddy) in front of the published port and expose only the proxy: the host trusts the proxy's `X-Forwarded-For` / `X-Forwarded-Proto` headers so it sees the original scheme and client IP.
<!--#endif-->
<!--#if (IsReactHost && IsSqlite)-->

The SQLite database lives in the `/data` volume (a named volume by default, or the host directory in `DATA_DIR`, which must be writable by UID 1654).
<!--#endif-->
<!--#if (IsReactHost && IsPostgres)-->

`docker-compose.yml` also runs PostgreSQL; set `POSTGRES_PASSWORD` in `.env`.
<!--#endif-->
