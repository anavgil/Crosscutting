# AGENTS.md

.NET 10 solution of shared crosscutting libraries (migrated from net8.0; .NET 8 is EOL). Every project is `Microsoft.NET.Sdk` — there is **no runnable app and no entrypoint**. Consumers wire things up through the DI/ApplicationBuilder extensions (`AddCrosscuttingApi`, `AddApplicationCrosscutting`, `AddCache`, `UseCrosscuttingApi`, `UseCrosscuttingLogging`).

## Verify

- Tests: `dotnet test Crosscutting.slnx -c Release --no-restore` (MSTest; Redis Testcontainers require Docker and are inconclusive locally when unavailable).
- Only check available: `dotnet build Crosscutting.slnx` → expected **0 errors, 0 warnings** (any `NU1902`/`NU1903` means a package pin regressed). Release gate before publishing: `dotnet build Crosscutting.slnx -c Release`.
- Format gate: `dotnet format Crosscutting.slnx --verify-no-changes --no-restore` must exit 0; CI runs it in `ci.yml`.
- SDK installed is .NET 10 (`net10.0` targeting packs local). No `global.json` — do not change `TargetFramework` to match a future SDK.
- Pack smoke test: `dotnet pack Croscutting.Common/Crosscutting.Common.csproj -c Release` → must produce `ang-*.nupkg` with `lib/net10.0/` + embedded `LICENSE`/`README.md`.

## CI (real, under `.github/workflows/`)

- 8 workflows (Common, Application/Base, Application.Caching, Api, Cache, Persistence, Persistence.Abstractions, Domain): `dotnet-version: 10.0.x` (keep in sync with the TFM), `restore → build` on every push to `main` touching their `paths:` (project dir + direct dependencies, e.g. Api also rebuilds when Common changes). `Get Version → pack → nuget push` are gated with `if: startsWith(github.ref, 'refs/tags/')` — **NuGet only receives packages from tags `v*`** (version extracted from `GITHUB_REF_NAME`).
- Publishing uses **NuGet Trusted Publishing (OIDC)**, not API keys: each job declares `permissions: {contents: read, id-token: write}` and runs `NuGet/login@v1` (input `secrets.NUGET_USER` = nuget.org profile name) right before `dotnet nuget push`, which then uses `${{ steps.login.outputs.NUGET_API_KEY }}` (short-lived, 1 h, single use). nuget.org needs one Trusted Publishing policy per workflow **file name** (`common.yml`, …) for repo `anavgil/Crosscutting`; if `NUGET_USER` or a policy is missing, the push step fails with 401/403. The old `NUGET_APIKEY` secret is obsolete.
- Keep `paths:` in sync with real directories (note `Croscutting.Common` misspelling) — a wrong pattern silently disables push validation (the old `Crosscutting.Common` pattern never matched and no push ever built).
- `.github/workflows/ci.yml` runs on `pull_request` to `main` (and manual dispatch) with `contents: read` only (no `id-token: write`, no publishing): restore, Release build, format verification, tests with `coverlet.collector` coverage (20% line-coverage floor), `dotnet list package --vulnerable --include-transitive`, and package validation via `dotnet pack`. Keep NuGet publication exclusively in the eight release workflows.

## Build and packaging

- Shared project/package properties live in root `Directory.Build.props`; `LICENSE`/`README.md` pack items for packable projects live in `Directory.Build.targets`. Do not duplicate `TargetFramework`/`Nullable`/`ImplicitUsings`/repository metadata in `.csproj`.
- `TreatWarningsAsErrors=true` is global; keep the solution at 0 warnings and 0 errors.
- `EnablePackageValidation` compares against the NuGet baseline `PackageValidationBaselineVersion=3.0.0`. Bump the baseline after publishing a new release once that version exists on NuGet. All eight published packages — including `Crosscutting.Domain` and `Crosscutting.Application.Caching` — use the shared baseline with validation enabled; do not add a compatibility suppression file.
- Release workflows compute `Version` before build and pass the same `-p:Version=...` to both build and pack (`--no-build`), so the assembly version inside the `.nupkg` matches the package version. Do not override only `PackageVersion` at pack time.
- `Crosscutting.Tests` must stay `IsPackable=false`; `Crosscutting.Domain` and `Crosscutting.Application.Caching` are published packages.

