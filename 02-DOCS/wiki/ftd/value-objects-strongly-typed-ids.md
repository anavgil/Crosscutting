---
type: ftd
title: Value Objects and Strongly Typed IDs
description: Adds value-object and strongly typed identifier primitives to ang-Crosscutting.Domain.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/value-objects-strongly-typed-ids
merged: 2026-12-30
merged_by: Alberto Navarro Gil
---

# Value Objects and Strongly Typed IDs

## Intent

Provide pure domain primitives for component-based equality and strongly typed identifiers, keeping `Crosscutting.Domain` free of infrastructure dependencies.

## Scope

- Add `ValueObject` with component-based equality and hash code.
- Add `StronglyTypedId<TValue>` with equality, ordering, explicit value conversion, `ToString` and JSON round-trip support for primitive identifiers.
- Add unit tests for equality, type safety, ordering, conversion, null guards and JSON round-trips.
- Document value-object and strongly typed ID usage plus an EF Core value-converter sample in README.
- Keep `Crosscutting.Domain` dependency-free (BCL only).

## Non-goals

- No EF Core value converters in the Domain package.
- No custom JSON converters or serialization settings.
- No changes to `EntityBase<TKey>`, `AggregateRoot<TKey>` or other packages.

## Checklist

- [x] `ValueObject` and `StronglyTypedId<TValue>` implemented.
- [x] Unit tests added and passing.
- [x] README, CHANGELOG, AGENTS, wiki index and log updated.
- [x] Format, Release build, tests, vulnerability audit and pack validation pass.

## Evidence

- Added `Crosscutting.Domain/Primitives/ValueObject.cs` with component-based equality and hash code, and `StronglyTypedId.cs` with type-safe equality, ordering, explicit value conversion, `ToString` and JSON round-trip support.
- Added `Crosscutting.Tests/ValueObjectTests.cs` and `StronglyTypedIdTests.cs` covering equality, component order, runtime type safety, ordering, conversion, null guards and JSON round-trips for `Guid`, `int`, `long` and `string`.
- Tests: 37 passed, 1 Redis Testcontainer skipped locally without Docker.
- Format verification exit 0; Release build 0 warnings / 0 errors; vulnerability audit clean for all 8 projects.
- `dotnet pack Crosscutting.slnx -c Release --no-build --no-restore -p:Version=2.1.0.0` produced all 7 packages and passed package validation against baseline `2.1.0`.
- Inspected `ang-Crosscutting.Domain.2.1.0.nupkg`: contains `AggregateRoot`1, `EntityBase`1, `IDomainEvent`, `StronglyTypedId`1 and `ValueObject`, with an empty dependency group.
- README documents value-object/strongly-typed-ID usage and an EF Core value converter sample without adding EF references to Domain.
- Wiki index: 37 links for 37 articles; no broken, missing or extra links.

## Next step
Fusionado en main el 2026-12-30 (fe86e4d).
