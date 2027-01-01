---
type: ftd
title: Redis Namespace Correction
description: Adds the correctly named Redis settings binder while preserving the existing public typo namespace.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: maintenance/namespace-redis-correction
---

# Redis Namespace Correction

## Intent

Expose a correctly namespaced Redis settings binder without breaking package compatibility or existing consumers.

## Scope

- Keep `Croscutting.Common.Configurations.Redis.RedisSettingsBinder` as the baseline-compatible implementation and options type.
- Add `Crosscutting.Common.Configurations.Redis.RedisSettingsBinder` as an additive alias derived from the legacy type.
- Keep `RedisOptionsSettingsSetup` bound to the legacy options type so package baseline compatibility is preserved.
- Run build, format, tests and package API compatibility validation.

## Non-goals

- No removal or rename of the baseline Redis public API.
- No changes to Redis runtime behavior or Cache overload signatures.
- No breaking package validation changes.

## Checklist

- [x] Existing Redis namespace and setup signatures preserved.
- [x] Correctly namespaced RedisSettingsBinder added additively.
- [x] Build, format and tests pass.
- [x] NuGet package API compatibility validation passes.

## Evidence

- Existing type `Croscutting.Common.Configurations.Redis.RedisSettingsBinder` remains the implementation used by DI/options and Cache.
- New type `Crosscutting.Common.Configurations.Redis.RedisSettingsBinder` derives from the legacy type for adoption without an API break.
- `RedisOptionsSettingsSetup` is explicitly bound to the legacy type to preserve baseline package API.
- Release build and 138-test suite pass; 2 Redis container tests are skipped locally.
