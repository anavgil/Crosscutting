---
type: ftd
title: Release v2.0.2.0
description: Prepares and publishes patch release v2.0.2.0 (NuGet 2.0.2) for the six ang-Crosscutting packages.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: release/v2.0.2.0
merged: 2026-12-30
---

# Release v2.0.2.0

## Intent

Publish a patch release of the six `ang-Crosscutting.*` packages with the build, CI, formatting, documentation, metadata, `.slnx`, and cleanup changes accumulated since `2.0.1`.

## Scope

- Move `[Unreleased]` entries in `CHANGELOG.md` to `[2.0.2] - 2026-12-30` and add a fresh empty `[Unreleased]` section.
- Keep `PackageValidationBaselineVersion=2.0.1` during this release; bump it to `2.0.2` only after the new packages are available on NuGet.
- Open a release-preparation PR from `release/v2.0.2.0`.
- After merge, tag `main` as `v2.0.2.0` and push the tag.
- Verify all six package workflows succeed and NuGet serves `2.0.2` for all six package IDs.

## Non-goals

- No code, API, or dependency changes.
- No change to the six workflow file names (Trusted Publishing policies depend on them).
- No package publishing outside the `v*` tag flow.

## Checklist

- [x] `CHANGELOG.md` prepared for `2.0.2`.
- [x] FTD created in `02-DOCS/wiki/ftd/release-v2.0.2.0.md`.
- [x] Local gates pass with version `2.0.2.0`.
- [x] Release PR merged.
- [x] Tag `v2.0.2.0` created and pushed on `main`.
- [x] Six release workflows succeed.
- [x] NuGet `2.0.2` confirmed for all six packages.
- [x] Post-release PR bumps `PackageValidationBaselineVersion` to `2.0.2`.

## Evidence

- Local format gate with `Crosscutting.slnx`: exit 0.
- Release build: 0 warnings, 0 errors.
- Tests: 16 passed, 1 Redis container test skipped locally without Docker.
- Pack smoke with `-p:Version=2.0.2.0`: all 6 packages created as `2.0.2` and package validation against baseline `2.0.1` passed.
- Inspected `ang-Crosscutting.Common.2.0.2.nupkg`: nuspec version `2.0.2`, authors `anavgil`, release notes set; DLL assembly version `2.0.2.0`.
- Release PR merged into `main` at `26ef7a0`; annotated tag `v2.0.2.0` created and pushed.
- All 6 tag-triggered workflows (`Crosscutting-Common`, `Crosscutting-Application`, `Crosscutting-Api`, `Crosscutting-Cache`, `Crosscutting-Persistence`, `Crosscutting-Persistence-Abstractions`) completed with `success`.
- NuGet flat-container confirmed version `2.0.2` for all six package IDs.
- Post-release baseline bump (`PackageValidationBaselineVersion=2.0.2`): restore downloaded the published `2.0.2` baseline packages; Release build 0 warnings/0 errors; tests 16 passed/1 skipped; format gate exit 0; `dotnet pack -p:Version=2.0.2.0` produced all 6 packages and passed package validation against baseline `2.0.2`.

## Next step
Merge the post-release baseline-bump PR from `chore/post-release-2.0.2`.
