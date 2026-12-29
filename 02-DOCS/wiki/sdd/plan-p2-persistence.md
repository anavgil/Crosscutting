---
type: plan
status: completed
feature: P2 Persistence Remediation
spec: spec-p2-persistence.md
version: 0.1.0
---

# Plan: P2 Persistence Remediation

## 1. Rollback semantics

### IUnitOfWork

- Add `void Rollback()` behavior that genuinely reloads tracked Modified/Deleted entities.
- Optional future overload: `Task RollbackAsync(CancellationToken)` for async providers.
- Added entries are detached.
- Unchanged entries remain unchanged.
- Detached entities remain unaffected.
- Use `EntityEntry.Reload()` for tracked Modified/Deleted entities.
- If Reload fails because a row was deleted, keep Deleted state or detach? For Deleted entity, reload throws if no row. Real semantics: Deleted rows in database already? If not completed, reload will find entity and restore? If state Deleted means marked for delete but not saved, `Reload` loads original from DB and sets Unchanged. If entity was already deleted in DB, detach? `Reload` marks Detached. Good.

### Files

- `Crosscutting.Persistence.Abstractions/UoW/IUnitOfWork.cs`
- `Crosscutting.Persistence/UoW/Implementation/UnitOfWork.cs`

## 2. Raw SQL API

### Repository interface

- Remove `GetSQLQueryResult<TObject>(string, CancellationToken)`.
- Keep only `GetSQLQueryResult<TObject>(FormattableString, CancellationToken)`.
- Add XML docs describing parameterization and no arbitrary SQL interpolation API.

### Repository implementation

- Remove raw string implementation.
- Keep EF Core `Database.SqlQuery<TObject>(FormattableString)`.

## 3. DbContext ownership

### UnitOfWork

- Remove `context.Dispose()` from `Dispose(bool disposing)`.
- `Dispose()` clears repository cache and marks UnitOfWork disposed.
- Do not set disposed until cache cleared.
- `CompleteAsync`, `GetRepository`, `Rollback` throw ObjectDisposedException after dispose.
- DI remains responsible for DbContext disposal.

## 4. Verification

- Persistence project build Release 0/0.
- Solution build Release 0/0.
- EF InMemory smoke:
  - Add entity; complete; modify; rollback reload original.
  - Mark delete; rollback reload restore/de-entangle.
  - Add entity; rollback detach.
  - `GetSQLQueryResult` accepts parameterized FormattableString.
  - Raw string overload absent from compilation/metadata.
  - Disposing UoW does not dispose scope DbContext.
- Pack Persistence and Abstractions and inspect nuspec/dependency graph.

## 5. Commits

- `feat(persistence): implementar rollback real con Reload`
- `feat(persistence): eliminar SQL string y dejar solo FormattableString`
- `fix(persistence): dejar ownership de DbContext a DI`
- `docs(persistence): documentar lifecycle y rollback`
