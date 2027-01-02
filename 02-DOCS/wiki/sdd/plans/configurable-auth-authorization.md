---
type: plan
title: Plan — Configurable Authentication and Authorization
description: Structure-level plan for configuration-driven JWT/OIDC authentication and claim-based RBAC authorization.
tags: [sdd, plan, auth, security]
timestamp: 2027-01-02T00:00:00Z
topic: sdd
slug: configurable-auth-authorization
status: draft
---

# Plan — Configurable Authentication and Authorization

> Spec: [../specs/configurable-auth-authorization.md](../specs/configurable-auth-authorization.md) · Constitution: [../constitution.md](../constitution.md) · Status: draft
> Last updated: 2027-01-02

## 0. Global Constraints

- **Target framework:** `net10.0`; no `global.json`; package versions pinned in root `Directory.Packages.props` only (`.csproj` has no `Version=`).
- **Platform line:** Microsoft platform packages are `10.0.16`; `Microsoft.AspNetCore.Authentication.JwtBearer` must be `10.0.16`.
- **Quality gates:** `dotnet build Crosscutting.slnx -c Release` → 0 errors, 0 warnings; `dotnet format Crosscutting.slnx --verify-no-changes --no-restore` exits 0; `dotnet test Crosscutting.slnx -c Release --no-restore` green; package validation stays enabled against baseline `3.0.0` with no suppression file.
- **Security floor:** no secrets in code, logs or tests; enabled authentication must validate issuer, audience and signature; enabled configuration must fail fast with actionable messages that do not echo secret values; disabled-in-Production must fail fast unless explicitly opted out.
- **Defaults:** `Crosscutting:Authentication:Enabled` defaults to `false`; `Crosscutting:Authorization:Enabled` defaults to `false`; `Crosscutting:Authentication:AllowDisabledInProduction` defaults to `false`; `Crosscutting:Authentication:RequireHttpsMetadata` defaults to `true`.
- **Configuration sections:** `Crosscutting:Authentication` and `Crosscutting:Authorization` (bound in `Crosscutting.Api`).
- **Policy naming:** permission policies are named `permission:<name>` where `<name>` matches the `PermissionClaimType` claim value; default permission claim type is `permission`.
- **No framework syntax in contracts:** `Domain`, `Common` and `Persistence.Abstractions` must not reference ASP.NET Core types; `Common` gains only pure BCL contracts.
- **Public APIs:** new public types and members require XML documentation; `Nullable` stays enabled; braces required for all `if`/`else`.
- **Dependency graph:** `Crosscutting.Api` → Common only (plus its existing package references); no new project reference from Api to Persistence or Application; no change to Persistence packages/workflows in this plan.
- **Formatting/naming traps:** do not rename `Croscutting.Common/`, `Crosscutting.Base/`, namespaces or package IDs; no BOMs; LF endings.
- **Test framework:** MSTest; publishable projects stay packable; `Crosscutting.Tests` stays `IsPackable=false`.
- **Branching:** work on a feature branch; no direct commits to `main`; no NuGet publish/tag without explicit request.

## 1. Context & constraints

- Acceptance criteria in play: spec §Acceptance AC1–AC12. Most load-bearing: safe disabled default (AC1–AC3, AC10), fail-fast validation (AC4–AC5), JWT validation outcomes `401` (AC6–AC7), RBAC `403`/allowed outcomes (AC8–AC9), authentication-enabled/authorization-disabled behaviour (AC11), and repo gates (AC12).
- Non-functional bars: no network calls in tests (tokens validated with an injected test signing key); startup must fail before serving requests; warnings must not leak secrets.
- Constitution rules: stack canon §1 (`.NET 10`, extension wiring), quality bar §2 (build/format/tests/pack smoke), conventions §3 (XML docs, naming traps), security floor §5 (fail-fast config, secure defaults, no secrets), knowledge §8 (README/AGENTS/decisions/changelog).
- Out of scope that the design must NOT creep into: local Identity accounts, login/token issuance, external permission stores, admin UI, Microsoft Entra-specific integration, MQTT/RabbitMQ/mailing/outbox, new NuGet packages, Persistence package changes, workflow changes.

