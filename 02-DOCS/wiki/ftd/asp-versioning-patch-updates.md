---
type: ftd
title: Asp.Versioning Patch Updates
description: Updates the two Asp.Versioning packages to their latest patch releases.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: maintenance/asp-versioning-patch-updates
---

# Asp.Versioning Patch Updates

## Intent

Update only `Asp.Versioning.Http` and `Asp.Versioning.Mvc.ApiExplorer` to the latest patch-compatible NuGet releases while preserving platform, MediatR and EF pins.

## Scope

- Update `Asp.Versioning.Http` from `10.2.3` to `10.2.4`.
- Update `Asp.Versioning.Mvc.ApiExplorer` from `10.2.1` to `10.2.3`.
- Run Release build, format verify and tests.
- Update CHANGELOG and wiki.

## Non-goals

- No updates to .NET 11 packages or EF 11.
- No MediatR upgrade.
- No Kubernetes package changes beyond existing deliberate pin.
- No package publication or tag creation.

## Checklist

- [x] Update `Asp.Versioning.Http` from `10.2.3` to `10.2.4`.
- [x] Update `Asp.Versioning.Mvc.ApiExplorer` from `10.2.1` to `10.2.3`.
- [x] Run Release build, format verify and tests.
- [x] Update CHANGELOG and wiki.

## Evidence

- Central package versions updated in `Directory.Packages.props`.
- Release restore/build passes with 0 warnings and 0 errors.
- Format verification passes.
- Tests: 138 passed, 2 Redis Testcontainers skipped locally without Docker.
