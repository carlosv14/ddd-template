# Changelog

Changes to the `ddd-sln` template, newest first. Versions follow the rules in `TEMPLATE_README.md` (Versioning).

## 2.1.0

### Added

- `--host react`: the `*.Api` project serving a React app from `wwwroot` (`SpaFallbackExtensions`: immutable caching for hashed assets, `no-cache` for the shell, service worker, and manifest, `404` problem responses for unknown `/api` routes, and `index.html` for client routes), plus `src/*.Web`: Vite, React 19, TypeScript, Tailwind CSS v4, shadcn/ui (stock theme, no components), vite-plugin-pwa (Workbox), placeholder iOS Home Screen icons, a Vite dev proxy to the API, oxlint, and a Playwright smoke suite that runs in WebKit with iPhone device profiles. `--pwa false` (react host only) generates a plain SPA instead: no vite-plugin-pwa, manifest, service worker, or PWA icons, and Playwright in desktop Chromium. Deployment files are always included for this host: a multi-stage `Dockerfile` (non-root, `/data` volume for SQLite, `HEALTHCHECK` on `/health`), `docker-compose.yml` (with a PostgreSQL service for `--db postgres`), `.dockerignore`, and `.env.example`.
- `UniqueConstraintViolationException` (Domain), thrown by `AppDbContext.SaveChangesAsync` when a unique index or primary key rejects a write (SQLite extended codes 2067 and 1555, PostgreSQL SQLSTATE 23505). Application services map it to a feature `Conflict` result; every host registers `UniqueConstraintViolationExceptionHandler` as a backstop that answers an unmapped violation with `409` (`persistence.unique_constraint_violation`).
- `TimeProvider.System` registered by `AddApplication()` (only when no clock is registered), and the `MutableTimeProvider` test clock, which `ApplicationFixture` registers at a fixed instant.
- `DatabaseInitializationHostedService` in every host: applies pending migrations at startup, creating the SQLite database directory first (`SqliteDatabasePathResolver`).
- Forwarded headers (`X-Forwarded-For`, `X-Forwarded-Proto`) trusted in every host, for running behind a TLS-terminating reverse proxy such as Caddy.
- `.editorconfig` marks `Migrations/*.cs` as `generated_code`.
- `NuGet.config` in every generated solution: `<clear />`, nuget.org only, and a `*` package source mapping, so machine or user feeds never affect a restore and central package management raises no NU1507.
- `AGENTS.md` rules for unique constraint races, time, startup migration, hosting behind a reverse proxy, and the React PWA.

### Fixed

- `AppDbContext` now implements `IUnitOfWork.Reset()` (`ChangeTracker.Clear()`); generated solutions failed to compile in 2.0.0.
- Stray local `.nuget/` folders (including a NuGet package cache) are no longer copied into generated solutions.

## 2.0.0

- Initial version under version control: Domain.Shared, Domain, Application.Contracts, Application, EntityFrameworkCore, and an `api` or `blazor` host, with code-first `Error` / `OperationResult`, CQS, SQLite or PostgreSQL, and optional Playwright E2E tests and agent docs.
