---
type: plan
status: completed
feature: P2 Cache Configuration
spec: spec-p2-cache.md
version: 0.1.0
---

# Plan: P2 Cache Configuration

## 1. Options binding

### Files

- `Croscutting.Common/Configurations/Redis/RedisSettingsBinder.cs`
- `Croscutting.Common/Configurations/Redis/RedisOptionsSettingsSetup.cs`
- `Crosscutting.Cache/DependencyInjection/ServiceCollectionExtensions.cs`
- `Crosscutting.Cache/Options/RedisCacheOptionsValidator.cs`

### Implementation

- Extend `RedisSettingsBinder` with clear properties and documentation.
- Add `IValidateOptions<RedisSettingsBinder>`: when `UseRedis=true`, `RedisConnectionString` must be non-empty.
- Add overload:
  - `AddCache(IConfiguration configuration)` binding section `redis`.
- Add overload:
  - `AddCache(Action<RedisSettingsBinder> configure)`.
- Remove `AddCache(IOptions<RedisSettingsBinder>)`.

## 2. Hybrid Cache registration

- Preserve memory fallback through `AddDistributedMemoryCache`.
- Preserve Redis distributed cache through `AddStackExchangeRedisCache`.
- Register `AddHybridCache` after distributed/memory provider registration.
- Register `ICacheService` once via `TryAddSingleton`.

## 3. Validation timing

- For Redis mode, validate options before configuring `ConfigurationOptions`.
- Use clear `OptionsValidationException` messages.
- For memory mode, do not require Redis connection string.

## 4. Verification

- Solution build 0/0.
- Memory cache consumer smoke.
- IConfiguration overload smoke.
- Action overload smoke.
- Redis enabled/missing connection string smoke fail-fast.
- Pack/cache package smoke.

## 5. Documentation

- Update README cache section.
- Update AGENTS cache rules.
