---
type: ftd
title: CI Validation on Pull Requests and Coverage
description: Adds a read-only pull-request validation workflow with tests, coverage, vulnerability audit, and package validation.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/ci-pr-validation
merged: 2026-12-30
---

# CI Validation on Pull Requests and Coverage

## Intent

Validate every pull request before merge without granting publication permissions, and make test coverage visible with a regression floor.

## Scope

- Add `.github/workflows/ci.yml` triggered on `pull_request` to `main` and `workflow_dispatch`.
- Use only `contents: read` permissions (no `id-token: write`, no NuGet publishing).
- Restore, build Release, run tests with `coverlet.collector` coverage, audit vulnerable packages, and validate packages with `dotnet pack`.
- Upload the Cobertura coverage report as a workflow artifact.
- Enforce a 20% line-coverage floor based on the current baseline (~20.8%).
- Add `coverlet.collector` to central package management and the test project.
- Keep the six release workflows and their Trusted Publishing policy names unchanged.

## Non-goals

- No workflow renaming or consolidation of the six release workflows.
- No package publishing from `ci.yml`.
- No new test cases or refactor of the existing test suite.
- No formatting gate (pending the formatting-baseline FTD).

## Checklist

- [x] `ci.yml` created with pull-request trigger and read-only permissions.
- [x] `coverlet.collector` version centralized in `Directory.Packages.props`.
- [x] Coverage collection and artifact upload working.
- [x] Coverage threshold step fails below the floor and passes locally.
- [x] Vulnerability audit runs in CI.
- [x] Package validation pack runs in CI.
- [x] Existing solution build/test still pass with 0 warnings and 0 errors.

## Evidence

- `ci.yml` runs on `pull_request` to `main` and `workflow_dispatch` with `permissions: contents: read`, concurrency cancellation, and NuGet caching keyed by `Directory.Packages.props`.
- Local CI sequence passed: Release build 0 warnings / 0 errors, 16 tests passed (1 Redis container test skipped without Docker), vulnerability audit clean, and 6 packages validated via `dotnet pack`.
- Coverage report produced `coverage.cobertura.xml` with 20.84% line coverage (minimum floor 20%).
- Negative threshold check (99%) failed as expected, proving the gate can fail.
- `coverlet.collector` `10.1.1` is centralized in `Directory.Packages.props` and referenced with `PrivateAssets=all` in `Crosscutting.Tests`.
- Coverage artifact uploaded with `actions/upload-artifact@v7`.

## Next step
Fusionado en main el 2026-12-30 (eed700f).
