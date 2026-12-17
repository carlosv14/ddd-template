# DDD Layered Solution Template (`ddd-sln`)

A reusable .NET 10 Domain-Driven Design (DDD) layered solution template.

## Install

```bash
dotnet new install /Users/cvare/RiderProjects/DddTemplate
```

## Usage

```bash
# Default: ASP.NET Core Web API (.Api) + SQLite + agent docs & skills
dotnet new ddd-sln -n MyApp --allow-scripts yes

# Blazor Interactive Server (.Web) + PostgreSQL
dotnet new ddd-sln -n MyApp --host blazor --db postgres --allow-scripts yes

# Web API (.Api) serving a React PWA (.Web) + Docker deployment files
dotnet new ddd-sln -n MyApp --host react --allow-scripts yes

# Same, as a plain React SPA (no service worker or manifest; Playwright in desktop Chromium)
dotnet new ddd-sln -n MyApp --host react --pwa false --allow-scripts yes

# Omit AGENTS.md and agent skills
dotnet new ddd-sln -n MyApp --includeAgentDocs false
```

### Options

| Flag | Values | Default | Description |
| --- | --- | --- | --- |
| `--host` | `api`, `blazor`, `react` | `api` | Presentation/host layer: `*.Api`, Blazor `*.Web`, or `*.Api` serving a React PWA in `*.Web` |
| `--db` | `sqlite`, `postgres` | `sqlite` | EF Core database provider |
| `--includeE2e` | `auto`, `true`, `false` | `auto` | TypeScript Playwright E2E suite in `tests/e2e` (`auto` = included for Blazor, omitted for API). Ignored for `react`, which always ships its own suite in `src/*.Web/e2e` |
| `--pwa` | `true`, `false` | `true` | React host only: installable PWA (vite-plugin-pwa, manifest, iOS Home Screen icons, Playwright in WebKit on iPhone profiles) or a plain SPA tested in desktop Chromium. Ignored for `api` and `blazor` |
| `--includeAgentDocs` | `true`, `false` | `true` | Include `AGENTS.md` and `scripts/sync-skills.sh` (a post-action runs the script, so pass `--allow-scripts yes`; with `--allow-scripts no`, `dotnet new` exits with code 105 for the skipped post-action, and the output is complete) |

### What Every Solution Gets