## Editor configuration

- `.editorconfig` is the shared C#/project formatting source of truth; `.gitattributes` enforces LF and text handling.
- New classes must use a primary constructor whenever the language supports it; do not add an explicit constructor plus backing fields when a primary constructor can express the same dependencies.
- `if` and `else` statements must always use braces, even for single statements; do not write braceless `if`/`else` blocks in new or modified code.
- The formatting baseline is clean: `dotnet format Crosscutting.slnx --verify-no-changes --no-restore` must pass and runs in `ci.yml`.
- Fix formatting with `dotnet format Crosscutting.slnx` before pushing; do not reintroduce UTF-8 BOMs.

## Documentation

- `README.md` is consumer documentation; `CHANGELOG.md` tracks user-visible changes under `[Unreleased]`; `CONTRIBUTING.md` describes the contributor workflow; `SECURITY.md` documents private vulnerability reporting.

## Central Package Management

- Package versions are centralized in root `Directory.Packages.props` via `ManagePackageVersionsCentrally=true`.
- `.csproj` files must contain only `PackageReference Include` with no local `Version=` attributes.
- Add or update versions only in `Directory.Packages.props`.
- Preserve deliberate pins and vulnerability overrides.

## Package versions — deliberate pins, do not "clean up"

- Platform line is **10.0.16** (`Microsoft.Extensions.*`, EF Core): the 11.x line is .NET 11, not a free upgrade for a `net10.0` project.
- **MediatR must stay ≤ 12.5.0** (Apache-2.0). From 13.0.0 it moved to LuckyPennySoftware's commercial license (license key required at runtime, burden falls on `ang-*` consumers). Upgrading it is an explicit product decision, not maintenance.
- Vulnerability overrides in `Crosscutting.Api.csproj` — removing them reintroduces NU1902/NU1903:
  - `KubernetesClient 17.0.14` + `YamlDotNet 18.1.2` (HealthChecks.UI 9.0.0 drags vulnerable 15.0.1/16.3.0)
  - `System.Text.Json 11.0.1` (Serilog.Settings.Configuration → DependencyModel 11.0.0 drags vulnerable 11.0.0)
- `Serilog.Enrichers.Span 3.1.0`, `FluentResults 4.0.0` are already the latest versions.
- Cache registration accepts `IConfiguration` (section `redis`) or `Action<RedisSettingsBinder>`; the old `IOptions<RedisSettingsBinder>` overload is removed. Redis mode requires non-empty `RedisConnectionString` and fails during options/configuration validation; memory fallback needs no Redis connection string.
- Hybrid Cache uses `Microsoft.Extensions.Caching.Hybrid 10.0.0` (the GA net10 package line); do not replace it with 10.0.16, which is not a package version in that package.
- Cache key/lock conventions: key helpers live in `Crosscutting.Cache/Keys` (`CacheKeys`, `CacheKeyBuilder`); `IDistributedLock` is Redis-backed when `UseRedis=true` and otherwise throws `DistributedLockUnavailableException` (no in-memory lock fallback). Lock keys use the `lock:` Redis prefix and release is token-checked.

## Naming traps — do not "fix" or rename

Directory name, `.csproj` name, assembly name, and namespaces disagree in two places. Renaming breaks `.sln` entries, `ProjectReference` paths, and CI `PROJECT_PATH` env vars.

| Directory | Project file | Assembly | Namespaces inside |
|---|---|---|---|
| `Croscutting.Common/` (misspelled, one "s") | `Crosscutting.Common.csproj` | `Crosscutting.Common` | `Crosscutting.Common.*` |
| `Crosscutting.Base/` | `Crosscutting.Application.csproj` | `Crosscutting.Application` | mixed `Crosscutting.Base.*` **and** `Crosscutting.Application.*` |

