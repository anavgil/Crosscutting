---
type: ftd
title: Cache Key Helpers and Distributed Lock
description: Adds tenant-scoped cache key/tag conventions and a Redis-backed distributed lock with explicit disabled mode.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/cache-locks
merged: 2026-12-31
merged_by: Alberto Navarro Gil
---

# Cache Key Helpers and Distributed Lock

## Intent

Make cache keys consistent and tenant-aware, and provide a cancellation-aware distributed lock with explicit lease/timeout semantics and a clear failure mode when Redis is disabled.

## Scope

- Add `CacheKeyBuilder` and `CacheKeys` under `Crosscutting.Cache/Keys`:
  - explicit `tenant`/`global` scope segments;
  - trimmed, non-empty segments without `:` separators;
  - `Create` for keys and `CreateTag` for tag invalidation names.
- Add `IDistributedLock` with `TryAcquireAsync`, `IsEnabled` and an `AcquireAsync` extension throwing `TimeoutException`.
- Add `RedisDistributedLock` with Redis TTL leases, wait/timeout retries, cancellation and token-checked idempotent release (`lock:` key prefix).
- Add `DistributedLockUnavailableException` and register an unavailable implementation when `UseRedis=false`; register a Redis-backed lock and singleton `IConnectionMultiplexer` when `UseRedis=true`.
- Document key/lock semantics and add unit and Redis Testcontainer tests.

## Non-goals

- No in-memory lock fallback when Redis is disabled; callers get an explicit failure.
- No automatic lease renewal; callers choose a lease longer than the critical section.
- No changes to `ICacheService` or existing cache registration overloads.
- No new NuGet dependency; `StackExchange.Redis` remains provided transitively by the Redis cache package.

## Checklist

- [x] Cache key and tag helpers implemented.
- [x] `IDistributedLock` abstraction and Redis implementation implemented.
- [x] Redis-disabled failure mode and DI registration implemented.
- [x] README, CHANGELOG and AGENTS updated.
- [x] Tests added and passing (Redis integration gated on Docker).
- [x] Format, Release build, vulnerability audit and pack validation pass.

## Evidence

- Added `Crosscutting.Cache/Keys/CacheKeyBuilder.cs` and `CacheKeys.cs`.
- Added `Crosscutting.Cache/Locking/IDistributedLock.cs`, `DistributedLockExtensions.cs`, `DistributedLockUnavailableException.cs`, `RedisDistributedLock.cs`, `RedisLockBackend.cs`, `UnavailableDistributedLock.cs` and internal backend contract.
- Updated `Crosscutting.Cache/DependencyInjection/ServiceCollectionExtensions.cs` to register `IDistributedLock` and Redis `IConnectionMultiplexer` when Redis is enabled.
- Added `Crosscutting.Tests/CacheKeyTests.cs`, `DistributedLockTests.cs` and `DistributedLockRedisTests.cs`.
- Tests cover key conventions/validation, acquire/release/idempotency, stale-handle safety after lease expiry, timeout, cancellation, Redis-disabled exception and Redis integration when Docker is available.
- Format verification exit 0.
- Release build 0 warnings / 0 errors.
- Tests: 93 passed, 2 Redis Testcontainers skipped locally without Docker.
- Vulnerability audit clean for all 8 projects.
- Pack of all 7 packages passed package validation against baseline `2.1.0`.

## Next step
Fusionado en main el 2026-12-31 (56a992d).
