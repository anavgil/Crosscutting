---
type: ftd
title: Documentation, Metadata and Cleanup
description: Adds changelog/security/contributing docs, enriches NuGet metadata, and removes empty notification placeholders.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/docs-metadata-cleanup
merged: 2026-12-30
---

# Documentation, Metadata and Cleanup

## Intent

Provide contributor and consumer documentation, improve NuGet package metadata, and remove stale empty projects and files.

## Scope

- Add `CHANGELOG.md`, `SECURITY.md`, and `CONTRIBUTING.md`.
- Add central NuGet metadata (`Authors`, `PackageReleaseNotes`) and per-package `PackageTags`.
- Remove empty `Crosscutting.Notifications` and `Crosscutting.Notifications.Abstractions` projects and their solution entries.
- Remove the unused 0-byte `GitAction-pipeline.yml`.
- Update `README.md` and `AGENTS.md` to remove stale Notifications references and document the new docs/CI.

## Non-goals

- No runtime code changes.
- No dependency changes.
- No publishable package additions or removals.
- No workflow renames.

## Checklist

- [x] `CHANGELOG.md` created with `[Unreleased]`, `2.0.1`, and `2.0.0`.
- [x] `SECURITY.md` created with supported versions and private reporting link.
- [x] `CONTRIBUTING.md` created with local gates and package conventions.
- [x] NuGet metadata enriched centrally and with package tags.
- [x] Notifications placeholder projects removed from solution and repository.
- [x] `GitAction-pipeline.yml` removed.
- [x] README and AGENTS stale references updated.
- [x] Restore/build/test/format/package validation pass.

## Evidence

- `Crosscutting.sln` now lists 8 projects (6 published packages + Domain + Tests); both Notifications placeholder projects and `GitAction-pipeline.yml` were removed.
- `dotnet restore Crosscutting.sln` succeeded.
- `dotnet format Crosscutting.sln --verify-no-changes --no-restore` exits 0.
- `dotnet build Crosscutting.sln -c Release --no-restore`: 0 warnings, 0 errors.
- `dotnet test Crosscutting.sln -c Release --no-build --no-restore`: 16 passed, 1 Redis container test skipped locally without Docker.
- `dotnet pack Crosscutting.sln -c Release --no-build --no-restore` produced all 6 packages with package validation passing.
- Inspected `ang-Crosscutting.Api.1.0.0.nupkg` nuspec: `authors=anavgil`, `projectUrl`, `releaseNotes` pointing to CHANGELOG, and `tags` are populated.

## Next step
Fusionado en main el 2026-12-30 (04cbd0a).
