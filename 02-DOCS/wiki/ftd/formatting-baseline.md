---
type: ftd
title: Formatting Baseline and Git Attributes
description: Cleans the existing formatting baseline and enables a dotnet format verification gate in CI.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/formatting-baseline
merged: 2026-12-30
---

# Formatting Baseline and Git Attributes

## Intent

Bring the repository to a clean `dotnet format --verify-no-changes` baseline so formatting can be gated in CI, and normalize text/line-ending handling with `.gitattributes`.

## Scope

- Add `.gitattributes` to normalize text files to LF and mark binary assets.
- Align `.editorconfig` `.sln` line endings with the repository (LF).
- Apply `dotnet format` to fix existing whitespace, imports, final-newline and charset violations.
- Remove UTF-8 BOMs from tracked source, project and solution files.
- Add `dotnet format --verify-no-changes --no-restore` to the pull-request CI workflow.

## Non-goals

- No behavioral code changes.
- No dependency upgrades.
- No change to formatting rules beyond `.sln` line endings and the existing `.editorconfig`.
- No workflow renaming or release workflow changes.

## Checklist

- [x] `.gitattributes` created.
- [x] `.editorconfig` aligned for `.sln` line endings.
- [x] `dotnet format Crosscutting.sln` applied and reviewed (formatting/imports only).
- [x] UTF-8 BOMs removed from tracked source/project/solution files.
- [x] `dotnet format --verify-no-changes --no-restore` passes.
- [x] Format verification gate added to `ci.yml`.
- [x] Build Release and tests still pass with 0 warnings and 0 errors.

## Evidence

- Before cleanup, `dotnet format --verify-no-changes` reported 78 issues: 46 `CHARSET`, 20 `WHITESPACE`, 10 `IMPORTS` and 2 `FINALNEWLINE`.
- `dotnet format Crosscutting.sln` fixed the source formatting; the resulting diff was reviewed as formatting/import-order only.
- Removed UTF-8 BOMs from all tracked `.cs`, `.csproj`, `.sln` files (46 `.cs`, 2 `.csproj`, 1 `.sln`).
- `dotnet format Crosscutting.sln --verify-no-changes --no-restore` now exits 0.
- `dotnet build Crosscutting.sln -c Release --no-restore`: 0 warnings, 0 errors.
- `dotnet test Crosscutting.sln -c Release --no-build --no-restore`: 16 passed, 1 Redis container test skipped locally without Docker.
- `ci.yml` includes the format verification step and valid YAML.

## Next step
Fusionado en main el 2026-12-30 (8a383ec).
