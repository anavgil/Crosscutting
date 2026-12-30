---
type: ftd
title: Central Package Management
description: Migrates package versions to Directory.Packages.props without changing runtime behavior.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/mstest-editorconfig
merged: 2026-12-29
---

# Central Package Management

## Intent

Move NuGet package versions into one root `Directory.Packages.props` file so project `.csproj` files no longer maintain duplicate version values.

## Scope

- Create `Directory.Packages.props`.
- Remove `Version` attributes from `<PackageReference>` elements.
- Preserve every deliberate package pin.
- Preserve 0-warning/0-error build and test behavior.
- Preserve package pack smoke behavior.

## Non-goals

- No NuGet package upgrade beyond versions already in use.
- No target framework change.
- No MediatR upgrade.
- No package behavior or public API change.

## Checklist

- [x] Directory.Packages.props created.
- [x] PackageReference versions removed from project files.
- [x] Platform pins preserved.
- [x] Vulnerability override pins preserved.
- [x] dotnet restore succeeds.
- [x] dotnet build Release succeeds 0/0.
- [x] dotnet test Release succeeds.
- [x] Public package pack smoke succeeds.

## Evidence

- `dotnet restore Crosscutting.sln` succeeded.
- `dotnet build Crosscutting.sln -c Release` returned 0 warnings and 0 errors.
- `dotnet test Crosscutting.sln -c Release --no-restore` returned 16 passed and 1 Docker-dependent test skipped locally.
- Pack smoke created all 6 `ang-*` packages under `/tmp/opencode/cpm-pack/`.
- 34 `PackageVersion` entries are centralized in `Directory.Packages.props`.
- No `.csproj` package reference retains a `Version=` attribute.
- MSTest package asset resolved to `4.5.3`.
- `dotnet format --verify-no-changes` reports existing repository-wide charset/whitespace/import violations; no automatic formatting sweep was performed and no format gate was enabled yet.

## Next step
Fusionado en main el 2026-12-29 (691e8c5).
