---
type: plan
status: completed
feature: P3 Test Infrastructure
spec: spec-p3-tests.md
version: 0.1.0
---

# Plan: P3 Test Infrastructure

## 1. Test project

- Create `Crosscutting.Tests/Crosscutting.Tests.csproj` as Microsoft.NET.Sdk.
- Target `net10.0` and add MSTest packages.
- Add ProjectReferences to Api, Application, Cache, Persistence, Persistence.Abstractions, Domain and Common.
- Add EF Core InMemory and Testcontainers.Redis packages.
- Add project to `Crosscutting.sln`.
- Do not set PackageId or publish metadata.

## 2. Test coverage

### P1

- CorsOptions validator: allowlist valid, empty invalid, wildcard opt-in.
- SecurityHeadersOptions validator and middleware defaults.
- ObservabilityOptions validator: valid, missing ServiceName, invalid URL.
- HealthChecks registration `/health` and no EF UI storage package.

### P2

- Cache memory fallback and IConfiguration/Action overloads.
- Optional Redis Testcontainer create/set/get/remove.
- Persistence EF InMemory rollback sync/async and context ownership.
- MediatR valid and invalid assembly startup validation.

## 3. CI

- Add a `dotnet restore Crosscutting.sln` step before test in 6 workflows.
- Add `dotnet test Crosscutting.sln -c Release --no-restore` before package build.
- Test failure blocks build/package push.
- Keep Testcontainers tests enabled on GitHub Ubuntu and skip gracefully only if Docker is unavailable locally.

## 4. Verification

- `dotnet test Crosscutting.sln -c Release` passes locally for unit/provider tests.
- `dotnet build Crosscutting.sln -c Release` 0/0.
- Pack all publishable projects unchanged or smoke success.
- CI YAML validated.

## 5. Commits

- `test: crear Crosscutting.Tests con MSTest y EF InMemory`
- `test: agregar cobertura P1/P2 y Redis Testcontainers`
- `ci: ejecutar dotnet test antes del build en 6 workflows`
- `docs: documentar test infrastructure`
