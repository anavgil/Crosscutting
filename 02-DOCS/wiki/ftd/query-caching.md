---
type: ftd
title: Query Caching Pipeline Behavior
description: Adds opt-in query caching and tag invalidation behaviors through an optional Application.Caching bridge package.
status: completed
lane: ftd
---

# Query Caching Pipeline Behavior

## Intent

Let queries opt into caching through `ICacheService` and let write commands invalidate cached entries by tag, while keeping `Crosscutting.Application` free of any Cache dependency.

## Decision (D1 — cross-package wiring)

`ICacheService` lives in `Crosscutting.Cache`, which also contains the Redis/HybridCache implementation packages, so it is not an abstraction-only dependency. Per D1 we add the optional bridge package `Crosscutting.Application.Caching` (`ang-Crosscutting.Application.Caching`) referencing `Crosscutting.Application` and `Crosscutting.Cache`. `Crosscutting.Application` remains free of Cache; consumers opt in by referencing the bridge package and calling `AddApplicationCaching()` after `AddApplicationCrosscutting(...)` and `AddCache(...)`.

## Scope

- Add `ICacheableQuery` with `CacheKey` (required, non-empty), `CacheTags` (default empty) and `EntryOptions` (`HybridCacheEntryOptions?`, default null).
- Add `QueryCachingPipelineBehavior<TRequest, TResponse>` that passes non-cacheable requests through, validates key/tags, and resolves results through `ICacheService.GetOrCreateAsync` with tags, entry options and the request cancellation token. Handler exceptions propagate and are not cached.
- Add `ICacheInvalidatingRequest` and `CacheInvalidationPipelineBehavior<TRequest, TResponse>` that remove declared tags via `ICacheService.RemoveByTagAsync` only after a successful handler, respecting cancellation; failed handlers leave the cache untouched.
- Add `AddApplicationCaching()` registering both open behaviors in DI, preserving order after validation/logging when called after `AddApplicationCrosscutting(...)`.
- Add release workflow `.github/workflows/application-caching.yml` with path triggers for the bridge project and its dependencies (Application, Common, Cache, Persistence.Abstractions).
- Disable package validation for the new package until its first NuGet publish (no baseline exists yet).
- Document usage and add unit tests for hit/miss, tag invalidation, options/token propagation, failed-handler behavior, cancellation, pass-through and invalid keys.

## Non-goals

- No Cache dependency in Application, Domain or Common.
- No changes to `ICacheService` or existing cache registration APIs.
- No cache stampede protection beyond what HybridCache provides.
- No caching of handler exceptions or failed handlers.
- No package publication or tag creation in this FTD.

## Checklist

- [x] Optional bridge project and package metadata added to the solution and tests.
- [x] Query caching and tag invalidation contracts and behaviors implemented.
- [x] DI registration extension and behavior ordering documented.
- [x] Release workflow added with dependency path triggers.
- [x] README, CHANGELOG, AGENTS, CONTRIBUTING and wiki updated.
- [x] Tests added and passing.
- [x] Format, Release build, vulnerability audit and pack validation pass.

## Evidence

- Added `Crosscutting.Application.Caching/` project (`ang-Crosscutting.Application.Caching`) with `ICacheableQuery`, `ICacheInvalidatingRequest`, `QueryCachingPipelineBehavior`, `CacheInvalidationPipelineBehavior` and `AddApplicationCaching()`.
- Added `.github/workflows/application-caching.yml` (paths: `Crosscutting.Application.Caching/**`, `Crosscutting.Base/**`, `Croscutting.Common/**`, `Crosscutting.Cache/**`, `Crosscutting.Persistence.Abstractions/**`; version/pack/OIDC publish gated by `v*`).
- Added `Crosscutting.Tests/QueryCachingTests.cs` covering cache hit/miss, failed-handler no-cache, tag invalidation, options/tags/token propagation, successful command invalidation, failed command no-invalidation, cancellation, non-cacheable pass-through and empty key failure.
- Format verification exit 0.
- Release build 0 warnings / 0 errors.
- Tests: 110 passed, 2 Redis Testcontainers skipped locally without Docker.
- Vulnerability audit clean for all 9 projects.
- Pack of all 8 packages passed; the new package has package validation disabled until its first publish, and the other 7 validate against baseline `2.1.0`.
- Wiki index has 45 links for 45 articles with no broken links.

## Next step

Before the next tag release, add a NuGet Trusted Publishing policy for workflow file `application-caching.yml`; after the first NuGet publish, re-enable package validation for `Crosscutting.Application.Caching`. Commit and open PR from `feat/query-caching`.
