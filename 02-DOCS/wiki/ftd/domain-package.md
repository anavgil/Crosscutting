---
type: ftd
title: Domain Package
description: Publishes ang-Crosscutting.Domain as a pure domain package and moves EF configuration support to Persistence.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/domain-package
merged: 2026-12-30
merged_by: Alberto Navarro Gil
---

# Domain Package

## Intent

Expose the domain base types to consumers as a NuGet package while keeping the Domain package free of infrastructure dependencies.

## Scope

- Publish `Crosscutting.Domain` as `ang-Crosscutting.Domain` with package metadata and no EF Core dependency.
- Move `ConfigurationEntityBase<T>` to `Crosscutting.Persistence` under `Crosscutting.Persistence.Configurations`.
- Add `domain.yml` release workflow, following the existing Trusted Publishing pattern.
- Disable package validation baseline only for the first Domain publish; document how to re-enable it.
- Add a test for the moved EF configuration base.
- Update README, AGENTS, CONTRIBUTING, CHANGELOG, wiki index and log.

## Non-goals

- No new domain primitives beyond `EntityBase<TKey>`.
- No reference from existing packages to Domain.
- No package publication or tag creation in this FTD.

## Checklist

- [x] Domain project is packable, dependency-free and has package metadata.
- [x] ConfigurationEntityBase moved to Persistence and covered by tests.
- [x] Domain release workflow added with path trigger.
- [x] Docs, changelog, wiki index/log updated.
- [x] Format, build, tests and pack smoke pass.

## Evidence

- `Crosscutting.Domain` now has `PackageId=ang-Crosscutting.Domain`, title, description, tags and no EF Core package reference; package validation is disabled only for the first publish.
- `ConfigurationEntityBase<T>` moved to `Crosscutting.Persistence/Configurations/ConfigurationEntityBase.cs` with namespace `Crosscutting.Persistence.Configurations`; `Crosscutting.Domain` retains only `EntityBase<TKey>`.
- Added `PersistenceTests.ConfigurationEntityBase_configures_primary_key_and_append_hook`; tests: 17 passed, 1 Redis Testcontainer skipped without Docker.
- Format verification exit 0; Release build 0 warnings / 0 errors; vulnerability audit clean for all 8 projects.
- `dotnet pack Crosscutting.slnx -c Release --no-build --no-restore -p:Version=2.0.2` produced all 7 packages.
- Inspected `ang-Crosscutting.Domain.2.0.2.nupkg`: contains `lib/net10.0/Crosscutting.Domain.dll`, `LICENSE` and `README.md`, with an empty `<dependencies>` group; Domain DLL has `EntityBase` and no `ConfigurationEntityBase`; Persistence DLL has `ConfigurationEntityBase`.
- Added `.github/workflows/domain.yml` (path trigger `Crosscutting.Domain/**`, version/pack/OIDC publish gated by `v*`); all workflow YAML parses.
- Wiki index has 33 links for 33 articles with no broken links; `README.md`, `AGENTS.md`, `CONTRIBUTING.md`, `CHANGELOG.md`, `index.md` and `log.md` updated.
- Before the next tag release, add a NuGet Trusted Publishing policy for workflow file `domain.yml`; re-enable package validation for Domain after its first NuGet publication.

## Next step
Fusionado en main el 2026-12-30 (0ce4dbf).
