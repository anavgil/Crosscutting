---
type: ftd
title: Release v3.1.0.0
description: Prepares and publishes minor release v3.1.0.0 (NuGet 3.1.0) for the eight ang-Crosscutting packages with configurable authentication and authorization.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: release/v3.1.0.0
merged: 2027-01-02
merged_by: Alberto Navarro Gil
---

# Release v3.1.0.0

## Intent

Publish a minor release of the eight `ang-Crosscutting.*` packages with configuration-driven JWT/OIDC authentication and claim-based RBAC authorization, plus the package-validation restoration carried in the same changelog block.

## Scope

- Move `[Unreleased]` entries in `CHANGELOG.md` to `[3.1.0] - 2027-01-02` and add a fresh empty `[Unreleased]` section.
- Keep `PackageValidationBaselineVersion=3.0.0` during this release; bump it to `3.1.0` only after the new packages are available on NuGet.
- Open a release-preparation PR from `release/v3.1.0.0`.
- After merge, tag `main` as `v3.1.0.0` and push the tag.
- Verify all eight package workflows succeed and NuGet serves `3.1.0` for all eight package IDs.

## Non-goals

- No code, API, or dependency changes in the release PR beyond `CHANGELOG.md` and wiki records.
- No change to the workflow file names (Trusted Publishing policies depend on them).
- No package publishing outside the `v*` tag flow.

## Checklist

- [x] `CHANGELOG.md` prepared for `3.1.0`.
- [x] FTD created in `02-DOCS/wiki/ftd/release-v3.1.0.0.md`.
- [x] Local gates pass with version `3.1.0.0`.
- [x] Release PR merged.
- [x] Tag `v3.1.0.0` created and pushed on `main`.
- [x] Eight release workflows succeed.
- [x] NuGet `3.1.0` confirmed for all eight packages.
- [x] Post-release PR bumps `PackageValidationBaselineVersion` to `3.1.0` and closes the release record.

## Evidence

- Local format gate with `Crosscutting.slnx`: exit 0.
- Release build with `-p:Version=3.1.0.0`: 0 warnings, 0 errors.
- Tests: 166 passed, 2 Redis container tests inconclusive locally without Docker.
- Vulnerability audit: all 9 projects report no vulnerable packages.
- Pack with `-p:Version=3.1.0.0`: all 8 packages created as NuGet `3.1.0` and passed package validation against baseline `3.0.0`; nuspec versions confirmed `3.1.0` for all eight package IDs.
- Release PR #70 merged into `main` at `abb30ff`; annotated tag `v3.1.0.0` created and pushed.
- All 8 tag-triggered workflows (`Crosscutting-Common`, `Crosscutting-Application`, `Crosscutting-Api`, `Crosscutting-Cache`, `Crosscutting-Persistence`, `Crosscutting-Persistence-Abstractions`, `Crosscutting-Domain`, `Crosscutting-Application-Caching`) completed with `success`.
- NuGet flat-container confirmed `3.1.0` for all eight package IDs.
- Post-release baseline bump (`PackageValidationBaselineVersion=3.1.0`): restore/build/format/tests/pack validated against the published `3.1.0` baseline.

## Next step
Release complete.