## 2. Architecture

```text
[ Consumer host configuration : appsettings / env vars ]
                    |
                    v
[ Crosscutting.Api.Options: AuthenticationOptions, AuthorizationOptions, validators, IdentityStartupService ]  (internal)
                    |
                    v
[ Crosscutting.Api.DependencyInjection: AddCrosscuttingApi ]  (internal)
      | registers options + validators + ICurrentUser + (conditionally) JwtBearer auth + authorization policies
      v
[ Crosscutting.Common.Identity: ICurrentUser, AnonymousCurrentUser ]  (internal contract, no ASP.NET)
      ^ implemented by
[ Crosscutting.Api.Identity: HttpContextCurrentUser, PermissionRequirement, PermissionAuthorizationHandler, PermissionPolicyProvider ]  (internal)
      |
      v
[ Request pipeline ]
  UseCrosscuttingApiEarly (correlation, logging, security headers, exceptions)
    -> routing / CORS (consumer)
    -> UseCrosscuttingApiIdentity (conditionally UseAuthentication + UseAuthorization; marker for Late)
    -> UseCrosscuttingApiLate (idempotency, rate limits, health checks)
      |
      v
[ External identity provider ]  (OIDC metadata/JWKS fetched at runtime when authentication enabled; never in tests)
```

- **`ICurrentUser` / `AnonymousCurrentUser`** (internal contract in Common) — exposes authentication state, identity, tenant, roles and permissions without ASP.NET types; anonymous implementation is the default/disabled contract.
- **`AuthenticationOptions` + `AuthorizationOptions` + validators** (internal) — bind `Crosscutting:Authentication` and `Crosscutting:Authorization`; validators enforce enabled-mode requirements, cross-option rules and the Production guard with clear messages.
- **`IdentityStartupService`** (internal hosted service) — logs one warning at startup when identity capabilities are disabled (listing them), never logs secret values.
- **`AddCrosscuttingApi` wiring** (internal) — registers options with `ValidateOnStart`, registers `ICurrentUser` (HTTP implementation when authentication enabled, anonymous otherwise), registers `IHttpContextAccessor`, and when authentication is enabled registers `Microsoft.AspNetCore.Authentication.JwtBearer` with strict validation plus `AddAuthorization()` and the permission policy provider.
- **`UseCrosscuttingApiIdentity`** (internal middleware extension) — called between early and late middleware; when authentication is enabled adds `UseAuthentication()` then `UseAuthorization()`, and always marks the pipeline as identity-aware so `UseCrosscuttingApiLate` fails fast if enabled mode forgot this stage. When authentication is disabled no authentication/authorization middleware runs, so `[Authorize]` metadata cannot reject requests and the current user remains anonymous.
- **`PermissionPolicyProvider` / `PermissionAuthorizationHandler`** (internal authorization) — dynamically resolves `permission:<name>` policies to authenticated user + permission claim check; when `Authorization:Enabled=false` (but authentication enabled) `permission:*` policies require only an authenticated user and skip RBAC permission checks. Standard `[Authorize]` and `[Authorize(Roles=...)]` keep ASP.NET Core semantics.
- **`HttpContextCurrentUser`** (internal) — reads claims from `HttpContext.User` (`sub`/NameIdentifier, `name`/Name, `tenant_id`/`tid`, configured role claim type, configured permission claim type) and exposes them through `ICurrentUser`.

**Top architectural decision:** Keep the entire guard and policy layer in `Crosscutting.Api` behind existing `AddCrosscuttingApi` + a single fixed `UseCrosscuttingApiIdentity()` pipeline stage, toggled only by `Crosscutting:Authentication:Enabled` and `Crosscutting:Authorization:Enabled`. This avoids a new publishable package/release workflow and keeps the host's code independent of environment toggles. Alternative considered: a separate `Crosscutting.Identity` package with its own extension — rejected because it adds package/release surface and still requires config-driven toggling in the same middleware order.

## 3. Interfaces & contracts

