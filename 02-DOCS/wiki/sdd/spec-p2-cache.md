---
type: spec
status: completed
feature: P2 Cache Configuration
version: 1.0.0
---

# Spec: P2 Cache Configuration

## Problem

`AddCache` currently requires a caller-constructed `IOptions<RedisSettingsBinder>` and validates no Redis settings. Invalid or incomplete Redis configuration can fail later, and memory fallback behavior is not strongly described through typed options.

## Goals

- Provide an overload that binds cache settings directly from `IConfiguration`.
- Provide an overload that accepts an explicit `Action<RedisSettingsBinder>`.
- Validate Redis settings fail-fast when Redis is enabled.
- Preserve the in-memory fallback when Redis is disabled.
- Keep the Hybrid Cache API and Redis distributed tier behavior stable.

## Non-goals

- Replace Hybrid Cache.
- Change cache key conventions.
- Add cache metrics or benchmark baselines.
- Change `ICacheService` public methods.

## Scenarios

### Memory fallback

- `UseRedis=false` configures distributed memory and Hybrid Cache.
- Redis connection settings may be omitted in memory mode.

### Redis mode

- `UseRedis=true` requires a non-empty Redis connection string.
- Invalid SSL/instance/password combinations are not silently normalized.
- Redis options are registered only after validation.

### Configuration overload

- `AddCache(IConfiguration)` resolves `RedisSettingsBinder` from a named section.
- `AddCache(Action<RedisSettingsBinder>)` creates typed settings for direct configuration.

## Acceptance criteria

- Redis enabled plus missing connection string fails at startup/options validation.
- Memory fallback works without Redis settings.
- Existing `IOptions<RedisSettingsBinder>` overload remains source-compatible.
- `AddCache(IConfiguration)` and `AddCache(Action<RedisSettingsBinder>)` are available.
- Hybrid Cache stampede and tag behavior remain functional.
- Release build 0/0 and cache consumer smoke pass.

## Decisions (approved)

1. IConfiguration section name: `redis`.
2. Redis validation: when `UseRedis=true`, `RedisConnectionString` must be non-empty. StackExchange.Redis remains responsible for full connection-string parsing.
3. Public API: remove the existing `IOptions<RedisSettingsBinder>` overload and replace it with `IConfiguration` and `Action<RedisSettingsBinder>` overloads.

## Clarified acceptance

- `AddCache(IConfiguration)` binds `redis`.
- `AddCache(Action<RedisSettingsBinder>)` supports direct typed setup.
- Redis mode fails fast with a clear options validation message when the connection string is missing.
- Memory fallback requires no Redis connection string.
