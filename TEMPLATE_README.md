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

# Omit AGENTS.md and agent skills
dotnet new ddd-sln -n MyApp --include-agent-docs false
```

### Options

| Flag | Values | Default | Description |
| --- | --- | --- | --- |
| `--host` | `api`, `blazor` | `api` | Presentation/host layer (`*.Api` or `*.Web`) |
| `--db` | `sqlite`, `postgres` | `sqlite` | EF Core database provider |
| `--includeE2e` | `auto`, `true`, `false` | `auto` | TypeScript Playwright E2E suite (`auto` = included for Blazor, omitted for API) |
| `--include-agent-docs` | `true`, `false` | `true` | Include `AGENTS.md` and `scripts/sync-skills.sh` |

### Updating Agent Skills

Re-run the sync script in any generated project to pull the latest skill updates into `.agents/skills/`:

```bash
bash scripts/sync-skills.sh
```

## Versioning

Current version: **2.0.0**, recorded in `.template.config/template.json` (`"version"`).

`dotnet new` does not read this field and does not print a version for path-installed templates, so it exists for the humans and agents tracking drift. Bump it before generating anything new, using semver over the template's public surface (the layer projects, `AGENTS.md` conventions, and the base building blocks):

- **major**: a breaking change to that surface. The `OperationResult`/`Error` redesign, which replaced `OperationErrorCodes` with `Error`/`ErrorType` and `Match`, was a major.
- **minor**: a new capability that existing generated code keeps compiling against, such as a new host or database option, or a new base primitive.
- **patch**: fixes and documentation only.

Record the version a project was generated from in that project's docs, so the next diff starts from a known point.

## Uninstall

```bash
dotnet new uninstall /Users/cvare/RiderProjects/DddTemplate
```