- The layer projects (`Domain.Shared`, `Domain`, `Application.Contracts`, `Application`, `EntityFrameworkCore`), the host, and two shared host projects: `*.ServiceDefaults` (OpenTelemetry, `/health/live` and `/health/ready`, forwarded headers from configured proxies) and `*.AspNetCore` (`OperationResult` to `ProblemDetails`, exception handler backstops, startup migration).
- `*.AppHost`, an Aspire AppHost for local development (`dotnet run --project src/*.AppHost` or `aspire run`): the host, the database (a PostgreSQL container for `--db postgres`, a file under the AppHost's `.data/` for SQLite), the Vite dev server for `--host react`, and the Aspire dashboard. It is never deployed.
- Three test projects: `*.UnitTests`, `*.IntegrationTests`, and `*.AppHostTests`.
- Domain building blocks: non-generic `Entity` / `AggregateRoot` with domain-assigned version 7 GUIDs, and optimistic concurrency on every aggregate (`Version`, `ConcurrencyConflictException`).

### React Host

`--host react` generates the `*.Api` project (identical to the `api` host, plus `SpaFallbackExtensions` to serve the built app from `wwwroot`) and `src/*.Web`, a Vite + React + TypeScript app with Tailwind CSS v4 and shadcn/ui initialized with its stock theme and no components. By default (`--pwa true`) it is a PWA: vite-plugin-pwa (Workbox), placeholder icons suited to iOS Home Screen install, and a Playwright suite that runs in WebKit with iPhone device profiles. `--pwa false` drops all of that for a plain SPA whose Playwright suite runs in desktop Chromium. Its Playwright suite runs against the production build served by the API, so the SPA fallback, cache headers, and (for the PWA) the service worker are tested as deployed. It always includes the deployment files: a multi-stage `Dockerfile` (non-root, `/data` volume for SQLite, liveness `HEALTHCHECK` on `/health/live`), `docker-compose.yml` (readiness check on `/health/ready`, port bound to `127.0.0.1` unless `APP_BIND_ADDRESS` says otherwise, trusted proxies from `.env`), `.dockerignore`, and `.env.example`. CI workflows and deployment runbooks are left to the consuming app.

Every generated solution has a `NuGet.config` that clears inherited package sources and maps every package to nuget.org, so restores do not depend on (or warn about) the feeds configured on the machine. The template's own working folder uses the same file.

### Updating Agent Skills

Re-run the sync script in any generated project to pull the latest skill updates into `.agents/skills/`:

```bash
bash scripts/sync-skills.sh
```

## Versioning

Current version: **3.0.0**, recorded in `.template.config/template.json` (`"version"`). Changes per version are in `CHANGELOG.md`.

`dotnet new` does not read this field and does not print a version for path-installed templates, so it exists for the humans and agents tracking drift. Bump it before generating anything new, using semver over the template's public surface (the layer projects, `AGENTS.md` conventions, and the base building blocks):

- **major**: a breaking change to that surface. The `OperationResult`/`Error` redesign, which replaced `OperationErrorCodes` with `Error`/`ErrorType` and `Match`, was a major.
- **minor**: a new capability that existing generated code keeps compiling against, such as a new host or database option, or a new base primitive.
- **patch**: fixes and documentation only.

Record the version a project was generated from in that project's docs, so the next diff starts from a known point.

## Maintaining the Template

This section is for changing the template itself. The repository root is both the template source and a working solution, and `AGENTS.md` at the root carries every variant's rules at once (a block wrapped in `<!--#if (false)-->` at its top tells coding agents so and is stripped from every generated project).

### How Conditionals Work

`dotnet new` evaluates conditionals over the symbols in `.template.config/template.json`: `host`, `db`, `pwa`, `includeE2e`, `includeAgentDocs`, and the computed `IsApiHost`, `IsBlazorHost`, `IsReactHost`, `IsApiProject` (api or react), `IsSqlite`, `IsPostgres`, `IsPwa`, and `IncludeE2e`. The syntax depends on the file type:

- C#: `#if (IsPostgres)` / `#else` / `#endif`. These are also real compiler directives, and the raw repository defines none of the symbols, so the compiler treats each one as false: it drops `#if (IsPostgres)` branches and compiles their `#else` branches. Where C# code chooses, the raw build therefore gets SQLite and the API host: SQLite-default code must be written as `#if (IsPostgres) ... #else ... #endif` (or `#if (!IsPostgres)`), never as a bare `#if (IsSqlite)`, which the raw build silently leaves out.
- Markdown, XML, `.csproj`, `.props`, `.slnx`: `<!--#if (...)-->` ... `<!--#endif-->`. These are comments to everything but the template engine, so the raw repository keeps every branch at once (both database providers' packages, every host's paragraphs).
- TypeScript, JavaScript: `//#if (...)` ... `//#endif`. `.env.example` uses `#if` lines, configured in `SpecialCustomOperations`.

Only one branch of each conditional reaches a generated project, so keep every branch correct for its variant and never let one branch's text assume another's.

### Layout and File Mapping

- `sources` in `template.json` excludes repository-only files (`.github/`, `eng/`, `TEMPLATE_README.md`, `CHANGELOG.md`, local build output) and drops per-host projects and files by condition.
- The React host is an overlay: `hosts/react/` holds the files only that host has (`src/*.Web`, `Dockerfile`, `docker-compose.yml`, `.dockerignore`, `.env.example`) and is mapped onto the output root only for `--host react`. The web project keeps two manifests with their own lockfiles: `package.json` / `package-lock.json` for the PWA and `package.spa.json` / `package-lock.spa.json` for `--pwa false`, renamed on generation. Change dependencies in both and regenerate each lockfile with `npm install`.
- Ports and GUIDs in the source are placeholders that `template.json` replaces with generated symbols: the host's launch ports `5200` / `7200`, the AppHost's launch and dashboard ports (`15281`, `17281`, `19281`, `20281`, `21281`, `22281`), and the user secrets IDs `00000000-0000-0000-0000-000000000000` (host) and `11111111-1111-1111-1111-111111111111` (AppHost). A new port or secret ID needs its own generated symbol, or every generated project shares the value. Likewise, `DddTemplate_AppHost` (the `Projects.*` class Aspire generates, used by `*.AppHostTests`) is replaced through the derived `appHostProjectClass` symbol, because the plain source-name replacement would keep the dots of a name such as `Contoso.Orders`.

### Definition of Done for Template Changes

The raw repository must build and test green on its own, exactly like a generated project: `dotnet build` with 0 warnings, `dotnet test`, `dotnet list package --vulnerable --include-transitive`, and `npm audit` for each web project. A template change is done when the raw repository and every generated combination pass.

### Generating a Variant

Install the working copy into an isolated hive, so your machine's installed templates are not touched, and generate into a temporary directory:

```bash
H=$(mktemp -d)
dotnet new install . --debug:custom-hive "$H"
dotnet new ddd-sln --debug:custom-hive "$H" -n Contoso.Orders -o "$(mktemp -d)/out" --host react --db postgres --allow-scripts no
```

`dotnet new install` picks up every `.template.config/template.json` below the folder, so a nested copy of the repository (such as a git worktree under `.claude/worktrees/`) installs a second template with the same identity and can be generated instead of your working copy. `eng/verify-template.sh` avoids this by installing from a snapshot of the tracked and unignored files.

### Verifying Every Combination

`eng/verify-template.sh` runs the Definition of Done on the raw repository and on generated combinations, each generated from an isolated hive. A combination also fails when its output still contains conditional markers, the host's placeholder user secrets GUID, or the source name `DddTemplate`.

```bash
eng/verify-template.sh --list                 # combination names and their dotnet new arguments
eng/verify-template.sh raw                    # the raw repository only
eng/verify-template.sh react-postgres-pwa     # one combination
eng/verify-template.sh combinations           # every combination
eng/verify-template.sh all                    # raw and every combination
```

Options: `--keep` keeps the work directory (it is always kept on failure), `--work-dir D` puts it in `D`, and `--isolate-nuget` writes a nuget.org-only `NuGet.config` above the outputs for machines with private feeds. `TEMPLATE_TEST_NAME` sets the generated project name (default `Contoso.Orders`) and `E2E_POSTGRES_IMAGE` the throwaway E2E database image (default `postgres:17-alpine`). It needs `dotnet`, Node.js with `npm`, `git`, and `tar`, plus Docker for PostgreSQL combinations.

The combination list lives only in `combinations()` in the script. A new template option needs new rows there, enough to cover each of its values with the options it interacts with.

### Continuous Integration

`.github/workflows/template.yml` runs on pushes to `main` and `develop`, on pull requests, and on demand. It reads the targets from `eng/verify-template.sh --list-json` and runs the script once per target in a matrix, so CI and local runs cannot drift. `global.json` pins no SDK, so the workflow installs the SDK matching the target framework in `Directory.Build.props`.

## Uninstall

```bash
dotnet new uninstall /Users/cvare/RiderProjects/DddTemplate
```
