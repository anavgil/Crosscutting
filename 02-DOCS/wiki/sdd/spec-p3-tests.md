---
type: spec
status: completed
feature: P3 Test Infrastructure
version: 1.0.0
---

# Spec: P3 Test Infrastructure

## Problem

There is no automated test suite. The Constitution requires consumer and DI smoke evidence, but P1/P2 remediations currently rely on manual temporary apps and build/pack checks.

## Goals

- Add MSTest-based automated coverage for core P1/P2 behavior.
- Add test projects under a clear solution folder.
- Execute `dotnet test Crosscutting.sln -c Release` in CI workflows.
- Preserve package source projects as no-runnable-app libraries.

## Scope

### P1

- CORS: explicit allowlist, wildcard opt-in, invalid origin rejection.
- Security headers: Report-Only CSP default, Legacy XSS opt-in, CSP Enforced option.
- Observability: valid config, missing ServiceName, invalid CollectorUrl.
- HealthChecks: `/health` registration without EF-backed UI storage.

### P2

- Cache: memory fallback, IConfiguration and Action overloads, invalid Redis connection validation.
- Persistence: modified/deleted/added rollback, async rollback, SQL parameterized API metadata, DbContext ownership.
- MediatR: valid command/query/event startup, missing handler fail-fast, missing MediatR contracts fail-fast.

## Non-goals

- Full integration test suite for every package.
- External Redis/Kubernetes/OTel network dependencies.
- UI/browser tests.
- Release publishing in test project.

## Acceptance criteria

- MSTest project(s) run from solution with `dotnet test`.
- Core P1/P2 scenarios have automated evidence.
- External services are mocked or replaced with in-memory providers.
- CI executes tests for every push/build workflow and blocks merge/release on failure.
- No test package/runtime is pulled into publishable package dependencies.
- Release build and test gate remain 0 warnings/0 errors.

## Decisions (approved)

1. Test layout: one integrated `Crosscutting.Tests` project covering the core P1/P2 scenarios.
2. Test dependencies: MSTest, Microsoft.NET.Test.Sdk, EF InMemory and Testcontainers for Redis integration; container tests require Docker and may be skipped only if Docker is unavailable.
3. CI integration: run `dotnet test` before `dotnet build` in all 6 package workflows.

## Clarified acceptance

- A local run succeeds without Docker for unit/DI/provider tests.
- Optional Redis Testcontainer coverage runs automatically on GitHub Ubuntu runners and fails if Redis behavior is wrong.
- Test project is excluded from NuGet publishing and no test package is added to consumer project dependencies.
