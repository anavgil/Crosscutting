---
type: spec
status: completed
feature: P3 Domain, Notifications and Nullability
version: 1.0.0
---

# Spec: P3 Domain, Notifications and Nullability

## Problem

Domain is currently an EF configuration-only project with one placeholder, Notifications projects are empty placeholders, and public packages have inconsistent Nullable settings.

## Goals

- Expand `Crosscutting.Domain` with minimal reusable domain primitives/base types.
- Preserve `Crosscutting.Notifications` and `Crosscutting.Notifications.Abstractions` as placeholders for future implementation.
- Align Nullable Reference Types on public packages: Common, Application, Api, Cache, Persistence and Persistence.Abstractions.
- Keep the solution build and NuGet package smoke clean.

## Non-goals

- Implement notification infrastructure.
- Publish Domain or Notifications.
- Normalize private/internal Nullable in every project.

## Scenarios

### Domain primitives

- Reusable entity base can expose Id/name lifecycle without assuming persistence framework details.
- EF configuration base remains available and supports custom key property names.

### Notifications

- Placeholder projects remain in solution without public code or package publication.
- No notification workflow or NuGet package is introduced.

### Public NRT

- Public package projects compile with `<Nullable>enable</Nullable>`.
- Public signatures annotate optional vs required reference values.
- No new public API has `null!` or ambiguous nullable contracts unless documented.

## Acceptance criteria

- Public package projects compile with NRT enabled and 0 warnings.
- Domain has at least one useful base primitive/entity type beyond placeholder `Class1`.
- Notifications placeholders remain but have no false package/documentation promises.
- Solution build 0/0.
- Public package pack smoke passes.

## Decisions (approved)

1. Domain primitive: add `EntityBase<TKey>` with generic identity and protected constructors.
2. Identity shape: generic `TKey` constrained to `notnull`; keep EF key customization separate.
3. NRT scope: enable `<Nullable>enable</Nullable>` in Common, Application, Api, Cache, Persistence and Persistence.Abstractions.

## Clarified acceptance

- `EntityBase<TKey>` exposes `Id`, protected construction and identity-based equality semantics.
- The EF `ConfigurationEntityBase<T>` remains compatible and key-property names remain overridable.
- Notifications projects remain in solution as placeholders and do not acquire package publication.
