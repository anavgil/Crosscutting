---
type: ftd
title: Redis Namespace Correction
description: Replaces the Croscutting Redis namespace typo with the consistent Crosscutting namespace.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: maintenance/namespace-redis-correction
---

# Redis Namespace Correction

## Intent

Remove the typo `Croscutting.Common.Configurations.Redis` and standardize Redis configuration types under `Crosscutting.Common.Configurations.Redis`.

## Scope

- Rename the namespace in `RedisSettingsBinder`.
- Update references in Cache and tests.
- Run build, format and tests.
- Update CHANGELOG and wiki.

## Non-goals

- No compatibility alias for the misspelled namespace.
- No changes to Redis behavior or package pins.

## Checklist

- [x] Corrected `RedisSettingsBinder` namespace.
- [x] Updated Cache and test references.
- [x] Verified no source reference remains for the typo.
- [x] Build, format and tests pass.
- [x] CHANGELOG and wiki updated.

## Evidence

- `RedisSettingsBinder` now declares `Crosscutting.Common.Configurations.Redis`.
- Cache DI and validator consume the corrected namespace.
- Release build 0 warnings/0 errors.
- Format verification passes.
- Tests: 138 passed, 2 Redis container tests skipped locally.
