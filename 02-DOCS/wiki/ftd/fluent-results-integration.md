---
type: ftd
title: FluentResults Integration
description: Adds compatible Result pattern support for application commands and queries with stable HTTP mapping.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/fluent-results-integration
---

# FluentResults Integration

## Intent

Provide first-class, backward-compatible support for FluentResults in `ang-Crosscutting.Application` and API mapping. Existing bus contracts remain intact; consumers may return `Result`/`Result<T>` from handlers while Crosscutting keeps validation, transactional behavior and HTTP ProblemDetails coherent.

## Scope

- Add typed application errors for not found, conflict, forbidden, unauthorized, validation and unavailable cases.
- Extend response mapping to preserve FluentResults reasons and typed error metadata.
- Support FluentResults responses in validation pipeline behavior without breaking scalar/object responses.
- Add public HTTP mapping helpers so API handlers can convert `IResult`/`IResult<T>` consistently.
- Preserve existing APIs and exception behavior for consumers that do not use FluentResults.
- Add tests, README, CHANGELOG, AGENTS and wiki updates.

## Non-goals

- No removal or rename of existing bus, DTO or exception APIs.
- No mandatory adoption in existing handlers.
- No MediatR license or engine replacement.
- No package publication or tag creation.

## Checklist

- [x] Typed Result errors and HTTP metadata implemented.
- [x] Validation can produce Result failures for Result/Result<T> responses.
- [x] API mapping added without changing existing mappers.
- [x] Existing and new tests pass.
- [x] README, CHANGELOG, AGENTS and wiki updated.

## Evidence

- Added typed result errors in `Croscutting.Common/Results/ResultErrors.cs`.
- Added `FluentResultsProblemDetailsMapper` for status 400/401/403/404/409/503 and validation metadata.
- Updated `ValidationPipelineBehavior` to return `Result`/`Result<T>` validation failures while preserving `CustomValidationException` for ordinary response types.
- Added `FluentResultsTests` covering `Result`, `Result<T>`, typed status mapping and validation metadata.
- Release build and 138-test suite pass; 2 Redis container tests are skipped locally without Docker.
