---
type: ftd
title: Release v2.1.0.0
description: Prepares and publishes minor release v2.1.0.0 (NuGet 2.1.0) for the seven ang-Crosscutting packages, including the new Domain package.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: release/v2.1.0.0
merged: 2026-12-30
merged_by: Alberto Navarro Gil
---

# Release v2.1.0.0

## Intent

Publish a minor release of the seven `ang-Crosscutting.*` packages with the new standalone Domain package and the EF configuration base moved to Persistence.

## Scope

- Move `[Unreleased]` entries in `CHANGELOG.md` to `[2.1.0] - 2026-12-30` and add a fresh empty `[Unreleased]` section.
- Keep `PackageValidationBaselineVersion=2.0.2` during this release; bump it to `2.1.0` only after the new packages are available on NuGet.
- Keep `EnablePackageValidation=false` on `Crosscutting.Domain` for its first publish; re-enable it after `ang-Crosscutting.Domain` is available on NuGet.
- Open a release-preparation PR from `release/v2.1.0.0`.
- After merge, tag `main` as `v2.1.0.0` and push the tag.
- Verify all seven package workflows succeed (including `Crosscutting-Domain`) and NuGet serves `2.1.0` for all seven package IDs.

## Non-goals

- No code, API, or dependency changes beyond the Domain package work already merged.
- No change to the workflow file names (Trusted Publishing policies depend on them).
- No package publishing outside the `v*` tag flow.

## Checklist

- [x] `CHANGELOG.md` prepared for `2.1.0`.
- [x] FTD created in `02-DOCS/wiki/ftd/release-v2.1.0.0.md`.
- [x] Local gates pass with version `2.1.0.0`.
- [x] Release PR merged.
- [x] Tag `v2.1.0.0` created and pushed on `main`.
- [x] Seven release workflows succeed.
- [x] NuGet `2.1.0` confirmed for all seven packages.
- [x] Post-release PR bumps `PackageValidationBaselineVersion` to `2.1.0` and re-enables validation for Domain.

## Evidence

- Local format gate with `Crosscutting.slnx`: exit 0.
- Release build with `-p:Version=2.1.0.0`: 0 warnings, 0 errors.
- Tests: 17 passed, 1 Redis container test skipped locally without Docker.
- Vulnerability audit: all 8 projects report no vulnerable packages.
- Pack with `-p:Version=2.1.0.0`: all 7 packages created as NuGet `2.1.0`; nuspec versions confirmed `2.1.0` for Api, Application, Cache, Common, Domain, Persistence and Persistence.Abstractions.
- Wiki index: 34 links for 34 articles; no broken, missing or extra links.
- Release PR merged into `main` at `f9c9758`; annotated tag `v2.1.0.0` created and pushed.
- All 7 tag-triggered workflows (`Crosscutting-Common`, `Crosscutting-Application`, `Crosscutting-Api`, `Crosscutting-Cache`, `Crosscutting-Persistence`, `Crosscutting-Persistence-Abstractions`, `Crosscutting-Domain`) completed with `success`.
- NuGet flat-container confirmed version `2.1.0` for all seven package IDs, including the new `ang-crosscutting.domain` (`2.1.0`).
- After the first tag run reported success, NuGet did not show the new versions after ~15 minutes; the tag was re-pushed unchanged, all seven workflows succeeded again, and NuGet indexing eventually exposed `2.1.0` for all seven packages.
- Post-release baseline bump (`PackageValidationBaselineVersion=2.1.0`) and Domain validation re-enabled (`EnablePackageValidation=true`): restore downloaded the published `ang-crosscutting.domain` 2.1.0 baseline; format gate exit 0; Release build 0 warnings/0 errors; tests 17 passed/1 skipped; vulnerability audit clean; `dotnet pack -p:Version=2.1.0.0` produced all 7 packages and passed package validation against baseline `2.1.0`.

## Next step
Merge the post-release baseline-bump PR from `chore/post-release-2.1.0`.
