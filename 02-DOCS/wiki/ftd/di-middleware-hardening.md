---
type: ftd
title: DI and Middleware Hardening
description: Fixes DI registration order and HTTP middleware ordering for production use.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/di-middleware-hardening
---

# DI and Middleware Hardening

## Intent

Fix the ordering and registration issues found in the DI/middleware audit so the shared libraries behave predictably in production: host logging is not silently replaced, security headers cover every response, idempotency runs after authentication, rate limiting runs after routing, cache invalidation runs after commit, cache hits do not open empty transactions, and multiple DbContexts have deterministic unit-of-work resolution.

## Scope

- Remove `AddSerilog()` from `AddCrosscuttingApi`; keep logging host-owned (`UseCrosscuttingLogging`/`UseSerilog`) and only register Serilog request logging when Serilog services are present.
- Split `UseCrosscuttingApi` into early cross-cutting middleware (correlation, request logging, security headers, exception handler) and late request middleware (idempotency, rate limiter, health checks), keeping the existing convenience overload as early + late.
- Document the canonical production pipeline around routing, CORS, authentication, authorization and antiforgery.
- Insert cache behaviors between logging and transactional behavior, with a guard when `AddApplicationCaching` is called before `AddApplicationCrosscutting`; cache hits skip transactions and invalidation runs after commit.
- Add per-context `IUnitOfWork<TContext>`/`ITransactionalUnitOfWork<TContext>` registrations for multi-context persistence while keeping a deterministic non-generic default.
- Add regression tests for logger preservation, security headers on short-circuits, early/late middleware ordering, cache/transaction ordering and multi-context unit of work.
- Update README, AGENTS, CHANGELOG and wiki index/log.

## Non-goals

- No package version bump, tag or NuGet publication.
- No new packages, workflows or project references.
- No change to the public method signatures of existing `Add*`/`Use*` overloads.
- No new authentication, CORS or antiforgery behavior beyond documenting the required order and providing the middleware split.

## Checklist

- [x] `AddCrosscuttingApi` no longer registers Serilog or overrides the host logger; request logging is conditional on Serilog services.
- [x] Early/late middleware extensions exist, security headers run before idempotency/rate limiter/health checks, and the convenience overload calls both.
- [x] Cache behaviors run after logging and before transactional behavior; calling `AddApplicationCaching` first fails clearly; invalidation happens after commit.
- [x] Multi-context persistence registers per-context units of work and a deterministic default without duplicate non-generic registrations.
- [x] Regression tests added and passing.
- [x] README, AGENTS, CHANGELOG and wiki updated.
- [x] Format, Release build, tests, vulnerability audit and pack validation pass.

## Evidence

- `Crosscutting.Api/DependencyInjection/ServiceCollectionExtensions.cs`: removed `.AddSerilog()`; host `ILoggerFactory` is preserved.
- `Crosscutting.Api/DependencyInjection/ApplicationBuilderExtensions.cs`: added `UseCrosscuttingApiEarly()` (correlation → conditional Serilog request logging → security headers → exception handler) and `UseCrosscuttingApiLate(settings)` (idempotency → rate limiter → health checks); `UseCrosscuttingApi(settings)` remains an early+late wrapper.
- `Crosscutting.Api/Middlewares/CorrelationIdMiddleware.cs` and `SecurityMiddleware.cs`: headers are applied before `next`, on response start and before completion if the response has not started, so they survive exception-handler `Response.Clear()` and cover short-circuits; `X-Xss-Protection` is set idempotently.
- `Crosscutting.Api/Middlewares/CustomExceptionHandler.cs`: sets the HTTP response status from mapped `ProblemDetails` (fixes mapped exceptions returning 500).
- `Crosscutting.Application.Caching/DependencyInjection/ServiceCollectionExtensions.cs`: validates `AddApplicationCrosscutting` ran first and inserts `QueryCachingPipelineBehavior` then `CacheInvalidationPipelineBehavior` immediately before `TransactionalPipelineBehavior`.
- `Crosscutting.Persistence.Abstractions/UoW/IUnitOfWorkOfT.cs` and `ITransactionalUnitOfWorkOfT.cs`: new per-context contracts; `UnitOfWork<TContext>` implements them; `ConfigurePersistenceLayer` registers typed units once per context and uses `TryAddScoped` for non-generic aliases pointing to the first context.
- Tests: `Crosscutting.Tests/ApiPipelineTests.cs` (exception ProblemDetails + security/correlation headers, health check headers, idempotency validation headers, split pipeline auth/idempotency order, host Serilog preservation), `QueryCachingTests.cs` (registration guard, invalidation after commit, failed commit skips invalidation, cache hit skips transaction), `PersistenceTests.cs` (multi-context typed units of work), `TransactionalPipelineTests.cs` (typed unit-of-work aliases).
- Release build 0 warnings / 0 errors; Debug build 0 warnings / 0 errors.
- `dotnet format Crosscutting.slnx --verify-no-changes --no-restore` exit 0.
- Tests: 134 passed, 2 Redis Testcontainers skipped locally without Docker.
- Vulnerability audit clean for all 9 projects.
- Pack of all 8 packages with `-p:Version=2.1.1` passed package validation against baseline `2.1.0`.

## Next step

Review and merge the PR from `feat/di-middleware-hardening`.
