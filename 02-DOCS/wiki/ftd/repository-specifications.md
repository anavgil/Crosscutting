---
type: ftd
title: Repository and Specification Usability
description: Adds repository extension helpers, specification composition and secondary ordering without breaking 2.x interfaces.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/repository-specifications
merged: 2026-12-31
merged_by: Alberto Navarro Gil
---

# Repository and Specification Usability

## Intent

Make common repository reads/writes and specification composition convenient while preserving the published interfaces for 2.x compatibility.

## Scope

- Add repository extension methods in `Crosscutting.Persistence.Abstractions.Repositories`:
  - `ExistsAsync`, `AnyAsync`, `CountAsync` (optional predicate).
  - `GetByIdAsync<TEntity, TKey>` for `IEntity<TKey>`.
  - `AddRange`, `RemoveRange` aliases for existing range operations.
- Keep `IRepository<TEntity>` and `ISpecification<TEntity>` unchanged.
- Add specification composition extensions: `And`, `Or`, `Not`, merging includes and preserving ordering/paging metadata.
- Add optional `ISpecificationOrdering<TEntity>` for `ThenBy`/`ThenByDescending`, implemented by `Specification<TEntity>`.
- Validate paging arguments in `Specification<TEntity>.ApplyPaging` (`skip >= 0`, `take >= 1`) and reject invalid paging contracts in `SpecificationBuilder`.
- Guard null arguments, null include items and blank string includes.
- Add tests and document the new helpers and caveats.

## Non-goals

- No changes to `IRepository<TEntity>` or `ISpecification<TEntity>` members.
- No new repository implementation or database provider.
- No compiled-query or projection helpers.

## Checklist

- [x] Repository extension helpers implemented.
- [x] Specification composition (`And`, `Or`, `Not`) implemented.
- [x] Secondary ordering (`ThenBy`/`ThenByDescending`) implemented through optional interface.
- [x] Paging/include safety and argument validation implemented.
- [x] README and CHANGELOG updated.
- [x] Tests added and passing.
- [x] Format, Release build, vulnerability audit and pack validation pass.

## Evidence

- Added `Crosscutting.Persistence.Abstractions/Repositories/RepositoryExtensions.cs`.
- Added `Crosscutting.Persistence.Abstractions/Specifications/ISpecificationOrdering.cs` and `SpecificationExtensions.cs`.
- Updated `Specification<TEntity>` with ThenBy lists and paging validation; `SpecificationBuilder` applies ThenBy clauses after primary ordering and validates paging contracts.
- Added `Crosscutting.Tests/RepositorySpecificationTests.cs` covering extension helpers, range removal, And/Or/Not composition, include merging/paging metadata, ThenBy ascending/descending, invalid paging contracts, null arguments and Not-without-criteria.
- Format verification exit 0.
- Release build 0 warnings / 0 errors.
- Tests: 73 passed, 1 Redis Testcontainer skipped locally without Docker.
- Vulnerability audit clean for all 8 projects.
- Pack of all 7 packages passed package validation against baseline `2.1.0` without changing existing interfaces.

## Next step
Fusionado en main el 2026-12-31 (9bab533).