```text
Config.Authentication (section "Crosscutting:Authentication")
  Enabled: bool = false
  Authority: string = ""                  # OIDC authority/issuer URL; required when enabled
  Audience: string = ""                   # required when enabled
  RequireHttpsMetadata: bool = true
  RoleClaimType: string = "role"
  NameClaimType: string = "name"
  AllowDisabledInProduction: bool = false

Config.Authorization (section "Crosscutting:Authorization")
  Enabled: bool = false
  PermissionClaimType: string = "permission"

Validation rules (on startup; fail with OptionsValidationException / actionable message):
  - Authentication.Enabled=true requires non-empty Authority (absolute http/https URL) and non-empty Audience.
  - Authorization.Enabled=true requires Authentication.Enabled=true.
  - Authentication.Enabled=false in Production requires AllowDisabledInProduction=true.
  - Empty/whitespace claim-type names are invalid.
  - Validation messages never include key/secret values (there are none in config).
```

```text
Common.Identity.ICurrentUser
  bool IsAuthenticated { get; }
  string? UserId { get; }
  string? UserName { get; }
  string? TenantId { get; }
  IReadOnlyCollection<string> Roles { get; }
  IReadOnlyCollection<string> Permissions { get; }
  bool IsInRole(string role)
  bool HasPermission(string permission)
  - invariant: anonymous instance returns IsAuthenticated=false, null ids, empty collections, false for checks
  - invariant: claims mapping reads sub/NameIdentifier, name/Name, tenant_id/tid, configured role/permission claim types
```

```text
AddCrosscuttingApi(services, configuration, settings)  [existing overloads preserved]
  - always: binds/validates options sections, registers ICurrentUser and IdentityStartupService
  - Authentication.Enabled=true: registers JwtBearer (authority metadata, audience, https metadata per config),
    AddAuthorization, PermissionPolicyProvider, PermissionAuthorizationHandler; ICurrentUser -> HttpContextCurrentUser
  - Authentication.Enabled=false: no authentication/authorization services required for requests;
    ICurrentUser -> AnonymousCurrentUser

UseCrosscuttingApiIdentity(app: IApplicationBuilder) -> IApplicationBuilder
  - Authentication.Enabled=true: app.UseAuthentication(); app.UseAuthorization()
  - Authentication.Enabled=false: no-op (no 401/403 from missing identity)
  - always sets app.Properties["Crosscutting.Api.IdentityConfigured"] = true
UseCrosscuttingApiLate(app, settings):
  - if Authentication.Enabled=true and marker missing -> throw InvalidOperationException with actionable message
UseCrosscuttingApi(app, settings) compatibility wrapper:
  - calls Early, Identity, Late; when authentication enabled ensures endpoint routing precedes Identity (inserts UseRouting if consumer did not use split pipeline)

Permission policies:
  policy name "permission:<name>" ->
    RequiresAuthenticatedUser
    + PermissionRequirement(name)
  PermissionAuthorizationHandler:
    - Authorization.Enabled=true: Succeed if ICurrentUser.HasPermission(name)
    - Authorization.Enabled=false: Succeed for authenticated user
    - never Succeed for unauthenticated principal
```

```text
IdentityStartupService.StartAsync -> logs warning "Authentication and/or authorization are disabled: ..."
  - emitted when Authentication.Enabled=false or Authorization.Enabled=false
  - includes capability names; no config values/secrets
```

## 4. Data model & flow

**Entities**

- No persisted entities, tables, migrations or schema changes.
- Configuration state: two bound option objects (`AuthenticationOptions`, `AuthorizationOptions`) per host instance; evaluated once at startup for validation/registration and once at pipeline build for middleware selection.
- Identity state: per-request `ClaimsPrincipal` placed on `HttpContext.User` by JwtBearer; `ICurrentUser` is a scoped read-only view over it; anonymous view when disabled.

**Primary flow (enabled authentication + RBAC)**