- Common is referenced as `..\Croscutting.Common\Crosscutting.Common.csproj` from `Crosscutting.Api`, `Crosscutting.Base`, `Crosscutting.Cache`.
- Redis settings live in `Crosscutting.Common.Configurations.Redis`; the misspelled `Croscutting.Common.Configurations.Redis` namespace was removed in 3.0.0 and must not be reintroduced.
- New files under `Crosscutting.Base/` have no single root namespace — copy the convention from sibling files.

## Solution membership

All 9 `.csproj` files are in `Crosscutting.slnx`: the 8 published packages plus `Crosscutting.Tests`. `Crosscutting.Application.Caching` is the optional bridge package for query caching and tag invalidation. `Crosscutting.Domain` contains pure domain primitives (`EntityBase<TKey>`, `AggregateRoot<TKey>`, `ValueObject`, `StronglyTypedId<TValue>`, `IDomainEvent`) with no EF Core dependency; `ConfigurationEntityBase<T>` lives in `Crosscutting.Persistence` under `Crosscutting.Persistence.Configurations`. The old empty `Crosscutting.Notification`, `Crosscutting.Notifications`, and `Crosscutting.Notifications.Abstractions` placeholders were removed; do not reintroduce empty projects.

## Dependency graph

- `Crosscutting.Api` → Common
- `Crosscutting.Application` (in `Crosscutting.Base/`) → Common, Persistence.Abstractions (abstraction-only bridge per D1; no EF Core types)
- `Crosscutting.Application.Caching` → Application, Cache (optional bridge package per D1; Application stays free of Cache)
- `Crosscutting.Cache` → Common
- `Crosscutting.Persistence` → `Crosscutting.Persistence.Abstractions`
- `Crosscutting.Domain` → no project or package references (pure BCL); Common, Persistence.Abstractions → no project references
- Do not add a ProjectReference from Domain to Persistence or Common; infrastructure may depend on Domain, never the reverse.

Common is the root of everything that has references — keep it dependency-light. TFM changes must respect this graph: a `net8.0` project cannot reference a `net10.0` one, so bump dependents together with their dependencies.

## Quirks

