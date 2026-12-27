# AGENTS.md

.NET 8 solution of shared crosscutting libraries. Every project is `Microsoft.NET.Sdk` — there is **no runnable app and no entrypoint**. Consumers wire things up through the DI/ApplicationBuilder extensions (`AddCrosscuttingApi`, `AddApplicationCrosscutting`, `AddCache`, `UseCrosscuttingApi`, `UseCrosscuttingLogging`).

## Verify

- Only check available: `dotnet build Crosscutting.sln`. No tests, no lint, no formatter, no typecheck, no codegen, no CI.
- SDK installed is .NET 10, but all projects target `net8.0`. There is no `global.json` — do not change `TargetFramework` to match the SDK.
- Expected, not caused by your change: `NU1902` vulnerability warning on `OpenTelemetry.Exporter.OpenTelemetryProtocol 1.12.0` (from `Crosscutting.Api`).
- Build one project with `dotnet build <dir>/<name>.csproj`, but the `.sln` is the source of truth for what actually belongs to the build.

## Naming traps — do not "fix" or rename

Directory name, `.csproj` name, assembly name, and namespaces disagree in two places. Renaming breaks `.sln` entries and `ProjectReference` paths.

| Directory | Project file | Assembly | Namespaces inside |
|---|---|---|---|
| `Croscutting.Common/` (misspelled, one "s") | `Crosscutting.Common.csproj` | `Crosscutting.Common` | `Crosscutting.Common.*` |
| `Crosscutting.Base/` | `Crosscutting.Application.csproj` | `Crosscutting.Application` | mixed `Crosscutting.Base.*` **and** `Crosscutting.Application.*` |

- Common is referenced as `..\Croscutting.Common\Crosscutting.Common.csproj` from `Crosscutting.Api`, `Crosscutting.Base`, `Crosscutting.Cache`.
- New files under `Crosscutting.Base/` have no single root namespace — copy the convention from sibling files.

## Solution membership

`Crosscutting.sln` lists 8 of the 10 `.csproj` files. Excluded, so `dotnet build Crosscutting.sln` silently skips them:

- `Crosscutting.Domain` — **does not compile** (uses `Microsoft.EntityFrameworkCore` types with no EF package reference). Scaffolding leftover (`Class1.cs`).
- `Crosscutting.Notification` (singular) — empty duplicate of `Crosscutting.Notifications`.

Also empty (zero `.cs` files): `Crosscutting.Notifications` and `Crosscutting.Notifications.Abstractions`; `Notifications` does not even reference `Notifications.Abstractions`.

## Dependency graph

- `Crosscutting.Api` → Common
- `Crosscutting.Application` (in `Crosscutting.Base/`) → Common
- `Crosscutting.Cache` → Common
- `Crosscutting.Persistence` → `Crosscutting.Persistence.Abstractions`
- `Crosscutting.Common`, `Persistence.Abstractions`, `Notifications`, `Notifications.Abstractions` → no project references

Common is the root of everything that has references — keep it dependency-light.

## Quirks

- `Nullable` is inconsistent: `enable` in `Crosscutting.Application`, `Crosscutting.Domain`, `Crosscutting.Notifications.Abstractions`; `disable` everywhere else. Match the project you are editing; do not normalize repo-wide.
- `Crosscutting.Application.csproj` excludes `Extensions\**` from compilation — files placed in `Crosscutting.Base/Extensions/` are silently never built.
- NuGet packages are prefixed `PackageId = ang-$(AssemblyName)` (→ `ang-Crosscutting.Common`, …), set only in Api, Application, Common, Persistence, Persistence.Abstractions. Pack with `dotnet pack`; those projects embed the root `..\LICENSE` and `..\README.md`, so do not move or rename them.
- `GitAction-pipeline.yml` at the root is a 0-byte placeholder and not under `.github/workflows/` — nothing runs automatically.
- No `.gitignore`, no `.editorconfig`, no `Directory.Build.props`. `bin/` and `obj/` output sits in the working tree — never edit generated files there. The tree is not a git repo, so there is no diff/stash to inspect.
