---
type: spec
status: completed
feature: P1 Audit Remediation
version: 1.0.0
---

# Spec: P1 Audit Remediation

## Problem

Three P1 findings remain in the implementation:

1. CORS and security headers are permissive/hardcoded.
2. OpenTelemetry configuration does not use fail-fast options validation.
3. `Crosscutting.Api` carries EF Core 8 transitively through HealthChecks UI.

The solution builds cleanly, but the implementation does not consistently enforce the Constitution’s security and platform-bar requirements.

## Goals

- Make CORS and security header policies strongly typed and configurable.
- Validate OTel configuration during startup instead of failing late or with unclear exceptions.
- Remove or align EF Core 8 transitive dependencies in `Crosscutting.Api` with the .NET 10/EF Core 10 platform line.
- Keep existing public overloads operational unless a breaking change is explicitly approved.

## Non-goals

- P2/P3 findings are not addressed in this spec.
- No package release is performed.
- No MediatR replacement is included.
- No repository-wide Nullable normalization is included.

## Scenarios

### CORS

- A consumer can configure explicit allowed origins.
- A consumer cannot accidentally allow every origin unless `AllowAnyOrigin` is explicitly enabled.
- Without CORS configuration, the default is the safest compatible policy.

### Security headers

- CSP can be enforced or report-only.
- CSP and header values can be configured externally.
- The legacy `X-Xss-Protection` is disabled by default but optional for backward compatibility.

### OpenTelemetry

- Missing `ObservabilityOptions` with OTel enabled produces an explicit startup validation error.
- Missing `ServiceName` produces an explicit startup validation error.
- An invalid/non-absolute HTTP(S) collector URL produces an explicit startup validation error.
- Valid configuration retains the current tracing/metrics behavior.

### EF Core

- `Crosscutting.Api` must not expose EF Core 8 as a transitive runtime package in its NuGet dependency graph.
- HealthChecks UI must keep working or use a documented compatible alternative.
- EF Core 10.0.16 is the platform line for every EF Core package resolved by the solution.

## Acceptance criteria

- CORS behavior is configurable and no broad `AllowAnyOrigin` default remains.
- Security headers are configurable through `IOptions`/configuration binding.
- OTel configuration uses `IValidateOptions` and `ValidateOnStart`.
- Invalid OTel config is observed at startup, before exporter tracing starts.
- `Crosscutting.Api` package dependency graph contains no EF Core 8 package lineage.
- `dotnet build Crosscutting.sln -c Release` returns 0 warnings and 0 errors.
- A consumer smoke test covers valid OTel, invalid OTel, CORS, security headers and HealthChecks UI.

## Compatibility constraints

- Existing overloads and names should remain available unless impossible.
- New options should have backward-compatible defaults where possible.
- EF Core 8 removal may require replacing an infrastructure package and must be reviewed before code.
- Package major changes require a written decision and are not part of this ASDD spec.

## Decisions (approved)

1. CORS default: no wildcard/AllowAnyOrigin by default. An explicit origin allowlist is required.
2. HealthChecks UI: retain UI behavior by replacing EF Core 8-backed storage with an EF Core 10-compatible provider or an explicitly documented alternative that removes EF Core 8 from `Crosscutting.Api`.
3. CSP default: report-only mode, with enforcement available explicitly through options.
4. Public compatibility: preserve existing public names and overloads where possible; add typed options and compatibility layers without a deliberate major API break.

## Clarified acceptance

- A consumer must opt in to wildcard CORS explicitly.
- The default CORS policy must not be permissive.
- HealthChecks UI must remain functional in a net10 smoke app or be separated by an explicit opt-in with no EF8 dependency.
- CSP defaults to Report-Only and can become Enforced through configuration.
- Existing overloads remain source-compatible where feasible.
