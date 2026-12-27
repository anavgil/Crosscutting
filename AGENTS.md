# AGENTS.md

.NET 10 solution of shared crosscutting libraries (migrated from net8.0; .NET 8 is EOL). Every project is `Microsoft.NET.Sdk` — there is **no runnable app and no entrypoint**. Consumers wire things up through the DI/ApplicationBuilder extensions (`AddCrosscuttingApi`, `AddApplicationCrosscutting`, `AddCache`, `UseCrosscuttingApi`, `UseCrosscuttingLogging`).

## Verify

- Only check available: `dotnet build Crosscutting.sln` → expected **0 errors, 0 warnings** (any `NU1902`/`NU1903` means a package pin regressed). Release gate before publishing: `dotnet build Crosscutting.sln -c Release`.
- No tests, no lint, no formatter, no typecheck, no codegen.
- SDK installed is .NET 10 (`net10.0` targeting packs local). No `global.json` — do not change `TargetFramework` to match a future SDK.
- Pack smoke test: `dotnet pack Croscutting.Common/Crosscutting.Common.csproj -c Release` → must produce `ang-*.nupkg` with `lib/net10.0/` + embedded `LICENSE`/`README.md`.

## CI (real, under `.github/workflows/`)

- 6 workflows (Common, Application/Base, Api, Cache, Persistence, Persistence.Abstractions): `dotnet-version: 10.0.x` (keep in sync with the TFM), `restore → build` on every push to `main` touching their `paths:` (project dir + direct dependencies, e.g. Api also rebuilds when Common changes). `Get Version → pack → nuget push` are gated with `if: startsWith(github.ref, 'refs/tags/')` — **NuGet only receives packages from tags `v*`** (version from `battila7/get-version-action`).
- Publishing uses **NuGet Trusted Publishing (OIDC)**, not API keys: each job declares `permissions: {contents: read, id-token: write}` and runs `NuGet/login@v1` (input `secrets.NUGET_USER` = nuget.org profile name) right before `dotnet nuget push`, which then uses `${{ steps.login.outputs.NUGET_API_KEY }}` (short-lived, 1 h, single use). nuget.org needs one Trusted Publishing policy per workflow **file name** (`common.yml`, …) for repo `anavgil/Crosscutting`; if `NUGET_USER` or a policy is missing, the push step fails with 401/403. The old `NUGET_APIKEY` secret is obsolete.
- Keep `paths:` in sync with real directories (note `Croscutting.Common` misspelling) — a wrong pattern silently disables push validation (the old `Crosscutting.Common` pattern never matched and no push ever built).
- Root `GitAction-pipeline.yml` is a 0-byte leftover, not a workflow — ignore it.

## Package versions — deliberate pins, do not "clean up"

- Platform line is **10.0.16** (`Microsoft.Extensions.*`, EF Core): the 11.x line is .NET 11, not a free upgrade for a `net10.0` project.
- **MediatR must stay ≤ 12.5.0** (Apache-2.0). From 13.0.0 it moved to LuckyPennySoftware's commercial license (license key required at runtime, burden falls on `ang-*` consumers). Upgrading it is an explicit product decision, not maintenance.
- Vulnerability overrides in `Crosscutting.Api.csproj` — removing them reintroduces NU1902/NU1903:
  - `KubernetesClient 17.0.14` + `YamlDotNet 18.1.2` (HealthChecks.UI 9.0.0 drags vulnerable 15.0.1/16.3.0)
  - `System.Text.Json 11.0.1` (Serilog.Settings.Configuration → DependencyModel 11.0.0 drags vulnerable 11.0.0)
- `Serilog.Enrichers.Span 3.1.0`, `FluentResults 4.0.0` are already the latest versions.
- Hybrid Cache uses `Microsoft.Extensions.Caching.Hybrid 10.0.0` (the GA net10 package line); do not replace it with 10.0.16, which is not a package version in that package.

## Naming traps — do not "fix" or rename

