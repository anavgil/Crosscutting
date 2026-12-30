---
type: ftd
title: Release v2.1.0.0
description: Prepares and publishes minor release v2.1.0.0 (NuGet 2.1.0) for the seven ang-Crosscutting packages, including the new Domain package.
status: in-progress
lane: ftd
author: Alberto Navarro Gil
branch: release/v2.1.0.0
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
- [ ] Release PR merged.
- [ ] Tag `v2.1.0.0` created and pushed on `main`.
- [ ] Seven release workflows succeed.
- [ ] NuGet `2.1.0` confirmed for all seven packages.
- [ ] Post-release PR bumps `PackageValidationBaselineVersion` to `2.1.0` and re-enables validation for Domain.

## Evidence

- Local format gate with `Crosscutting.slnx`: exit 0.
- Release build with `-p:Version=2.1.0.0`: 0 warnings, 0 errors.
- Tests: 17 passed, 1 Redis container test skipped locally without Docker.
- Vulnerability audit: all 8 projects report no vulnerable packages.
- Pack with `-p:Version=2.1.0.0`: all 7 packages created as NuGet `2.1.0`; nuspec versions confirmed `2.1.0` for Api, Application, Cache, Common, Domain, Persistence and Persistence.Abstractions.
- Wiki index: 34 links for 34 articles; no broken, missing or extra links.

## Next step

Merge release PR from `release/v2.1.0.0`, then tag `main` as `v2.1.0.0` and verify the seven release workflows and NuGet publication.
