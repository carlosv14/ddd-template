# DddTemplate

A Domain-Driven Design (DDD) layered .NET 10 solution.

## Architecture

- `src/DddTemplate.Domain.Shared`: Constants, enums, `Error`, and `OperationResult`.
- `src/DddTemplate.Domain`: Entities and aggregate roots (domain-assigned version 7 GUID identities, an optimistic concurrency `Version` on every aggregate), value objects, domain services, `IUnitOfWork`, and write repository interfaces.
- `src/DddTemplate.Application.Contracts`: Feature-organized application service interfaces, read-only `I*Queries` interfaces, response DTOs (`Dtos/`), and request records (`Requests/`), plus the shared `PagedRequest`/`PagedResult` contracts (`Common/`).
- `src/DddTemplate.Application`: Write-side application service implementations and unit-of-work orchestration.
- `src/DddTemplate.EntityFrameworkCore`: `DomainDbContext` (domain-assigned keys, aggregate versioning, and translation of database failures into domain exceptions), `AppDbContext` (`IUnitOfWork`), EF configurations, `EfRepositoryBase`, write repository implementations, and read-only `I*Queries` projections (`Queries/`).
- `src/DddTemplate.ServiceDefaults`: Host defaults shared by every service: OpenTelemetry logs, metrics, and traces, the `/health/live` and `/health/ready` probes, and forwarded headers from trusted proxies.
- `src/DddTemplate.AspNetCore`: ASP.NET Core plumbing shared by the hosts: `OperationResult` to `ProblemDetails` mapping, exception handler backstops, and startup migration.
<!--#if (IsApiHost)-->
- `src/DddTemplate.Api`: ASP.NET Core Web API host with ProblemDetails, OpenAPI (`/openapi/v1.json` in Development), and health probes.
<!--#endif-->
<!--#if (IsReactHost)-->
- `src/DddTemplate.Api`: ASP.NET Core Web API host with ProblemDetails, OpenAPI (`/openapi/v1.json` in Development), health probes, and the built React app served from `wwwroot` with client-side routing fallback.
<!--#endif-->
<!--#if (IsPwa)-->
- `src/DddTemplate.Web`: React PWA (Vite, React, TypeScript, Tailwind CSS v4, shadcn/ui, vite-plugin-pwa) with Playwright WebKit end-to-end tests in `e2e/` that run against the production build.
<!--#endif-->
<!--#if (IsReactHost && !IsPwa)-->
- `src/DddTemplate.Web`: React single-page app (Vite, React, TypeScript, Tailwind CSS v4, shadcn/ui) with Playwright end-to-end tests in `e2e/` that run against the production build.
<!--#endif-->
<!--#if (IsReactHost)-->
- `Dockerfile`, `docker-compose.yml`, `.env.example`: Container build and deployment of the API and the web app as one image.
<!--#endif-->
<!--#if (IsBlazorHost)-->
- `src/DddTemplate.Web`: Blazor Interactive Server host with Error/NotFound pages, `/api` endpoints (`Api/`) that pages call through typed API clients (`ApiClients/`), and health probes.
<!--#endif-->
- `src/DddTemplate.AppHost`: Aspire AppHost that runs the solution locally with the Aspire dashboard (development only).
- `tests/DddTemplate.UnitTests`: Fast, no-database architecture layering checks (`LayeringTests`) and domain unit tests.
- `tests/DddTemplate.IntegrationTests`: Database, application service, and HTTP host (`WebApplicationFactory`) integration tests with shared collection fixtures.
- `tests/DddTemplate.AppHostTests`: AppHost application-model tests (resources, wiring, health checks) that start nothing.
<!--#if (IncludeE2e)-->
- `tests/e2e`: TypeScript Playwright end-to-end tests with `tests/seed.spec.ts` and `specs/` ready for Playwright Test Agents.
<!--#endif-->

## Getting Started

### Run with the AppHost

The Aspire AppHost is the quickest way to run the solution locally: it starts everything below and opens the Aspire dashboard with every resource's logs, traces, and metrics.

```bash
dotnet run --project src/DddTemplate.AppHost
# or, with the Aspire CLI (aspire.config.json points it at the AppHost)
aspire run
```

It needs the .NET 10 SDK; the first run may ask you to trust the ASP.NET Core development certificate.

Resources:

<!--#if (IsBlazorHost)-->
- `web`: the Blazor host, reported healthy once `/health/ready` answers. Its `Api__BaseAddress` is set to its own endpoint.
<!--#endif-->
<!--#if (IsApiProject)-->
- `api`: the API host, reported healthy once `/health/ready` answers.
<!--#endif-->
<!--#if (IsReactHost)-->
- `web`: the Vite dev server with hot reload, started once the API is healthy and proxying `/api` to it (`VITE_API_PROXY_TARGET`). Aspire installs its npm packages before starting it.
<!--#endif-->
<!--#if (IsPostgres)-->
- `postgres` and `database`: a PostgreSQL container (a container runtime such as Docker is required) with a persistent data volume, passed to the host as `ConnectionStrings__DefaultConnection`. Aspire generates the password and stores it in the AppHost's user secrets; deleting the volume resets the database.
<!--#endif-->
<!--#if (IsSqlite)-->
- The SQLite database lives in `src/DddTemplate.AppHost/.data/` (gitignored); delete the folder to reset it.
<!--#endif-->

