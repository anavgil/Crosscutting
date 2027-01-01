---
type: ftd
title: Documentation Sync after 3.0.0
description: Aligns README, AGENTS, CHANGELOG and roadmap with the 3.0.0 Redis namespace release and restored package validation.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: docs/sync-after-3.0.0
---

# Documentation Sync after 3.0.0

## Intent

Make consumer and contributor documentation match the current repository state
after the 3.0.0 release: corrected Redis namespace, re-enabled package
validation with baseline 3.0.0, published release history and roadmap status.

## Scope

- `CHANGELOG.md`: split the accumulated `Unreleased` entries into `3.0.0`,
  `2.1.4`, `2.1.2` and `2.1.1` release sections and leave only the
  post-3.0.0 package validation restore in `Unreleased`.
- `AGENTS.md`: update the validation baseline to `3.0.0`, note validation is
  enabled for all eight packages including `Application.Caching`, and record
  the removed misspelled Redis namespace.
- `README.md`: remove stale EF Core 8 and 2.x references, document the Redis
  settings namespace and the `3.0.0` package validation baseline.
- Roadmap: update package and baseline state; mark R1–R11 delivered and R12
  pending analysis.

## Checklist

- [x] `CHANGELOG.md` has sections for 2.1.1, 2.1.2, 2.1.4 and 3.0.0.
- [x] `AGENTS.md` reflects baseline `3.0.0` and enabled validation everywhere.
- [x] `README.md` reflects the corrected Redis namespace and current baseline.
- [x] Roadmap reflects the 3.0.0 package and baseline state.
- [x] Wiki index and log updated.

## Evidence

- Documentation-only change; no source code or published API is affected.
- Build, format and test gates remain unchanged from `main`.
