---
type: ftd
title: Solution .slnx Migration
description: Migrates Crosscutting.sln to the XML-based Crosscutting.slnx format and updates workflows and docs.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/slnx-migration
merged: 2026-12-30
---

# Solution .slnx Migration

## Intent

Replace the legacy `Crosscutting.sln` with the modern XML-based `Crosscutting.slnx` solution format supported by the .NET 10 SDK.

## Scope

- Generate `Crosscutting.slnx` with `dotnet sln Crosscutting.sln migrate Crosscutting.sln`.
- Remove `Crosscutting.sln`.
- Update all active workflow commands and docs (`README.md`, `AGENTS.md`, `CONTRIBUTING.md`) from `Crosscutting.sln` to `Crosscutting.slnx`.
- Include `*.slnx` in `.gitattributes` and `.editorconfig` XML formatting rules.
- Verify restore, format, build, test, vulnerability audit and package validation using `Crosscutting.slnx`.

## Non-goals

- No project, package, code, or workflow name changes.
- No change to the six NuGet Trusted Publishing workflows beyond the solution file path.
- Historical FTD/spec documents under `02-DOCS/` keep their original commands as records.

## Checklist

- [x] `Crosscutting.slnx` generated with all 8 projects.
- [x] `Crosscutting.sln` removed.
- [x] Active workflow and documentation references updated.
- [x] `.gitattributes` and `.editorconfig` updated for `.slnx`.
- [x] Restore/build/test/format/audit/pack pass with `Crosscutting.slnx`.

## Evidence

- `dotnet sln Crosscutting.slnx list` lists all 8 projects.
- `dotnet restore Crosscutting.slnx` succeeded.
- `dotnet format Crosscutting.slnx --verify-no-changes --no-restore` exits 0.
- `dotnet build Crosscutting.slnx -c Release --no-restore`: 0 warnings, 0 errors.
- `dotnet test Crosscutting.slnx -c Release --no-build --no-restore`: 16 passed, 1 Redis container test skipped locally without Docker.
- `dotnet list Crosscutting.slnx package --vulnerable --include-transitive`: all 8 projects clean.
- `dotnet pack Crosscutting.slnx -c Release --no-build --no-restore -p:Version=2.0.1.0`: all 6 packages created and validated.
- All active workflow/document references updated; `Crosscutting.sln` removed.

## Next step
Fusionado en main el 2026-12-30 (e91a683).
