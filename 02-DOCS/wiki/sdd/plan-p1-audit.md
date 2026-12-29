---
type: plan
status: completed
feature: P1 Audit Remediation
spec: spec-p1-audit.md
version: 0.1.0
---

# Plan: P1 Audit Remediation

## 1. CORS and security headers

### Files

- `Crosscutting.Api/Options/CorsOptions.cs`
- `Crosscutting.Api/Options/SecurityHeadersOptions.cs`
- `Crosscutting.Api/Options/SecurityHeadersOptionsValidator.cs`
- `Crosscutting.Api/Middlewares/SecurityMiddleware.cs`
- `Crosscutting.Api/DependencyInjection/ServiceCollectionExtensions.cs`
- `Crosscutting.Api/DependencyInjection/ApplicationBuilderExtensions.cs`
- `README.md`

### Implementation

- Add `CorsOptions` with `AllowedOrigins` and `AllowAnyOrigin` opt-in.
- Bind `CorsOptions` and `SecurityHeadersOptions` through configuration.
- Register options validators and `ValidateOnStart`.
- Replace `AllowAnyOrigin()` default with explicit origins.
- Replace hardcoded security header middleware with options-backed implementation.
- Default CSP to Report-Only; allow Enforced through configuration.
- Do not emit `X-Xss-Protection` by default; keep opt-in compatibility.

### Compatibility

- Existing overloads of `AddCrosscuttingApi` and `UseCrosscuttingApi` remain.
- Missing `CorsOptions`/`SecurityHeadersOptions` uses safe defaults.

## 2. OpenTelemetry fail-fast validation

### Files

- `Crosscutting.Api/Options/ObservabilityOptions.cs`
- `Crosscutting.Api/Options/ObservabilityOptionsValidator.cs`
- `Crosscutting.Api/DependencyInjection/ServiceCollectionExtensions.cs`
- `Crosscutting.Api/DependencyInjection/HostBuilderExtensions.cs`
- `README.md`

### Implementation

- Register `IOptions<ObservabilityOptions>` from the required configuration section only when OTel is enabled.
- Add `IValidateOptions<ObservabilityOptions>` validation for:
  - non-empty `ServiceName`;
  - absolute HTTP/HTTPS `CollectorUrl`.
- Call `ValidateOnStart`.
- Consume `IOptions<ObservabilityOptions>.Value` rather than rebinding directly.
- Avoid constructing `Uri` outside validated options.
- Keep existing public overloads.

## 3. EF Core 8 removal in Api

### Files

- `Crosscutting.Api/Crosscutting.Api.csproj`
- `Crosscutting.Api/DependencyInjection/ServiceCollectionExtensions.cs`
- `README.md`

### Design choice

Use HealthChecks UI only as an optional in-memory UI feature, and remove the EF8-backed storage package by replacing it with a package-compatible EF10 alternative only if the upstream package/API supports EF10.

### Implementation steps

- Inspect available HealthChecks UI 9/10 storage providers for net10/EF10 compatibility.
- Prefer package sources grounded in current official package metadata.
- If no EF10-compatible UI storage exists, remove `AddHealthChecksUI().AddInMemoryStorage()` and preserve `/health`; document UI as separately optional.
- Do not pin EF Core 8 packages in `Crosscutting.Api`.
- If EF8 remains transitively, block release with a build/pack gate.

### Acceptance gate

- `dotnet list Crosscutting.Api/Crosscutting.Api.csproj package --include-transitive` contains no `Microsoft.EntityFrameworkCore 8.x` packages.
- No EF8 provider package remains in Api package output/dependency graph.

## 4. Verification

- Solution Release build: 0 warnings, 0 errors.
- NuGet package smoke for Api.
- Consumer app smoke covers:
  - default CORS behavior;
  - allowed origins;
  - CSP report-only/enforced;
  - valid OTel config;
  - missing/invalid OTel config;
  - HealthChecks UI or `/health` alternative;
- `dotnet list package --outdated` reviewed.
- README and constitution remain synchronized.

## 5. Commits

- `feat(api): configurable CORS and security headers`
- `feat(api): validate ObservabilityOptions at startup`
- `deps(api): remove EF Core 8 HealthChecks UI dependency`
- `docs(api): document P1 remediation and safe defaults`
