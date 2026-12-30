---
type: ftd
title: Build and Packaging Hardening
description: Centralizes shared build properties, aligns assembly version with the release tag, and enables package validation.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/build-packaging-hardening
merged: 2026-12-30
---

# Build and Packaging Hardening

## Intent

Make published packages reproducible and verifiable: share common MSBuild properties, keep the compiled assembly version aligned with the NuGet package version, and detect accidental API breaks with NuGet package validation.

## Scope

- Add root `Directory.Build.props` with shared project/package properties.
- Add root `Directory.Build.targets` to pack `LICENSE` and `README.md` for packable projects.
- Mark Tests, Domain, Notifications and Notifications.Abstractions as `IsPackable=false`.
- Enable `TreatWarningsAsErrors=true`.
- Enable `EnablePackageValidation` with baseline `2.0.1`.
- Pass the calculated release version to both build and pack in all six release workflows.
- Preserve existing deliberate package pins and public behavior.

## Non-goals

- No package dependency upgrades.
- No target framework change.
- No code or API changes.
- No repo-wide formatting sweep.
- No changes to workflow names (NuGet Trusted Publishing policies are keyed by file name).

## Checklist

- [x] `Directory.Build.props` and `Directory.Build.targets` created.
- [x] Shared properties removed from individual `.csproj` files.
- [x] Non-published projects marked `IsPackable=false`.
- [x] `TreatWarningsAsErrors=true` passes.
- [x] Package validation with baseline `2.0.1` succeeds.
- [x] Release workflows pass the same `Version` to build and pack.
- [x] Restore/build/test succeed with 0 warnings and 0 errors.
- [x] Pack smoke produces all six packages with matching assembly and package versions.

## Evidence

- `dotnet build Crosscutting.sln -c Release`: 0 warnings, 0 errors with `TreatWarningsAsErrors=true`.
- `dotnet test Crosscutting.sln -c Release --no-restore`: 16 passed, 1 Redis container test skipped locally without Docker.
- All six publishable projects packed with `-p:Version=2.0.1.0` against `PackageValidationBaselineVersion=2.0.1` without validation errors.
- Built `Crosscutting.Common.dll` inside `ang-Crosscutting.Common.2.0.1.nupkg` reports assembly version `2.0.1.0` and informational version `2.0.1.0+<commit>`.
- All six release workflows compute the version before build and pass the same `-p:Version` to build and pack, with `ContinuousIntegrationBuild=true`.
- Non-published projects (`Crosscutting.Tests`, `Crosscutting.Domain`, `Crosscutting.Notifications`, `Crosscutting.Notifications.Abstractions`) are `IsPackable=false`.

## Next step
Fusionado en main el 2026-12-30 (a3c71a0).