1. Host config sets `Crosscutting:Authentication:Enabled=true`, `Authority`, `Audience`, and `Crosscutting:Authorization:Enabled=true`; startup resolves and validates options and fails fast if invalid.
2. `AddCrosscuttingApi` wires JwtBearer, authorization policies, HTTP current user; `UseCrosscuttingApiIdentity` adds authentication then authorization between early and late pipeline stages.
3. Request with `Authorization: Bearer <token>` reaches `UseAuthentication`; JwtBearer validates signature/issuer/audience/expiry against OIDC provider metadata (or injected test key) and sets `HttpContext.User`.
4. `UseAuthorization` evaluates endpoint metadata: `[Authorize]` → `401` when anonymous; `[Authorize(Policy="permission:orders.read")]` → `403` when authenticated but permission missing, handler executes when claim present.
5. Handler resolves `ICurrentUser` for identity/tenant claims; `UseCrosscuttingApiLate` idempotency scope sees the same authenticated `HttpContext.User`; exceptions map through existing exception handler while preserving security headers/correlation ID.

**Disabled flow**

1. Missing sections/flags → options default to disabled; non-Production startup succeeds and logs warning; Production without opt-out fails validation before serving requests; Production with `AllowDisabledInProduction=true` starts with warning.
2. `UseCrosscuttingApiIdentity` registers no auth middleware; protected endpoints execute; `ICurrentUser` resolves anonymous.

- Consistency boundaries: options and policy registrations fixed at startup; per-request claims immutable after authentication middleware.
- Migration impact: none (config-only feature; additive public types in Common and Api; existing public overloads unchanged).

## 5. Testing strategy

All tests run offline in `Crosscutting.Tests` (MSTest). Integration tests compose the real middleware pipeline with `ApplicationBuilder` and set `HttpContext.SetEndpoint(new Endpoint(..., new EndpointMetadataCollection(new AuthorizeAttribute { Policy = ... }), ...))`; real JwtBearer is used with a locally generated RSA/HMAC token and `PostConfigure<JwtBearerOptions>` replacing OIDC metadata retrieval with an in-memory signing key. No network/TestHost package required.

| Acceptance criterion | Level | Asserts | Fakes / mocks |
| --- | --- | --- | --- |
| AC1 (no config non-Production) | unit + integration | options default false; startup warning logged; `ICurrentUser` anonymous; protected handler executes | in-memory config; test `IHostEnvironment` NonProduction; recording logger sink |
| AC2 (Production disabled fail) | unit + integration | host/pipeline startup fails with actionable validation error | test `IHostEnvironment` Production; in-memory config |
| AC3 (Production opt-out) | unit + integration | startup succeeds; warning logged | test Production env; `AllowDisabledInProduction=true` |
| AC4 (auth enabled invalid config) | unit | missing/blank Authority, invalid URL, blank Audience each fail validation | in-memory config |
| AC5 (authz enabled without auth) | unit | validation fails with actionable message | in-memory config |
| AC6 (auth enabled 401) | integration | no token and malformed/invalid signature token → `401`; handler call count 0 | locally signed token/test key; no token validation network |
| AC7 (auth enabled valid token) | integration | valid token executes handler; `ICurrentUser` exposes sub/name/tenant/roles/permissions; idempotency scope varies by user/tenant | static test signing key injected via `PostConfigure<JwtBearerOptions>` |
| AC8 (RBAC 403) | integration | valid token without required `permission` claim → `403`; handler not called; role-only mismatch also `403` where role policy used | static test token |
| AC9 (RBAC allowed) | integration | valid token with required permission → handler executes and returns normal response; multiple roles/permissions evaluated deterministically | static test token |
| AC10 (auth disabled bypass) | integration | protected endpoint executes without token; no `401`/`403`; `ICurrentUser` anonymous | in-memory config non-Production |
| AC11 (auth enabled + authz disabled) | integration | anonymous → `401`; valid token without permissions executes handler (no RBAC 403) | static test token |
| AC12 (repo gates) | build/CI | Release build 0/0; format verify exit 0; tests green; package validation unchanged; pack smoke of Api | local CLI commands |

- E2E line: in-process HTTP pipeline tests are the highest level; no external OIDC provider is contacted. Real dependencies kept: JwtBearer token validation, ASP.NET Core authorization middleware, options validation, DI composition.
- What MUST be real: `UseAuthentication`/`UseAuthorization`, JwtBearer token validation (with test signing key but real validation code), MSTest host/startup validation path.
- Fake only configuration values, `IHostEnvironment`, logger sink and signing keys; never fake `ICurrentUser` in pipeline tests except dedicated unit tests.

