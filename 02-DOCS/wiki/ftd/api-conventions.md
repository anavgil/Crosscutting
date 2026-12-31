---
type: ftd
title: API Conventions for Paging, Filtering and Responses
description: Adds reusable paging validation, query parsing and response envelopes on existing Application types.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: feat/api-conventions
merged: 2026-12-31
merged_by: Alberto Navarro Gil
---

# API Conventions for Paging, Filtering and Responses

## Intent

Provide consistent API conventions for page validation, page metadata, sorting/filtering parsing and response envelopes while reusing the existing `PagedResult`, `ApiPagedRequest`, `ApiResponseBase` and versioning setup.

## Scope

- Add `ApiPagingOptions` (default page size 20, max page size 100) and `ApiPagingOptionsValidator`.
- Add `ApiPagedRequestValidator` enforcing `Index >= 1` and `PageSize` between `1` and `MaxPageSize`.
- Add `PagedResult<T>.Create(items, pageNumber, pageSize, totalCount)` with computed metadata and argument validation.
- Add `ApiResponses` factories for success/failure/scalar/paged envelopes.
- Add `ApiQueryConventions` with standard parameter names and whitelist-based `sort`/`filter` parsers.
- Add tests and a README section with a complete minimal API endpoint example.

## Non-goals

- No new API versioning scheme; existing versioning support is reused.
- No queryable/specification translation for sort/filter tokens; consumers map parsed fields to their own queries.
- No changes to public `PagedResult<T>`, `ApiPagedRequest`, `ApiResponseBase*` or `IQueryBus` contracts beyond the additive factory.
- No dependency on ASP.NET Core in `Crosscutting.Application`.

## Checklist

- [x] Paging options and validators implemented.
- [x] `PagedResult<T>.Create` metadata helper implemented.
- [x] Response envelope factories implemented.
- [x] Sort/filter whitelist parsers implemented.
- [x] README complete endpoint example and CHANGELOG updated.
- [x] Tests added and passing.
- [x] Format, Release build, vulnerability audit and pack validation pass.

## Evidence

- Added `Crosscutting.Base/Messages/Base/ApiPagingOptions.cs`, `ApiQueryConventions.cs`, `ApiResponses.cs`.
- Added `Crosscutting.Base/Validations/ApiPagingOptionsValidator.cs` and `ApiPagedRequestValidator.cs`.
- Updated `Crosscutting.Base/Dtos/PagedResult.cs` with `Create`.
- Added `Crosscutting.Tests/ApiConventionsTests.cs` covering paging metadata/validation, response envelopes, sort/filter parsing, option validation and the endpoint handler pattern.
- Format verification exit 0.
- Release build 0 warnings / 0 errors.
- Tests: 80 passed, 1 Redis Testcontainer skipped locally without Docker.
- Vulnerability audit clean for all 8 projects.
- Pack of all 7 packages passed package validation against baseline `2.1.0`.

## Next step
Fusionado en main el 2026-12-31 (7d4105f).