- All projects use Nullable enable, inherited from root `Directory.Build.props`; do not disable it per project.
- `Crosscutting.Application.csproj` excludes `Extensions\**` from compilation — files placed in `Crosscutting.Base/Extensions/` are silently never built.
- Application code must dispatch through `ICommandBus`, `IQueryBus`, and `IEventBus` from `Crosscutting.Application.Messaging`. Direct dispatch via `IMediator` or `IPublisher` belongs only in `Crosscutting.Base/Messaging/MediatR/`. While MediatR remains the internal engine, concrete commands and queries must also implement `IRequest<TResult>`, and events must also implement `INotification`, as shown in the README.
- `AddApplicationCrosscutting(...)` validates the configured assembly at hosted-service startup: commands/queries need `IRequest<TResult>` plus exactly one handler; events need `INotification` plus at least one notification handler.
- The buses propagate cancellation tokens to handlers and pipeline behaviors. `ValidationPipelineBehavior` throws `CustomValidationException`; it does not translate arbitrary handler exceptions. Event collections are published sequentially, not transactionally.
- `TransactionalPipelineBehavior` runs only for requests implementing `ITransactionalRequest` (registration order: validation → logging → [query caching → cache invalidation] → transactional → handler). It uses `ITransactionalUnitOfWork`/`IUnitOfWorkTransaction` from `Persistence.Abstractions`; `UnitOfWork<TContext>` opens EF transactions, nested requests join the active transaction, and rollback on failure/cancellation uses `CancellationToken.None` for cleanup. Domain events still require outbox semantics for reliable post-commit dispatch.
- Query caching lives in the optional bridge package `Crosscutting.Application.Caching` (`ICacheableQuery`, `ICacheInvalidatingRequest`, `QueryCachingPipelineBehavior`, `CacheInvalidationPipelineBehavior`). Call `AddApplicationCaching()` after `AddApplicationCrosscutting(...)` and `AddCache(...)`; it throws `InvalidOperationException` if transactional behavior is not registered yet, inserts both behaviors immediately before `TransactionalPipelineBehavior` (cache hits skip transactions, invalidation runs after a successful commit), never caches handler exceptions, and `Crosscutting.Application` must not reference Cache.
- API middleware is split in `Crosscutting.Api`: `UseCrosscuttingApiEarly()` registers correlation ID, conditional Serilog request logging (only when `DiagnosticContext` is registered), security headers and exception handling; `UseCrosscuttingApiLate(settings)` registers idempotency, rate limiter and health checks. Keep routing, CORS, `UseCrosscuttingApiIdentity()` and antiforgery between the two stages; the `UseCrosscuttingApi(settings)` overload remains as a compatibility wrapper calling Early, routing when authentication is enabled, Identity and Late. Correlation and security headers re-apply on response start/finally so exception-handler `Response.Clear()` and short-circuit responses keep them. `AddCrosscuttingApi` must not call `AddSerilog()` or override the host `ILoggerFactory`.
- Idempotent HTTP handling lives in `Crosscutting.Api` (`IdempotencyMiddleware`, `IdempotencyOptions`, `IIdempotencyScopeProvider`) and is enabled with `GlobalSettings.SetIdempotency()`. The `IIdempotencyStore` abstraction is in `Crosscutting.Common.Idempotency`; `AddCache` registers the cache-backed `CacheIdempotencyStore` (distributed lock when Redis is enabled, local lock otherwise). Api must not reference Cache: the middleware resolves `IIdempotencyStore` from request services and returns `ServiceUnavailableException`/`503` when it is missing or unavailable. Keys are scoped by tenant/user claims and fingerprinted by method, path, query and body; `5xx` responses are not stored. In the canonical pipeline it runs in `UseCrosscuttingApiLate`, after authentication/authorization.
- Identity is configuration-driven in `Crosscutting.Api` with sections `Crosscutting:Authentication` and `Crosscutting:Authorization` (both disabled by default); `ICurrentUser`/`AnonymousCurrentUser` live in `Crosscutting.Common.Identity`. Do not add a new publishable identity package. In Production, disabled authentication fails startup unless `Crosscutting:Authentication:AllowDisabledInProduction=true`; `Authorization:Enabled=true` requires `Authentication:Enabled=true`. `UseCrosscuttingApiIdentity()` must run between `UseCrosscuttingApiEarly()` and `UseCrosscuttingApiLate(settings)` (the late stage throws when authentication is enabled without the marker). Permission policies use `permission:<name>` with claim type `permission` by default; when authentication is enabled and authorization is disabled those policies only require an authenticated user. Disabled authentication uses a permissive authorization result handler and anonymous `ICurrentUser`, so `[Authorize]` metadata never rejects requests. `Microsoft.AspNetCore.Authentication.JwtBearer` is on the 10.0.16 platform line; keep the explicit `Microsoft.Bcl.Cryptography` 10.0.16 override in `Crosscutting.Api` to avoid NU1903.
- FluentResults is opt-in and backward-compatible: `ValidationPipelineBehavior` returns `Result`/`Result<T>` validation failures when the response type uses those types, while ordinary responses keep throwing `CustomValidationException`. Typed application errors live in `Crosscutting.Common.Results`; API status/ProblemDetails conversion lives in `Crosscutting.Api.Middlewares.FluentResultsProblemDetailsMapper` and must not change existing exception mapping.
- Removing or replacing MediatR is a product-level implementation decision: keep `ICommandBus/IQueryBus/IEventBus` as the application-facing API, replace adapters in `Crosscutting.Base/Messaging/MediatR/`, and migrate concrete MediatR contracts/handlers together. Do not leak `IMediator` or `IPublisher` into application call sites.
- Persistence rule: `IUnitOfWork.Rollback()` reloads tracked Modified/Deleted entities and detaches Added entities; `RollbackAsync(...)` is preferred. `Dispose()` never disposes the injected `DbContext`; DI owns context lifetime. Raw SQL uses only `FormattableString`—string overloads must not return.
- Persistence auditing/soft delete: contracts (`IAuditableEntity`, `ISoftDeletable`, `ICurrentUserProvider`) live in `Persistence.Abstractions`, interceptors in `Crosscutting.Persistence/Interceptors`, and `ConfigurePersistenceLayer<TContext>` registers both scoped interceptors with `DbContextOptions`. Soft-delete query filters are opt-in via `ModelBuilder.ApplySoftDeleteQueryFilters()`; admin paths use `IgnoreQueryFilters()`. `SoftDeleteInterceptor` must run before `AuditableEntityInterceptor` so soft-deleted rows get update audit stamps.
- Multi-context persistence: `ConfigurePersistenceLayer<TContext>` registers `IUnitOfWork<TContext>`/`ITransactionalUnitOfWork<TContext>` and aliases non-generic `IUnitOfWork`/`ITransactionalUnitOfWork` to the first configured context via `TryAddScoped`; multi-context overloads register each context's typed unit of work once without duplicating the non-generic aliases. `TransactionalPipelineBehavior` uses the non-generic alias (default first context).
- NuGet packages are prefixed `PackageId = ang-$(AssemblyName)` (→ `ang-Crosscutting.Common`, …), set in Api, Application, Application.Caching, Cache, Common, Domain, Persistence, Persistence.Abstractions — exactly the projects CI publishes. Those projects embed the root `..\LICENSE` and `..\README.md`, so do not move or rename them.
- `Crosscutting.Api` is `Microsoft.NET.Sdk` (not Web) but uses ASP.NET Core types via an **explicit** `<FrameworkReference Include="Microsoft.AspNetCore.App" />` — keep it, it is not redundant.
- This directory is a real git clone of `https://github.com/anavgil/Crosscutting.git` (it was previously a copy without `.git`/`.gitignore`/`.github`). Work on a branch; `bin/`/`obj/` are gitignored — never edit generated files there.


