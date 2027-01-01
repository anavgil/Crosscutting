---
type: ftd
title: Redis Namespace Correction
description: Removes the misspelled Redis namespace in a deliberate breaking API cleanup.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: maintenance/namespace-redis-correction
---

# Redis Namespace Correction

## Intent

Expose only `Crosscutting.Common.Configurations.Redis` for Redis settings and remove the public misspelled `Croscutting.Common.Configurations.Redis` namespace.

## Scope

- Move `RedisSettingsBinder` to `Crosscutting.Common.Configurations.Redis`.
- Move `RedisOptionsSettingsSetup` to `Crosscutting.Common.Configurations.Redis`.
- Update Cache DI and Redis validator imports.
- Update Cache tests.
- Update CHANGELOG and wiki.

## Non-goals

- Package validation is temporarily disabled for the intentional 3.0.0 breaking namespace cleanup.
- No compatibility alias or dual namespace.
- Baseline package validation will be restored after 3.0.0 is published and PackageValidationBaselineVersion is bumped.
- No Redis runtime behavior changes beyond namespace/signature migration.

## Checklist

- [x] Legacy namespace removed from source.
- [x] Redis settings and setup use the correct namespace.
- [x] Cache and tests use the correct namespace.
- [x] Build, format and tests pass.

## Evidence

- No source reference remains for `Croscutting.Common.Configurations.Redis`.
- Release build 0 warnings/0 errors.
- Format verification passes.
- Tests: 138 passed, 2 Redis container tests skipped locally.
