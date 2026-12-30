---
type: ftd
title: Aggregate Root and Domain Events
description: Adds pure domain aggregate and domain-event primitives to ang-Crosscutting.Domain.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/aggregate-root-domain-events
merged: 2026-12-30
merged_by: Alberto Navarro Gil
---

# Aggregate Root and Domain Events

## Intent

Provide a reusable aggregate-root base that inherits identity-based equality from `EntityBase<TKey>` and collects domain events without adding infrastructure dependencies to `Crosscutting.Domain`.

## Scope

- Add `IDomainEvent` in `Crosscutting.Domain.Events`.
- Add `AggregateRoot<TKey>` in `Crosscutting.Domain.Entities` inheriting from `EntityBase<TKey>`.
- Expose read-only `DomainEvents`, protected `AddDomainEvent`, `DequeueDomainEvents` and `ClearDomainEvents`.
- Add unit tests for identity equality, event order, read-only exposure, dequeue, clear and null guards.
- Add README usage and CHANGELOG entry.
- Keep `Crosscutting.Domain` dependency-free (BCL only).

## Non-goals

- No persistence or dispatch of domain events.
- No outbox implementation.
- No changes to `EntityBase<TKey>` or other packages.

## Checklist

- [x] `IDomainEvent` and `AggregateRoot<TKey>` implemented.
- [x] Unit tests added and passing.
- [x] README, CHANGELOG, wiki index and log updated.
- [x] Format, Release build, tests, vulnerability audit and pack validation pass.

## Evidence

- Added `Crosscutting.Domain/Events/IDomainEvent.cs` and `Crosscutting.Domain/Entities/AggregateRoot.cs`; `AggregateRoot<TKey>` inherits `EntityBase<TKey>`, exposes read-only `DomainEvents`, protected `AddDomainEvent`, `DequeueDomainEvents` and `ClearDomainEvents`.
- Added `Crosscutting.Tests/AggregateRootTests.cs` covering identity equality, event order, read-only exposure, dequeue/clear and null guard.
- Tests: 23 passed, 1 Redis Testcontainer skipped locally without Docker.
- Format verification exit 0; Release build 0 warnings / 0 errors; vulnerability audit clean for all 8 projects.
- `dotnet pack Crosscutting.slnx -c Release --no-build --no-restore -p:Version=2.1.0.0` produced all 7 packages and passed package validation against baseline `2.1.0`.
- Inspected `ang-Crosscutting.Domain.2.1.0.nupkg`: contains `AggregateRoot`1, `EntityBase`1 and `IDomainEvent`, with an empty dependency group.
- Wiki index: 36 links for 36 articles; no broken, missing or extra links.

## Next step
Fusionado en main el 2026-12-30 (e924803).
