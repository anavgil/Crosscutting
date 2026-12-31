---
type: ftd
title: Transactional Pipeline Behavior
description: Adds opt-in transactional command execution through a persistence abstraction and EF unit-of-work implementation.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/transactional-pipeline
merged: 2026-12-31
merged_by: Alberto Navarro Gil
---

# Transactional Pipeline Behavior

## Intent

Let commands opt into explicit transaction management without leaking EF Core types into application-facing contracts, while preserving cancellation and documenting post-commit event reliability requirements.

## Decision (D1 — cross-package wiring)

`Crosscutting.Application` references `Crosscutting.Persistence.Abstractions` directly because that package contains only contracts (`ITransactionalUnitOfWork`, `IUnitOfWorkTransaction`) and no EF Core types. No new bridge package was created; the EF Core implementation stays in `Crosscutting.Persistence`. The Application release workflow paths include `Crosscutting.Persistence.Abstractions/**`.

## Scope

- Add `ITransactionalRequest` marker in `Crosscutting.Application.Messaging`.
- Add `TransactionalPipelineBehavior<TRequest, TResponse>` that passes non-transactional requests through, begins a transaction for transactional requests, invokes the handler with the same cancellation token, calls `IUnitOfWork.CompleteAsync`, commits, and rolls back the transaction plus `IUnitOfWork.RollbackAsync` on exceptions/cancellation.
- Add `ITransactionalUnitOfWork` and `IUnitOfWorkTransaction` contracts in `Persistence.Abstractions` without expanding `IUnitOfWork` (2.x compatibility).
- Implement EF transactions in `UnitOfWork<TContext>`: begin/commit/rollback/dispose, nested requests join the active transaction, and no-op nested commit/rollback handles.
- Register `ITransactionalUnitOfWork` as the same scoped instance as `IUnitOfWork` in `ConfigurePersistenceLayer`.
- Register the behavior after validation/logging in `AddApplicationCrosscutting`.
- Document semantics and tests, including the outbox caveat for domain events.

## Non-goals

- No savepoint isolation for nested requests.
- No outbox/inbox implementation (R12).
- No EF Core dependency in Application or Domain.
- No changes to `IUnitOfWork` members.

## Checklist

- [x] Marker, behavior and persistence transaction contracts implemented.
- [x] EF `UnitOfWork<TContext>` transaction implementation and DI registration implemented.
- [x] Behavior ordering and cancellation semantics documented.
- [x] README, CHANGELOG, AGENTS and workflow paths updated.
- [x] Tests added and passing.
- [x] Format, Release build, vulnerability audit and pack validation pass.

## Evidence

- Added `Crosscutting.Base/Messaging/Abstractions/ITransactionalRequest.cs` and `Crosscutting.Base/Behaviours/TransactionalPipelineBehavior.cs`.
- Added `Crosscutting.Persistence.Abstractions/UoW/ITransactionalUnitOfWork.cs` and `IUnitOfWorkTransaction.cs`.
- Updated `UnitOfWork<TContext>` with `BeginTransactionAsync`, transaction commit/rollback/dispose handles and nested join handles; updated `ConfigurePersistenceLayer` to register the shared scoped instance.
- Updated `AddApplicationCrosscutting` registration order: validation → logging → transactional → handler.
- Added `Crosscutting.Tests/TransactionalPipelineTests.cs` covering commit, rollback, cancellation, token propagation, non-transactional pass-through, validation-before-transaction ordering, nested request ordering, missing registration failure and same-instance DI registration.
- Format verification exit 0.
- Release build 0 warnings / 0 errors.
- Tests: 101 passed, 2 Redis Testcontainers skipped locally without Docker.
- Vulnerability audit clean for all 8 projects.
- Pack of all 7 packages passed package validation against baseline `2.1.0`; Application package now declares `ang-Crosscutting.Persistence.Abstractions` dependency.

## Next step
Fusionado en main el 2026-12-31 (441c67e).
