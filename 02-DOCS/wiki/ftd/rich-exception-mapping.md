---
type: ftd
title: Rich Exception Mapping and ProblemDetails
description: Adds domain-neutral HTTP exceptions and a shared ProblemDetails mapper for consistent API errors.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/rich-exception-mapping
merged: 2026-12-30
merged_by: Alberto Navarro Gil
---

# Rich Exception Mapping and ProblemDetails

## Intent

Provide predictable HTTP status codes and structured ProblemDetails responses across the exception handlers while keeping domain-neutral exception types reusable outside ASP.NET Core.

## Scope

- Add `NotFoundException`, `ConflictException`, `ForbiddenException` and `UnauthorizedException` in `Croscutting.Common.Exceptions`.
- Add public `ExceptionProblemDetailsMapper` in `Crosscutting.Api.Middlewares`.
- Map validation, bad request, authorization, not-found, conflict and unknown exceptions consistently.
- Include structured validation items and `correlationId`/`traceId` extensions.
- Use the shared mapper from `CustomExceptionHandler` and `GlobalExceptionHandler`.
- Add direct mapper tests and document the public behavior.

## Status mapping

| Exception | HTTP status |
|---|---:|
| `BadHttpRequestException`, `ArgumentException` | 400 |
| `CustomValidationException` | 400 |
| `UnauthorizedException` | 401 |
| `ForbiddenException` | 403 |
| `NotFoundException` | 404 |
| `ConflictException`, `InvalidOperationException` | 409 |
| Unknown exceptions | 500 |

## Non-goals

- No inner exception/message/stack trace disclosure in HTTP responses.
- No framework-specific exception types in `Crosscutting.Common` beyond the existing validation primitive.
- No status change for application behavior not covered by an exception type.

## Checklist

- [x] Public domain-neutral exception types implemented.
- [x] Shared ProblemDetails mapper implemented.
- [x] Both exception handlers use the mapper.
- [x] Structured validation and correlation/trace metadata covered.
- [x] README and CHANGELOG updated.
- [x] Unit tests added and passing.
- [x] Format, Release build, vulnerability audit and pack validation pass.

## Evidence

- Added four exception types in `Croscutting.Common/Exceptions`.
- Added `Crosscutting.Api/Middlewares/ExceptionProblemDetailsMapper.cs` with a public status/title/type/Instance mapping API.
- Validation responses expose `errors` with `Property`, `Error` and `Severity` without leaking inner exception details.
- Both handlers use `ExceptionProblemDetailsMapper`; the active correlation ID and HTTP trace identifier are included in ProblemDetails.
- Tests cover 400, 401, 403, 404, 409 and 500 mappings, validation fields and metadata.
- Format verification exit 0.
- Release build 0 warnings / 0 errors.
- Tests: 62 passed, 1 Redis Testcontainer skipped locally without Docker.

## Next step
Fusionado en main el 2026-12-30 (a91b856).
