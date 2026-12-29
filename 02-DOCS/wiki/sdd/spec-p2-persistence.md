---
type: spec
status: completed
feature: P2 Persistence Remediation
version: 1.0.0
---

# Spec: P2 Persistence Remediation

## Problem

The persistence package has three P2 correctness gaps:

1. `Rollback()` resets EF Core tracker states but does not restore original property values.
2. The raw SQL overload remains public and is the easier but unsafe API.
3. `UnitOfWork.Dispose()` disposes the injected `DbContext`, duplicating ownership semantics that belong to DI.

## Goals

- Make persistence lifecycle semantics explicit and predictable.
- Remove misleading rollback behavior or provide a real supported rollback operation.
- Make parameterized SQL the only recommended public API.
- Keep the Unit of Work compatible with DI-owned `DbContext` lifetimes.
- Preserve existing source compatibility where possible.

## Non-goals

- Repository/UoW architecture replacement.
- Major version/package release.
- MediatR, Cache, Notifications or Domain changes.
- Repository-wide NRT normalization.

## Scenarios

### Rollback semantics

- The system must not expose `Rollback()` as “restored original values” unless it truly does so.
- Preferred behavior: either rename it to `ResetTracking()` or implement a real reload/snapshot rollback.

### Raw SQL

- Parameterized SQL via `FormattableString` is the supported API.
- The raw string overload was removed; SQL is available only through parameterized `FormattableString`.

### DbContext ownership

- `IUnitOfWork` does not dispose an injected `DbContext`.
- DI owns `DbContext` lifecycle.
- The Unit of Work remains usable for repository access and `CompleteAsync` until DI disposes it.

## Acceptance criteria

- No public API claims rollback semantics unless original values are restored or code is renamed.
- Raw SQL is parameterized and has no documented raw interpolation route.
- Unit of Work Dispose does not call `DbContext.Dispose()`.
- Existing repositories remain functional under scoped DI.
- Build Release: 0 warnings, 0 errors.
- Persistence consumer smoke covers Complete, Reset/Rollback behavior and parameterized SQL.

## Decisions (approved)

1. Rollback: implement a real rollback that reloads tracked entities from the database where possible and removes detached Added entities.
2. Raw SQL: remove the string overload and expose only `FormattableString` parameterized SQL.
3. UnitOfWork: DI owns the DbContext. `Dispose()` must not dispose the injected DbContext; `IUnitOfWork` may remain `IDisposable` for repository cache cleanup without context ownership.

## Clarified acceptance

- A modified or deleted tracked entity is reloaded/reverted after Rollback.
- Added entities are detached.
- SQL string overload is absent from source and public NuGet contracts.
- UnitOfWork Dispose never calls `DbContext.Dispose()`.
