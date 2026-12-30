---
type: ftd
title: Release v2.0.2.0
description: Prepares and publishes patch release v2.0.2.0 (NuGet 2.0.2) for the six ang-Crosscutting packages.
status: in-progress
lane: ftd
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
- [ ] Release PR merged.
- [ ] Tag `v2.0.2.0` created and pushed on `main`.
- [ ] Six release workflows succeed.
- [ ] NuGet `2.0.2` confirmed for all six packages.
- [ ] Post-release PR bumps `PackageValidationBaselineVersion` to `2.0.2`.

## Evidence

_Pending verification._

## Next step

Verify locally, push `release/v2.0.2.0`, and open the release PR.
