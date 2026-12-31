---
type: ftd
title: Auditing and Soft Delete with EF Interceptors
description: Adds opt-in audit fields, soft delete and query filters backed by EF Core interceptors.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/audit-soft-delete
merged: 2026-12-31
merged_by: Alberto Navarro Gil
---

# Auditing and Soft Delete with EF Interceptors

## Intent

Provide reusable persistence contracts and interceptors so entities can get consistent creation/update audit metadata and logical deletion without adding ASP.NET Core or user-resolution dependencies to the Persistence layer.

## Scope

- Add `IAuditableEntity`, `ISoftDeletable` and `ICurrentUserProvider` in `Crosscutting.Persistence.Abstractions.Auditing`.
- Add `AuditableEntityInterceptor` that stamps `CreatedAt`/`CreatedBy` on insert and `UpdatedAt`/`UpdatedBy` on update, while preventing later changes to created fields.
- Add `SoftDeleteInterceptor` that converts `Deleted` entries into `Modified` entries with `IsDeleted`, `DeletedAt` and `DeletedBy`.
- Register both scoped interceptors and `NullCurrentUserProvider`/`TimeProvider` defaults through `ConfigurePersistenceLayer<TContext>`.
- Add `ModelBuilder.ApplySoftDeleteQueryFilters()` as the documented opt-in query-filter hook, with `IgnoreQueryFilters()` as the administrative escape hatch.
- Add integration tests and document audit/soft-delete usage, provider setup and caveats.

## Non-goals

- No automatic model filter injection; consumers call `ApplySoftDeleteQueryFilters()` from `OnModelCreating`.
- No hard-delete mode per entity; deleting an `ISoftDeletable` entity is always logical deletion.
- No ASP.NET Core identity integration; consumers provide `ICurrentUserProvider`.
- No audit history table or event outbox.

## Checklist

- [x] Persistence contracts and interceptors implemented.
- [x] Interceptors registered through `ConfigurePersistenceLayer` and ordered correctly.
- [x] Soft-delete query filter extension implemented and documented.
- [x] README, AGENTS and CHANGELOG updated.
- [x] Unit/integration tests added and passing.
- [x] Format, Release build, vulnerability audit and pack validation pass.

## Evidence

- Added `IAuditableEntity`, `ISoftDeletable`, `ICurrentUserProvider` under `Crosscutting.Persistence.Abstractions/Auditing`.
- Added `AuditableEntityInterceptor`, `SoftDeleteInterceptor`, `NullCurrentUserProvider` under `Crosscutting.Persistence/Interceptors`.
- Added `SoftDeleteModelBuilderExtensions.ApplySoftDeleteQueryFilters()`.
- `ConfigurePersistenceLayer` uses `TryAdd*` for `ICurrentUserProvider`, `TimeProvider`, interceptors and configures `AddInterceptors(SoftDeleteInterceptor, AuditableEntityInterceptor)` on the context options.
- Tests cover insert stamps, update stamps with immutable created fields, soft-delete conversion plus query filtering/`IgnoreQueryFilters`, and the null user provider.
- Tests: 66 passed, 1 Redis Testcontainer skipped locally without Docker.
- Format verification exit 0; Release build 0 warnings / 0 errors; vulnerability audit clean for all 8 projects.
- `dotnet pack` produced all 7 packages and passed validation against baseline `2.1.0`.
- Wiki index: 40 links for 40 articles; no broken, missing or extra links.
- Relational-provider coverage note: the test project currently uses EF InMemory; query-filter behavior is exercised there, while provider-specific unique-index caveats are documented in README.

## Next step
Fusionado en main el 2026-12-31 (656bd0b).
