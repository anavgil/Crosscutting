---
type: ftd
title: Enable Package Validation at 3.0.0
description: Restores package validation and establishes 3.0.0 as the compatibility baseline.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: maintenance/enable-package-validation-3.0
---

# Enable Package Validation at 3.0.0

## Intent

Restore NuGet API package validation after 3.0.0 publication and use 3.0.0 as the baseline for future releases.

## Scope

- Set `EnablePackageValidation=true` globally.
- Set `PackageValidationBaselineVersion=3.0.0`.
- Re-enable validation for `Crosscutting.Application.Caching` now that 3.0.0 exists.
- Run build, format, tests and pack validation.

## Evidence

- Build and format pass.
- Tests: 138 passed, 2 Redis container tests skipped locally.
- Pack of all 8 packages with version 3.0.1 against baseline 3.0.0 passes, including `ang-Crosscutting.Application.Caching` after downloading the baseline package.

## Non-goals

- No API suppression file.
- No package publication or tag creation.
