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
dotnet new ddd-sln -n MyApp --include-agent-docs false
```

### Options

| Flag | Values | Default | Description |
| --- | --- | --- | --- |
| `--host` | `api`, `blazor`, `react` | `api` | Presentation/host layer: `*.Api`, Blazor `*.Web`, or `*.Api` serving a React PWA in `*.Web` |
| `--db` | `sqlite`, `postgres` | `sqlite` | EF Core database provider |
| `--includeE2e` | `auto`, `true`, `false` | `auto` | TypeScript Playwright E2E suite in `tests/e2e` (`auto` = included for Blazor, omitted for API). Ignored for `react`, which always ships its own WebKit suite in `src/*.Web/e2e` |
| `--pwa` | `true`, `false` | `true` | React host only: installable PWA (vite-plugin-pwa, manifest, iOS Home Screen icons, Playwright in WebKit on iPhone profiles) or a plain SPA tested in desktop Chromium. Ignored for `api` and `blazor` |
| `--include-agent-docs` | `true`, `false` | `true` | Include `AGENTS.md` and `scripts/sync-skills.sh` |

### React Host

`--host react` generates the `*.Api` project (identical to the `api` host, plus `SpaFallbackExtensions` to serve the built app from `wwwroot`) and `src/*.Web`, a Vite + React + TypeScript app with Tailwind CSS v4 and shadcn/ui initialized with its stock theme and no components. By default (`--pwa true`) it is a PWA: vite-plugin-pwa (Workbox), placeholder icons suited to iOS Home Screen install, and a Playwright suite that runs in WebKit with iPhone device profiles. `--pwa false` drops all of that for a plain SPA whose Playwright suite runs in desktop Chromium. It always includes the deployment files: a multi-stage `Dockerfile` (non-root, `/data` volume for SQLite, `HEALTHCHECK` on `/health`), `docker-compose.yml`, `.dockerignore`, and `.env.example`. CI workflows and deployment runbooks are left to the consuming app.

The React overlay lives in `hosts/react/` and is mapped onto the output root only for `--host react`. The web project keeps two manifests with their own lockfiles: `package.json` / `package-lock.json` for the PWA and `package.spa.json` / `package-lock.spa.json` for `--pwa false`, renamed on generation. Change dependencies in both and regenerate each lockfile with `npm install`.

Every generated solution has a `NuGet.config` that clears inherited package sources and maps every package to nuget.org, so restores do not depend on (or warn about) the feeds configured on the machine. The template's own working folder uses the same file.

### Updating Agent Skills

Re-run the sync script in any generated project to pull the latest skill updates into `.agents/skills/`:

```bash
bash scripts/sync-skills.sh
```

## Versioning

Current version: **2.1.0**, recorded in `.template.config/template.json` (`"version"`). Changes per version are in `CHANGELOG.md`.

`dotnet new` does not read this field and does not print a version for path-installed templates, so it exists for the humans and agents tracking drift. Bump it before generating anything new, using semver over the template's public surface (the layer projects, `AGENTS.md` conventions, and the base building blocks):

- **major**: a breaking change to that surface. The `OperationResult`/`Error` redesign, which replaced `OperationErrorCodes` with `Error`/`ErrorType` and `Match`, was a major.
- **minor**: a new capability that existing generated code keeps compiling against, such as a new host or database option, or a new base primitive.
- **patch**: fixes and documentation only.

Record the version a project was generated from in that project's docs, so the next diff starts from a known point.

## Uninstall

```bash
dotnet new uninstall /Users/cvare/RiderProjects/DddTemplate
```