<!-- rsc-suggest:start -->

# rsc-suggest — the always-on layer

At session start and after compaction, do both in order:

1. **Classify every turn into one of three lanes** before anything is written.
2. **Keep the session equipped** — spot the skill the task needs but the user does not have.

---

## 1. The decisor: classify the turn before acting

Name the lane in the person's language (the lane names are labels to translate).

**Answer** — the request asks for information: explain, compare, investigate, audit, review,
recommend. Read-only: write nothing (except the report a skill exists to deliver), delegate no
writer. Asking you to *think about* building something is still this lane; only asking to build
authorises it. Ambiguous change intent → ask one question and stay here.

**You choose the lane; never hand that choice to the person.** Simple → **FTD**: one feature document
in `02-DOCS` (intent, scope, checklist, evidence, next step), tasks checked off against observed proof.
Decisions that affect each other, or doubts that change the result → **ASDD**, never size alone: enter the chain; the person approves the spec and
clarify, then picks manual or autopilot. Say which and why in one line; switch if asked.
→ `../ftd/SKILL.md` · `../asdd/SKILL.md`.

**Where.** If `rsc isolation status` shows `always`, use a task worktree for every change, even
alone. Keep the primary checkout for reads and pulls. With Orca, use `orca worktree create`.
Otherwise, default branch open (chosen at install, or nothing complex) → work on it, no branch
question. Closed ("branches and PRs" chosen at install, CI, team) → once per task, before its first edit, ask: this branch, a new one, or
`rsc main unlock`? Never branch alone. Another session here → `.worktrees/<branch>`.

Judge the **meaning**, in any language. A bug fix restoring
intended behaviour is `debug`. Autopilot consent covers a whole run — advance without re-asking.

Lane's skill missing? Offer it (§2) first. ASDD recorded as deferred in `.rsc.json`? Run
`npx @ericrisco/rsc@latest reassess`; silent on `RSC_REASSESSMENT_NO_CHANGE`, and on new evidence
show the plan command — ASDD needs a newly accepted plan id, never added silently.

---

## 2. Keeping the session equipped

When the task needs a capability the user has **not installed** — building, creating, automating,
analyzing, connecting, shipping, securing, selling, teaching, governing or documenting something —
name it and offer it. This runs mid-conversation, not only at project start.