Directory name, `.csproj` name, assembly name, and namespaces disagree in two places. Renaming breaks `.sln` entries, `ProjectReference` paths, and CI `PROJECT_PATH` env vars.

| Directory | Project file | Assembly | Namespaces inside |
|---|---|---|---|
| `Croscutting.Common/` (misspelled, one "s") | `Crosscutting.Common.csproj` | `Crosscutting.Common` | `Crosscutting.Common.*` |
| `Crosscutting.Base/` | `Crosscutting.Application.csproj` | `Crosscutting.Application` | mixed `Crosscutting.Base.*` **and** `Crosscutting.Application.*` |

- Common is referenced as `..\Croscutting.Common\Crosscutting.Common.csproj` from `Crosscutting.Api`, `Crosscutting.Base`, `Crosscutting.Cache`.
- New files under `Crosscutting.Base/` have no single root namespace — copy the convention from sibling files.

## Solution membership

All 9 `.csproj` files are in `Crosscutting.sln`. `Crosscutting.Notification` (singular, empty duplicate) was deleted during the net10 migration; `Crosscutting.Notifications` and `Crosscutting.Notifications.Abstractions` remain empty placeholders (no `.cs` files, and `Notifications` does not reference its `.Abstractions`).

## Dependency graph

- `Crosscutting.Api` → Common
- `Crosscutting.Application` (in `Crosscutting.Base/`) → Common
- `Crosscutting.Cache` → Common
- `Crosscutting.Persistence` → `Crosscutting.Persistence.Abstractions`
- `Crosscutting.Domain` → EF Core (package only); Common, Persistence.Abstractions, Notifications, Notifications.Abstractions → no project references

Common is the root of everything that has references — keep it dependency-light. TFM changes must respect this graph: a `net8.0` project cannot reference a `net10.0` one, so bump dependents together with their dependencies.

## Quirks

- `Nullable` is inconsistent: `enable` in `Crosscutting.Application`, `Crosscutting.Domain`, `Crosscutting.Notifications.Abstractions`; `disable` everywhere else. Match the project you are editing; do not normalize repo-wide.
- `Crosscutting.Application.csproj` excludes `Extensions\**` from compilation — files placed in `Crosscutting.Base/Extensions/` are silently never built.
- Application code must dispatch through `ICommandBus`, `IQueryBus`, and `IEventBus` from `Crosscutting.Application.Messaging`. Direct dispatch via `IMediator` or `IPublisher` belongs only in `Crosscutting.Base/Messaging/MediatR/`. While MediatR remains the internal engine, concrete commands and queries must also implement `IRequest<TResult>`, and events must also implement `INotification`, as shown in the README.
- The buses propagate cancellation tokens to handlers and pipeline behaviors. `ValidationPipelineBehavior` throws `CustomValidationException`; it does not translate arbitrary handler exceptions. Event collections are published sequentially, not transactionally.
- Removing or replacing MediatR is a product-level implementation decision: keep `ICommandBus/IQueryBus/IEventBus` as the application-facing API, replace adapters in `Crosscutting.Base/Messaging/MediatR/`, and migrate concrete MediatR contracts/handlers together. Do not leak `IMediator` or `IPublisher` into application call sites.
- NuGet packages are prefixed `PackageId = ang-$(AssemblyName)` (→ `ang-Crosscutting.Common`, …), set in Api, Application, Cache, Common, Persistence, Persistence.Abstractions — exactly the projects CI publishes. Those projects embed the root `..\LICENSE` and `..\README.md`, so do not move or rename them.
- `Crosscutting.Api` is `Microsoft.NET.Sdk` (not Web) but uses ASP.NET Core types via an **explicit** `<FrameworkReference Include="Microsoft.AspNetCore.App" />` — keep it, it is not redundant.
- This directory is a real git clone of `https://github.com/anavgil/Crosscutting.git` (it was previously a copy without `.git`/`.gitignore`/`.github`). Work on a branch; `bin/`/`obj/` are gitignored — never edit generated files there.
