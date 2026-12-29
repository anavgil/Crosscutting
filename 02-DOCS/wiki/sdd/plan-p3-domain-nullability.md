---
type: plan
status: completed
feature: P3 Domain, Notifications and Nullability
spec: spec-p3-domain-nullability.md
version: 0.1.0
---

# Plan: P3 Domain, Notifications and Nullability

## 1. Domain

- Add `Crosscutting.Domain/Entities/EntityBase.cs`.
- `EntityBase<TKey>` constrained to `notnull`.
- Add protected parameterless and TKey constructors.
- Expose `Id` and identity/equality behavior.
- Keep `ConfigurationEntityBase<T>` as EF configuration infrastructure.

## 2. Notifications

- Keep both Notification projects in solution.
- Do not publish or add package metadata.
- Document placeholders as future extension points only.

## 3. NRT rollout

- Enable `<Nullable>enable</Nullable>` in:
  - Croscutting.Common
  - Crosscutting.Application
  - Crosscutting.Api
  - Crosscutting.Cache
  - Crosscutting.Persistence
  - Crosscutting.Persistence.Abstractions
- Application, Cache and Abstractions already enable; verify and keep.
- Fix public and implementation warnings introduced by NRT.
- Do not normalize Notifications/Domain/other private projects outside scope.

## 4. Verification

- Solution build 0 warnings/0 errors.
- Pack public 6 package projects.
- Test EntityBase equality/identity and EF key configuration smoke.
- Update README/AGENTS solution membership and NRT rules.