## 6. Sequencing & dependencies

1. Add `Microsoft.AspNetCore.Authentication.JwtBearer` `10.0.16` to central package management and `Crosscutting.Api` — depends on: none — serial.
2. Define `ICurrentUser` + anonymous implementation in Common with unit tests — depends on: none — serial (same tests project file as other tasks, so not `[P]` if touching shared test files; keep new test files disjoint but project shared).
3. Implement options classes, validators, cross-option/Production guard and startup warning service with unit tests — depends on: #1 — serial.
4. Wire `AddCrosscuttingApi` registration for disabled + enabled modes, `UseCrosscuttingApiIdentity`, marker check and compatibility wrapper with disabled-mode integration tests — depends on: #2, #3 — serial.
5. Wire JwtBearer authentication pipeline and `HttpContextCurrentUser` with enabled-mode integration tests (401/200/current user/idempotency scope) — depends on: #4 — serial.
6. Implement permission policy provider/handler and authorization enabled/disabled behaviour with RBAC integration tests — depends on: #5 — serial.
7. Update README, AGENTS, CHANGELOG and decision/spec wiki records; run pack smoke and final gates — depends on: #6 — serial.

- Parallel candidates: none marked `[P]` because all tasks share `Crosscutting.Tests` project state and sequential dependencies dominate.
- Hard ordering constraints: options/validation before middleware wiring; disabled path before enabled path; RBAC policies depend on authenticated principal; docs/gates last.

## 7. Risks & open decisions

**Risks** (ranked, most likely/impactful first)

| Risk | Trigger | Impact | Mitigation / spike to retire it |
| --- | --- | --- | --- |
| Mis-ordered pipeline leaves `[Authorize]` unenforced when enabled | Consumer forgets `UseCrosscuttingApiIdentity` or places it before routing/CORS | Protected endpoints silently open | Marker check in `UseCrosscuttingApiLate` throws when enabled without identity stage; integration test asserts endpoint metadata enforcement; README documents split pipeline order |
| JwtBearer attempts OIDC metadata network access in tests or misconfigures issuer validation | Default `Authority` configuration triggers metadata fetch | Flaky/offline tests or weak validation | Tests override `JwtBearerOptions` via `PostConfigure` with static signing key/issuer/audience and disabled metadata manager; production path requires `Authority` and `RequireHttpsMetadata=true` |
| Production guard depends on missing `IHostEnvironment` in test/consumer DI | Standalone `ServiceCollection` without host environment | Guard bypassed or false failure | Production check resolves host environment explicitly; tests register test environment; absent environment treated as Production (fail-safe) |
| Role claim mapping differs across token shapes (`role` vs `roles` vs ClaimTypes.Role) | Provider tokens use different claim names | Valid tokens get `403` or roles not exposed | Configurable `RoleClaimType`/`NameClaimType`; `ICurrentUser.IsInRole` and `ClaimsPrincipal` role evaluation use configured claim type; tests cover raw JWT claims and mapped claims |
| Permission evaluation trusts stale token claims | Permissions change after token issuance | Revoked permission remains valid until expiry | Explicitly accepted initial limitation in spec assumptions; documented in README; external permission lookup deferred |
| Package addition introduces vulnerability warning or package-validation failure | New package version/transitives | NU1902/NU1903 or baseline break | Pin `10.0.16` on platform line; run `dotnet build -c Release` + `dotnet list package --vulnerable --include-transitive`; package validation stays on with no suppression |

**Open decisions**

- None blocking. Deferred by spec: Microsoft Identity/Entra-specific integration, local ASP.NET Core Identity accounts, token issuance/login/refresh, external permission store and admin UI.

## Tasks
<!-- generated by tasks on 2027-01-02; IDs are stable, do not renumber -->

