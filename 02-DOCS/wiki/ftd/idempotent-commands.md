---
type: ftd
title: Idempotent Command Handling
description: Adds opt-in HTTP Idempotency-Key handling with a cache-backed result store, tenant/user scoping and safe response replay.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/idempotent-commands
---

# Idempotent Command Handling

## Intent

Prevent duplicate side effects when clients retry mutating HTTP requests, replay the original response for repeated `Idempotency-Key` values and reject conflicting or concurrent reuse safely.

## Decision (D1/D3 — package ownership)

The abstraction (`IIdempotencyStore` and its result/snapshot types) lives in `Crosscutting.Common`, which both `Crosscutting.Api` and `Crosscutting.Cache` already reference. The cache-backed implementation lives in `Crosscutting.Cache` (registered by `AddCache`), and the HTTP middleware/options live in `Crosscutting.Api`. No new package or Api→Cache reference is needed, and a persistence-backed store can replace the default through DI later. The cache store uses `IDistributedLock` when Redis is enabled and a process-local lock otherwise.

## Scope

- Add `IIdempotencyStore` (`TryBeginAsync`, `CompleteAsync`, `AbortAsync`) and `IdempotencyBeginStatus`/`IdempotencyBeginResult`/`IdempotencyResponseSnapshot` contracts.
- Add `CacheIdempotencyStore` in `Crosscutting.Cache` with TTL, request fingerprint, completion flag and response snapshot serialization; register it in `AddCache`.
- Add `IdempotencyMiddleware` and `IdempotencyOptions`/`IdempotencyOptionsValidator` in `Crosscutting.Api` for mutating requests with an `Idempotency-Key` header:
  - First request reserves the key, executes the handler and stores status code, content type and body; `5xx` responses release the key.
  - Replay returns the stored status code, content type and body without re-running the handler.
  - Conflicting payload or concurrent duplicate returns `409 Conflict`; invalid/missing-duplicate/oversized keys return `400 Bad Request`; missing or failing storage returns `503 Service Unavailable` through `ServiceUnavailableException`.
  - Keys are scoped by tenant/user claims through `IIdempotencyScopeProvider` (default claims `tenant_id`/`tid` and `NameIdentifier`/`sub`).
  - Fingerprint covers method, path, query string and request body; request body remains readable by the next delegate.
- Add `GlobalSettings.SetIdempotency()` and wire `UseIdempotency()` after the exception handler in `UseCrosscuttingApi`.
- Map `ServiceUnavailableException` to `503` in `ExceptionProblemDetailsMapper`.
- Document usage and add tests for first request, replay, payload conflict, expiry, concurrent duplicates, storage unavailable, missing store, invalid keys, pass-through, tenant/user scoping, handler failure abort, `5xx` non-replay and options validation.

## Non-goals

- No new NuGet package and no Api→Cache project reference.
- No persistence-backed store implementation in this FTD (only the abstraction allows it).
- No response header replay beyond status code, content type and body.
- No distributed lock fallback when Redis is disabled beyond the documented process-local lock of the cache store.
- No package publication or tag creation in this FTD.

## Checklist

- [x] Idempotency abstraction and result/snapshot contracts added to Common.
- [x] Cache-backed store added and registered by `AddCache`.
- [x] Middleware, options, validator, scope provider and `GlobalSettings` flag added to Api/Common.
- [x] `ServiceUnavailableException` mapped to `503`.
- [x] README, CHANGELOG, AGENTS and wiki updated.
- [x] Tests added and passing.
- [x] Format, Release build, vulnerability audit and pack validation pass.

## Evidence

- Added `Croscutting.Common/Idempotency/` (`IIdempotencyStore`, `IdempotencyBeginStatus`, `IdempotencyBeginResult`, `IdempotencyResponseSnapshot`) and `Croscutting.Common/Exceptions/ServiceUnavailableException.cs`.
- Added `Crosscutting.Cache/Idempotency/CacheIdempotencyStore.cs`; `AddCache` registers `IIdempotencyStore` as a singleton.
- Added `Crosscutting.Api/Idempotency/` (`IIdempotencyScopeProvider`, `DefaultIdempotencyScopeProvider`), `Crosscutting.Api/Options/IdempotencyOptions.cs`, `IdempotencyOptionsValidator.cs` and `Crosscutting.Api/Middlewares/IdempotencyMiddleware.cs`; `AddCrosscuttingApi` binds/validates options and registers the default scope provider; `UseCrosscuttingApi` adds `UseIdempotency()` when `UseIdempotency` is enabled.
- Added `Crosscutting.Tests/IdempotencyTests.cs` with 13 tests covering the acceptance scenarios; `ExceptionProblemDetailsMapperTests` adds the `503` mapping case.
- Format verification exit 0.
- Release build 0 warnings / 0 errors.
- Tests: 124 passed, 2 Redis Testcontainers skipped locally without Docker.
- Vulnerability audit clean for all 9 projects.
- Pack of all 8 packages passed; the 7 existing packages validate against baseline `2.1.0` and the new package keeps validation disabled until its first publish.
- Wiki index has 46 links for 46 articles with no broken links.

## Next step
R12 — outbox and inbox for reliable integration.