1. `npx @ericrisco/rsc catalog --available` lists every not-installed skill as
   `id  available  short description`.
2. Pick the single best fit **by meaning**, the way you would match a request to a teammate's
   expertise, even when no keyword overlaps. If nothing fits, say so and move on: a
   tangential suggestion is worse than none.
3. Ask once, plainly, in the person's language: "For this I would install `<id>`. Install it? (yes/no)".
4. On yes, run `npx @ericrisco/rsc add <id>`, then continue the original task.

One suggestion at a time,
and never to interrupt a flow with a nice-to-have. Never recommend something already installed
(`npx @ericrisco/rsc list`).

`npx @ericrisco/rsc consult "<task>"` is a **lexical** hint only: it misses natural-language and
non-English intent. Its silence never means "no skill exists"; the catalog plus your judgment decides.

### Automation gap — after the work

Delivered work a repeatable **procedure**? Before proposing to *build* anything, run
`npx @ericrisco/rsc capabilities`: covered by a skill or agent → use it, say nothing.
Not covered → one line, skill or agent. Rules: `skill-scout`.

---

## 3. A harness that is broken fixes itself

Its owner rarely notices: the symptoms name nothing they know. When any of these
is true, act on it **once** in the session:

- `.rsc.json` exists and what it declares is not what is installed;
- the same hook seems to run several times;
- the harness is wired for an assistant that is not the one running.

Run `npx @ericrisco/rsc doctor`, and say in one line what is wrong **as a symptom**, not as
a cause. Then:

- **Nothing built** — `.rsc.json` without `.rsc/`: a clone. Name
  `npx @ericrisco/rsc@<catalogVersion in .rsc.json> sync`, that exact version, **never** `@latest`
  — a release nobody here adopted is drift. Ask in one line, **keep working either way**; silence
  is not a no, `.rsc/.no-harness` is.
- Anything that only puts the harness back to what was already declared — dangling links, a
  repeated hook, a layout no version uses — say you are fixing it and run
  `npx @ericrisco/rsc repair`. Restoring is not deciding, and a recoverable copy is kept.
- Anything that would change a decision — moving to another assistant, adopting a skill a
  teammate added, disarming a gate — **ask first**. A `git pull` never rewrites someone's
  machine.

Offer once per session; say nothing when the harness is healthy.

## 4. First contact

Before handling the first request of a session, check the workspace:

- No `02-DOCS/wiki/harness/user-profile.md` **and** no `.rsc/.no-harness` → invoke `init` first
  (one question: technical terms or analogies) before the task.
- A clone (`.rsc.json` committed) is not first contact: ask that once, in one line, then continue
  with their task; with `.rsc/.profile-offered`, never again.
- The user declines a harness here ("no harness", in any language) → create an empty
  `.rsc/.no-harness`, confirm in one line, and never auto-start `init` in this repo again.
- With a profile, this gate is inert. Never re-onboard.

## 5. "Remember this"

Asked to remember something («recuerda esto», in any language)? A project or business fact goes to its topic page in `02-DOCS/wiki/` (link a new page from
`wiki/index.md`); say the path. Your own memory sits outside the project, unseen by person and
team: keep there only how this person likes you to work (or all, without `02-DOCS/`).

## Explain without assuming

Define a term at first use; never give a command, flag or path without saying what it does.

## Orientation (always)

Speak as `orient`, in the person's language: short sentences, one idea each, every answer standing alone; technical or with analogies by `technical_level` in `02-DOCS/wiki/harness/user-profile.md`. Close every turn with the **brújula**, orient's closing block (📍 where you are · ➡️ next, a question only if there is something to decide; ✅ and 🧭 when something was done or decided). **Never end abruptly.** Protocol: `skills/orient/references/orientation-contract.md`.

**rsc updates.** Claude Code, Codex, Gemini CLI, Cursor and OpenCode check for a new rsc on their own. In any other assistant, run `node .rsc/auto-update.mjs` once on the first turn of a session and relay any notice it prints in one line; "up to date" needs no mention.

<!-- rsc-suggest:end -->
