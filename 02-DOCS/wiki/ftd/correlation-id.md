---
type: ftd
title: End-to-End Correlation ID
description: Propagates a validated correlation identifier across HTTP, Serilog, application logging and ProblemDetails.
status: completed
lane: ftd
---

# End-to-End Correlation ID

## Intent

Replace the random correlation ID created independently by the application logging behavior with one identifier propagated consistently across HTTP, application pipelines and structured logs.

## Scope

- Add `Crosscutting.Common.Correlation.CorrelationContext`, backed by `AsyncLocal`, with scoped begin/dispose semantics.
- Add `CorrelationIdMiddleware` that:
  - reads `X-Correlation-Id` (configurable),
  - validates length and characters,
  - rejects duplicate header values,
  - reuses the active OpenTelemetry trace ID when available,
  - generates a 32-character GUID when needed,
  - echoes it in the response header,
  - exposes it to Serilog and downstream async code.
- Add `CorrelationIdOptions` and `CorrelationIdOptionsValidator` with startup validation.
- Add `correlationId` to `ProblemDetails` customizations.
- Replace random application logging IDs with ambient context, activity trace ID or a generated GUID.
- Add opt-in request/response payload logging with `MaxPayloadLength` truncation.
- Add middleware, options and pipeline behavior tests.

## Non-goals

- No automatic sensitive-payload redaction; payload logging remains opt-in and defaults to metadata-only logging.
- No exception-status expansion in this FTD.
- No distributed tracing provider changes.

## Checklist

- [x] Ambient correlation context implemented in Common.
- [x] HTTP middleware, options and validator implemented in Api.
- [x] Application logging behavior uses the active correlation ID.
- [x] ProblemDetails exposes the final correlation ID.
- [x] README and CHANGELOG updated.
- [x] Unit tests added and passing.
- [x] Format, Release build, vulnerability audit and pack validation pass.

## Evidence

- Added `Croscutting.Common/Correlation/CorrelationContext.cs` with `AsyncLocal<string?>` and a restore-on-dispose scope.
- Added `Crosscutting.Api/Middlewares/CorrelationIdMiddleware.cs`, `Crosscutting.Api/Options/CorrelationIdOptions.cs` and its validator.
- Added `Crosscutting.Base/Behaviours/RequestResponseLoggingOptions.cs` and updated `RequestResponseLoggingBehavior` to avoid payload logging by default.
- Registered the middleware before Serilog request logging and exception handling in `UseCrosscuttingApi`.
- `AddCrosscuttingApi` binds and validates `CorrelationIdOptions`.
- Tests cover supplied/missing/multiple/unsafe/oversized headers, scope restoration, generated IDs, ambient propagation and opt-in/truncated payload logging.
- Format verification exit 0.
- Release build 0 warnings / 0 errors.
- Tests: 49 passed, 1 Redis Testcontainer skipped locally without Docker.
- Vulnerability audit clean for all 8 projects.
- Pack of all 7 projects passed package validation against baseline `2.1.0`.

## Next step

Commit and open PR from `feat/correlation-id`.