The AppHost is for development only; deploy the host on its own.

### Configuration (Connection String)

Database connection strings are intentionally excluded from `appsettings.json` and `appsettings.Development.json`. The host validates `ConnectionStrings:DefaultConnection` at startup and fails fast if it is missing or empty. Under the AppHost, Aspire supplies it.

To run the host on its own during local development, store it in .NET User Secrets:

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

Pages call the host's own `/api` endpoints over HTTP, so the host needs to know its own URL. `appsettings.Development.json` sets `Api:BaseAddress` to the local launch URL, and the AppHost sets it to the address it assigns; in production or containers, provide it via the `Api__BaseAddress` environment variable. The host fails fast at startup when it is missing.
<!--#endif-->

### Health and Telemetry

- `/health/live` answers as long as the process runs; `/health/ready` also checks the database. Both are mapped in every environment, report only a status, and are left out of traces.
- Logs, metrics, and traces go through OpenTelemetry. They are exported over OTLP only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set (the AppHost sets it for the dashboard); set `OTEL_SERVICE_NAME` to override the service name, which defaults to the app name.

### Behind a Reverse Proxy

In production, run the host behind a TLS-terminating reverse proxy (e.g. Caddy). The host honors `X-Forwarded-For` / `X-Forwarded-Proto` only from loopback and from the proxies you list, so callers cannot spoof the scheme or client IP:

```bash
ForwardedHeaders__KnownProxies=10.0.0.5          # IP addresses, comma-separated
ForwardedHeaders__KnownNetworks=172.16.0.0/12     # CIDR ranges, comma-separated
```

An invalid entry stops startup with an error naming the setting.

### Run Tests

```bash
# Run all .NET tests (unit, integration, and AppHost)
dotnet test

# Run fast unit & architecture tests only (no DB / Docker / host build)
dotnet test tests/DddTemplate.UnitTests
```

The AppHost tests inspect the application model without starting anything.
<!--#if (IsPostgres)-->
The PostgreSQL integration tests start a PostgreSQL container (Testcontainers), so they need Docker.
<!--#endif-->
<!--#if (IsReactHost)-->

### Web App

Run both through the AppHost (see above), or run the API, then the Vite dev server, which proxies `/api` to the API's `http` launch profile:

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

The suite tests the app as it is deployed: it builds the web app for production into a temp directory and serves it from the API on a throwaway database, so the SPA fallback, cache headers, service worker, and offline app shell are covered. It runs in WebKit with iPhone device profiles:

```bash
cd src/DddTemplate.Web
npx playwright install webkit
npm run test:e2e
```
<!--#endif-->
<!--#if (IsReactHost && !IsPwa)-->

### End-to-End Tests (Playwright, Chromium)

The suite tests the app as it is deployed: it builds the web app for production into a temp directory and serves it from the API on a throwaway database, so the SPA fallback and cache headers are covered. It runs in desktop Chromium:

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

The `Dockerfile` builds the web app and the API into one non-root image that serves both on port 8080, with a liveness `HEALTHCHECK` on `/health/live`; `docker-compose.yml` checks readiness on `/health/ready`.

```bash
cp .env.example .env   # then edit .env
docker compose up -d --build
```

Put a TLS-terminating reverse proxy (e.g. Caddy) in front of the app. The port is published on `127.0.0.1` by default, for a proxy on the same machine; for a proxy on another machine set `APP_BIND_ADDRESS=0.0.0.0` and firewall the port so only the proxy can reach it. Tell the app which proxy to trust with `FORWARDED_KNOWN_PROXIES` or `FORWARDED_KNOWN_NETWORKS` in `.env`: a proxy on the Docker host connects from the compose network's gateway (e.g. `172.18.0.1`), so `.env.example` suggests `FORWARDED_KNOWN_NETWORKS=172.16.0.0/12`. Without it the app still works but sees `http` and the proxy's address instead of the original scheme and client IP.
<!--#endif-->
<!--#if (IsReactHost && IsSqlite)-->

The SQLite database lives in the `/data` volume (a named volume by default, or the host directory in `DATA_DIR`, which must be writable by UID 1654).
<!--#endif-->
<!--#if (IsReactHost && IsPostgres)-->

`docker-compose.yml` also runs PostgreSQL; set `POSTGRES_PASSWORD` in `.env`.
<!--#endif-->