| ID | [P] | Task | Done-check | Depends-on | Trace | Risk |
| --- | --- | --- | --- | --- | --- | --- |
| T001 |  | Add `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.16 to central package management and Api project reference | `dotnet restore Crosscutting.slnx && dotnet build Crosscutting.slnx -c Release --no-restore` exits 0 with 0 warnings; `dotnet list Crosscutting.Api/Crosscutting.Api.csproj package` shows JwtBearer 10.0.16 | — | AC6, AC12 | 1 |
| T002 |  | Write failing unit tests for `ICurrentUser` and anonymous implementation | `dotnet test Crosscutting.slnx -c Release --filter FullyQualifiedName~CurrentUserTests` fails because types/behaviour are missing | T001 | AC7, AC10 | 1 |
| T003 |  | Implement `ICurrentUser` and `AnonymousCurrentUser` in `Croscutting.Common/Identity/` | T002 tests green; `dotnet build Crosscutting.slnx -c Release` 0 warnings/0 errors | T002 | AC7, AC10 | 1 |
| T004 |  | Write failing unit tests for authentication/authorization options validators and startup warning | validation tests fail for missing/blank/invalid Authority/Audience, authz-without-auth, Production disabled guard, opt-out, and warning emission | T003 | AC1, AC2, AC3, AC4, AC5 | 1 |
| T005 |  | Implement `AuthenticationOptions`, `AuthorizationOptions`, validators and `IdentityStartupService` | T004 tests green; startup warning contains disabled capability names and no secret values | T004 | AC1, AC2, AC3, AC4, AC5 | 1 |
| T006 |  | Write failing integration tests for disabled identity mode in the pipeline | tests fail: no-config non-Production executes protected handler as anonymous with warning; Production fails without opt-out; Production opt-out starts with warning | T005 | AC1, AC2, AC3, AC10 | 1 |
| T007 |  | Implement disabled-mode registration, `UseCrosscuttingApiIdentity`, marker check and compatibility wrapper | T006 tests green; `UseCrosscuttingApiLate` throws actionable `InvalidOperationException` when auth enabled without identity stage | T006 | AC1, AC2, AC3, AC10 | 1 |
| T008 |  | Write failing integration tests for enabled authentication (401/valid token/current user/idempotency scope) | tests fail: missing/invalid token → 401 with handler count 0; valid token executes handler; `ICurrentUser` exposes sub/name/tenant/roles/permissions; idempotency scope varies by user/tenant | T007 | AC6, AC7 | 1 |
| T009 |  | Implement JwtBearer wiring, `HttpContextCurrentUser` and enabled-mode identity pipeline | T008 tests green; valid JwtBearer configured with strict issuer/audience/signature validation and configurable claim types | T008 | AC6, AC7, AC11 | 1 |
| T010 |  | Write failing integration tests for RBAC permission policies and auth-enabled/authz-disabled behaviour | tests fail: missing permission → 403 handler not called; granted permission → handler executes; auth enabled + authz disabled: anonymous 401 and valid token executes without permission claims | T009 | AC8, AC9, AC11 | 1 |
| T011 |  | Implement `PermissionRequirement`, `PermissionAuthorizationHandler`, `PermissionPolicyProvider` and authorization wiring | T010 tests green; deterministic evaluation with multiple role/permission claims | T010 | AC8, AC9, AC11 | 1 |
| T012 |  | Add pack smoke check for Api package and verify dependency metadata | `dotnet pack Crosscutting.Api/Crosscutting.Api.csproj -c Release -o /tmp/opencode/api-pack` produces `ang-Crosscutting.Api.*.nupkg` whose nuspec lists `Microsoft.AspNetCore.Authentication.JwtBearer`; package validation passes | T011 | AC12 | 1 |
| T013 |  | Update consumer and contributor documentation | README documents config sections/defaults/Production guard/claim types/policies/disabled semantics/`ICurrentUser`; AGENTS records identity rules; CHANGELOG `[Unreleased]` entry added; `git diff --check` exits 0 | T011 | AC12 | 1 |
| T014 |  | Add decision record for configuration sections and initial RBAC claim model | `02-DOCS/wiki/sdd/decisions.md` contains 2027-01-02 auth/authz implementation decisions matching config names and policy convention | T011 | AC12 | 1 |
| T015 |  | Run all repository gates | `dotnet build Crosscutting.slnx -c Release` 0 warnings/0 errors; `dotnet format Crosscutting.slnx --verify-no-changes --no-restore` exit 0; `dotnet test Crosscutting.slnx -c Release --no-restore` green; package validation passes with no suppression file | T012, T013, T014 | AC12 | 1 |

**T002 — Interfaces**
- Produces: `namespace Crosscutting.Common.Identity; public interface ICurrentUser { bool IsAuthenticated { get; } string? UserId { get; } string? UserName { get; } string? TenantId { get; } IReadOnlyCollection<string> Roles { get; } IReadOnlyCollection<string> Permissions { get; } bool IsInRole(string role); bool HasPermission(string permission); }` and `public sealed class AnonymousCurrentUser : ICurrentUser`.

**T004 — Interfaces**
- Config keys: `Crosscutting:Authentication:Enabled`, `Authority`, `Audience`, `RequireHttpsMetadata`, `RoleClaimType`, `NameClaimType`, `AllowDisabledInProduction`; `Crosscutting:Authorization:Enabled`, `PermissionClaimType`.
- Produces: `AuthenticationOptions`, `AuthorizationOptions`, `AuthenticationOptionsValidator`, `AuthorizationOptionsValidator`, `IdentityStartupValidator`, `IdentityStartupService` (namespaces `Crosscutting.Api.Options` / `Crosscutting.Api.Identity`).

**T007 — Interfaces**
- Consumes options from T005; `ICurrentUser`/`AnonymousCurrentUser` from T003.
- Produces: `public static IApplicationBuilder UseCrosscuttingApiIdentity(this IApplicationBuilder app)`; marker key `Crosscutting.Api.IdentityConfigured`; `AddCrosscuttingApi` registers scoped `ICurrentUser` (anonymous when disabled) and always registers `IdentityStartupService`.

**T009 — Interfaces**
- Consumes: `JwtBearer` package from T001; options from T005; `UseCrosscuttingApiIdentity` from T007.
- Produces: `HttpContextCurrentUser : ICurrentUser`; JwtBearer validation configured from `AuthenticationOptions` with `RoleClaimType`/`NameClaimType`; when enabled `ICurrentUser` resolves `HttpContextCurrentUser`; `AddCrosscuttingApi` registers authentication/authorization services.

**T011 — Interfaces**
- Consumes: `ICurrentUser` from T003/T009; `AuthorizationOptions` from T005.
- Produces: `PermissionRequirement(string Permission)`, `PermissionAuthorizationHandler`, `PermissionPolicyProvider` resolving policy names `permission:<name>` with fallback to default provider; behaviour when `Authorization:Enabled=false` = authenticated-only success.

## Review Workload Forecast

| Dimension | Forecast | Why |
| --- | --- | --- |
| Estimated changed lines | 900–1300 | New Common contracts, Api options/validators/identity classes, DI/middleware wiring, tests, docs |
| Files / areas | ~18 files: `Croscutting.Common/Identity/`, `Crosscutting.Api/Options/`, `Crosscutting.Api/Identity/`, `Crosscutting.Api/DependencyInjection/`, `Crosscutting.Api/Crosscutting.Api.csproj`, `Directory.Packages.props`, `Crosscutting.Tests/` (new identity test files), `README.md`, `AGENTS.md`, `CHANGELOG.md`, `02-DOCS/wiki/sdd/` | One package area (Api) plus pure contract in Common; no Persistence/workflow changes |
| Risk | Max tier 1; 0 tier-2 tasks | All touched paths forecast tier 1 (`rsc risk`: Common/Identity, Api Options/DI/Identity, tests, packages/props/docs = tier 1) |
| Suggested delivery | `single-pr` for the feature branch, or split into test/wiring PR + docs if diff exceeds review budget | ~1000 lines is above default 400-line budget; if exceeds, split implementation and docs into two stacked PRs on the feature branch |

Delivery recommendation: implement T001–T011 in one reviewable feature PR (tests paired with implementation), then T012–T015 as the same PR if under review budget; otherwise ship T012–T015 in a follow-up docs/verification PR on the same branch. No tier-2 review or human security approval is triggered by touched paths, but auth changes still merit explicit security review before merge.
