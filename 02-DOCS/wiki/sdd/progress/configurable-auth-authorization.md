# Progress — Configurable Authentication and Authorization

Append-only implementation ledger for `configurable-auth-authorization`.

## T001 — 2027-01-02
- status: complete
- files: `Directory.Packages.props`, `Crosscutting.Api/Crosscutting.Api.csproj`
- notes: added `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.16 on the platform line plus an explicit `Microsoft.Bcl.Cryptography` 10.0.16 override to remove the transitive NU1903 vulnerability warning.
- controls: build ✅ (Release, 0 warnings / 0 errors), tests not affected
- commit: `7359671`

## T002 — 2027-01-02
- status: complete
- red: `CurrentUserTests` failed to compile because `ICurrentUser` and `AnonymousCurrentUser` did not exist.
- files: `Crosscutting.Tests/CurrentUserTests.cs`
- controls: tests ❌ expected red (missing types)

## T003 — 2027-01-02
- status: complete
- green: `dotnet test ... --filter FullyQualifiedName~CurrentUserTests` passed.
- files: `Croscutting.Common/Identity/ICurrentUser.cs`, `Croscutting.Common/Identity/AnonymousCurrentUser.cs`, `Crosscutting.Tests/CurrentUserTests.cs`
- controls: tests ✅, format ✅, build ✅
- commit: `7e4cbec`

## T004 — 2027-01-02
- status: complete
- red: `IdentityOptionsTests` failed to compile because options, validators and `IdentityStartupService` did not exist.
- files: `Crosscutting.Tests/IdentityOptionsTests.cs`
- controls: tests ❌ expected red (missing types)

## T005 — 2027-01-02
- status: complete
- green: `dotnet test ... --filter FullyQualifiedName~IdentityOptionsTests` passed.
- files: `Crosscutting.Api/Options/*`, `Crosscutting.Api/Identity/IdentityStartupService.cs`, `Crosscutting.Api/AssemblyInfo.cs`, `Crosscutting.Tests/IdentityOptionsTests.cs`
- notes: Production guard treats a missing `IHostEnvironment` as Production (fail-safe); validators and startup service are internal.
- controls: tests ✅, format ✅, build ✅
- commit: `0d7e8ff`

## T006 — 2027-01-02
- status: complete
- red: disabled-mode minimal-host tests failed for missing pipeline stage, production guard wiring and anonymous access.
- files: `Crosscutting.Tests/ApiIdentityPipelineTests.cs`
- controls: tests ❌ expected red

## T007 — 2027-01-02
- status: complete
- green: disabled-mode minimal-host tests passed; `UseCrosscuttingApiLate` throws when authentication is enabled without `UseCrosscuttingApiIdentity`.
- files: `Crosscutting.Api/DependencyInjection/*`, `Crosscutting.Api/Identity/IdentityFeatureState.cs`, `Crosscutting.Api/Identity/AllowAnonymousAuthorizationMiddlewareResultHandler.cs`, `Crosscutting.Tests/ApiIdentityPipelineTests.cs`
- notes: disabled authentication registers a permissive authorization result handler because `UseAuthorization` must still run for endpoint authorization metadata; handlers execute as anonymous.
- controls: tests ✅ (full suite), format ✅, build ✅
- commit: `0f7b7a4`

## T008 — 2027-01-02
- status: complete
- red: enabled-authentication tests failed for 401 outcomes, current-user claims, configurable claim types and idempotency scoping.
- files: `Crosscutting.Tests/ApiIdentityPipelineTests.cs`
- controls: tests ❌ expected red

## T009 — 2027-01-02
- status: complete
- green: enabled-authentication tests passed with JwtBearer validation over a static test signing key and `HttpContextCurrentUser` claims mapping.
- files: `Crosscutting.Api/Identity/HttpContextCurrentUser.cs`, `Crosscutting.Api/DependencyInjection/ServiceCollectionExtensions.cs`, `Crosscutting.Tests/ApiIdentityPipelineTests.cs`
- controls: tests ✅ (full suite), format ✅, build ✅
- commit: `3aa249b`

## T010 — 2027-01-02
- status: complete
- red: RBAC tests failed (missing `permission:orders.read` policy, disabled-auth permission endpoint, auth-enabled/authz-disabled endpoint).
- files: `Crosscutting.Tests/ApiIdentityPipelineTests.cs`
- controls: tests ❌ expected red (4 failures)

## T011 — 2027-01-02
- status: complete
- green: all 14 identity minimal-host tests passed; `PermissionPolicyProvider` resolves `permission:<name>` with fallback to default policies and `PermissionAuthorizationHandler` enforces permission only when authorization is enabled, always requiring an authenticated principal.
- files: `Crosscutting.Api/Identity/PermissionRequirement.cs`, `Crosscutting.Api/Identity/PermissionAuthorizationHandler.cs`, `Crosscutting.Api/Identity/PermissionPolicyProvider.cs`, `Crosscutting.Api/DependencyInjection/ServiceCollectionExtensions.cs`, `Crosscutting.Tests/ApiIdentityPipelineTests.cs`
- controls: tests ✅ (166 passed, 2 Redis inconclusive), format ✅, build ✅
- commit: `1bc3f4c`

## T012 — 2027-01-02
- status: complete
- check: `dotnet pack Crosscutting.Api/Crosscutting.Api.csproj -c Release -o /tmp/opencode/api-pack -p:Version=3.1.0 --no-restore` produced `ang-Crosscutting.Api.3.1.0.nupkg`; nuspec lists `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.16 and `Microsoft.Bcl.Cryptography` 10.0.16; package validation passed against baseline 3.0.0 with no suppression file.
- notes: the default local package version `1.0.0` is below the `3.0.0` validation baseline, so the smoke test uses the next release version `3.1.0`.
- controls: pack ✅, package validation ✅, vulnerability scan ✅

## T013 — 2027-01-02
- status: complete
- files: `README.md`, `AGENTS.md`, `CHANGELOG.md`
- notes: README documents config keys/defaults, Production guard, claim types, `permission:<name>` policies, disabled/partial semantics, `ICurrentUser`, and the `UseCrosscuttingApiEarly → routing/CORS → UseCrosscuttingApiIdentity → antiforgery → UseCrosscuttingApiLate` pipeline. AGENTS records identity rules and the Bcl.Cryptography override.
- controls: format ✅, `git diff --check` ✅
- commit: `9e51ec9`

## T014 — 2027-01-02
- status: complete
- files: `02-DOCS/wiki/sdd/decisions.md`
- notes: decision record already present under `2027-01-02 — Configurable authentication and authorization` matching config sections and `permission:<name>` convention.
- controls: traceability ✅

## T015 — 2027-01-02
- status: complete
- controls: build ✅ (Release 0 warnings / 0 errors), format ✅ (`--verify-no-changes`), tests ✅ (166 passed, 2 Redis inconclusive), vulnerability scan ✅ (no vulnerable packages), pack smoke ✅ (Api 3.1.0 with package validation against 3.0.0, no suppression file)
- traceability: AC1–AC12 covered by unit/minimal-host tests, docs and package gate.

## Cleanup — 2027-01-02
- status: complete
- notes: converted new identity classes and test helpers to primary constructors; added the primary-constructor rule to `AGENTS.md` and `csharp_style_prefer_primary_constructors` to `.editorconfig`.
- files: identity implementation/test files, `AGENTS.md`, `.editorconfig`
- controls: build ✅ (Release 0 warnings / 0 errors), format ✅, tests ✅ (166 passed, 2 Redis inconclusive)

## Docs closure — 2027-01-02
- status: complete
- notes: marked spec and plan completed, added implementation entry to `wiki/log.md`, indexed progress and decisions in `wiki/index.md`, updated README feature/package/runtime summaries and AGENTS middleware wording, and recorded implementation hardening decisions.
- controls: docs consistent with merged behavior ✅
