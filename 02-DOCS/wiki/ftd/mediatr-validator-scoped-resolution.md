---
type: ftd
title: MediatR Validator Scoped Resolution
description: Fix startup validation resolving handlers with dependencies that are scoped.
status: done
lane: debug
author: Alberto Navarro Gil
branch: feat/mediatr-validator-scoped-resolution
---

# MediatR Validator Scoped Resolution

## Intent

Fix startup contract validation so handler resolution uses a request-style DI scope instead of the root service provider. The validator must validate exactly one command/query handler and at least one event handler without constructing scoped dependencies from the root provider.

## Scope

- Create an `IServiceScope` in `MediatRMessageContractValidator.StartAsync` and resolve handlers through the scoped provider.
- Dispose the scope after validation.
- Add tests for a handler with scoped dependencies and for root-only resolution failure being absent.
- Update CHANGELOG and wiki index/log.

## Non-goals

- No change to public message/bus APIs.
- No changes to MediatR license or engine.
- No package publication or tag creation.

## Checklist

- [x] Validator uses `IServiceCollection` descriptor inspection instead of root resolution.
- [x] Command/query and event handlers are counted without instantiating scoped dependencies.
- [x] Tests cover scoped handler dependencies.
- [x] Full build, format and test gates pass.

## Evidence

- `MediatRMessageContractValidator.StartAsync` now receives `IServiceCollection` and validates descriptors directly.
- Command/query handlers are counted by exact `IRequestHandler<TRequest,TResponse>` service type.
- Event handlers are counted by exact `INotificationHandler<TEvent>` service type.
- No handler constructor or scoped dependency is instantiated during startup validation.
- Added `ScopedTestCommand`/`ScopedTestCommandHandler` with `ScopedTestDependency` in `MediatRTests`; focused tests pass.
- Release build 0 warnings/0 errors; format verify passes; suite 135 passed and 2 Redis container tests skipped locally.
