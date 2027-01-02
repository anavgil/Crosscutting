# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [3.1.0] - 2027-01-02

### Added

- Configuration-driven JWT/OIDC authentication and claim-based RBAC in `ang-Crosscutting.Api`, enabled only via `Crosscutting:Authentication` and `Crosscutting:Authorization` sections (both disabled by default, Production disabled guard with `AllowDisabledInProduction` explicit opt-out, startup validation and warnings).
- `UseCrosscuttingApiIdentity()` pipeline stage between `UseCrosscuttingApiEarly()` and `UseCrosscuttingApiLate(settings)`, with fail-fast check when authentication is enabled without that stage; `UseCrosscuttingApi(settings)` remains available as a compatibility wrapper.
- Dynamic `permission:<name>` authorization policies with configurable permission claim type (default `permission`), roles/name claim type configuration, and authenticated-only behaviour when authorization is disabled while authentication is enabled.
- `ICurrentUser` and `AnonymousCurrentUser` in `Crosscutting.Common.Identity`; `Crosscutting.Api` registers an HTTP claims implementation when authentication is enabled and the anonymous implementation otherwise.

### Changed

- Re-enabled NuGet package validation for all published packages, including `ang-Crosscutting.Application.Caching`, and bumped `PackageValidationBaselineVersion` from `2.1.0` to `3.0.0` after publishing 3.0.0.

## [3.0.0] - 2027-01-01

### Changed

- Removed the misspelled `Croscutting.Common.Configurations.Redis` namespace and moved `RedisSettingsBinder`, `RedisOptionsSettingsSetup` and Redis Cache overload bindings to `Crosscutting.Common.Configurations.Redis`. This is a deliberate source and binary breaking namespace change.

## [2.1.4] - 2026-12-31

### Added

- Optional backward-compatible FluentResults support: typed application errors in `Crosscutting.Common.Results`, validation failures returned as `Result`/`Result<T>` when those types are used, and `FluentResultsProblemDetailsMapper` for stable HTTP status/ProblemDetails mapping.

### Changed

- Updated Asp.Versioning packages: `Asp.Versioning.Http` `10.2.3` → `10.2.4` and `Asp.Versioning.Mvc.ApiExplorer` `10.2.1` → `10.2.3`.

## [2.1.2] - 2026-12-31

### Fixed

- Startup MediatR contract validation no longer resolves handlers from the root DI provider or instantiates scoped dependencies; command/query and event handlers are validated from `IServiceCollection` descriptors.

## [2.1.1] - 2026-12-31

### Added

- `AggregateRoot<TKey>` and `IDomainEvent` in `ang-Crosscutting.Domain` for aggregates that raise and collect domain events.
- `ValueObject` and `StronglyTypedId<TValue>` domain primitives with component-based equality, ordering, conversion and JSON round-trip support.
- End-to-end correlation IDs in API and application logs, including response/header propagation, Serilog `CorrelationId`, `ProblemDetails.correlationId`, OpenTelemetry trace fallback and opt-in/truncated payload logging.
- Rich HTTP exception mapping with public domain-neutral exceptions (`NotFoundException`, `ConflictException`, `ForbiddenException`, `UnauthorizedException`) and a shared `ExceptionProblemDetailsMapper` for status, title, type, validation fields, correlation ID and trace ID.
- Persistence auditing and soft delete: `IAuditableEntity`, `ISoftDeletable`, `ICurrentUserProvider`, `AuditableEntityInterceptor`, `SoftDeleteInterceptor` and `ModelBuilder.ApplySoftDeleteQueryFilters()` registered through `ConfigurePersistenceLayer`.
- Repository and specification usability: `ExistsAsync`, `AnyAsync`, `CountAsync`, `GetByIdAsync`, `AddRange` and `RemoveRange` extensions; specification criteria composition (`And`, `Or`, `Not`), optional `ISpecificationOrdering<TEntity>` with `ThenBy`/`ThenByDescending`, and validated paging/include handling in `SpecificationBuilder`.
- API conventions for paging, filtering and responses: `ApiPagingOptions` with `ApiPagingOptionsValidator`, `ApiPagedRequestValidator`, `PagedResult<T>.Create`, `ApiResponses` factories and whitelist-based `ApiQueryConventions` parsers for standard `sort`/`filter` query parameters.
- Cache utilities: `CacheKeys`/`CacheKeyBuilder` for tenant-scoped keys and tags, plus `IDistributedLock` with a Redis-backed lease/timeout lock, token-safe idempotent release, cancellation support and explicit `DistributedLockUnavailableException` when Redis is disabled.
- Transactional pipeline behavior: `ITransactionalRequest` opt-in marker, `TransactionalPipelineBehavior` (begin → handler → `CompleteAsync` → commit; rollback on exceptions/cancellation) and `ITransactionalUnitOfWork`/`IUnitOfWorkTransaction` contracts with EF implementation in `UnitOfWork<TContext>`; Application references Persistence.Abstractions without EF types.
- Query caching bridge package `ang-Crosscutting.Application.Caching`: `ICacheableQuery` (key, tags, entry options), `QueryCachingPipelineBehavior` resolving `ICacheService` with cancellation and no caching of failed handlers, plus `ICacheInvalidatingRequest`/`CacheInvalidationPipelineBehavior` for tag invalidation after successful commands.
- Idempotent command handling: `IIdempotencyStore`, `IdempotencyOptions`/`IdempotencyOptionsValidator`, `IIdempotencyScopeProvider` and `IdempotencyMiddleware` (`Idempotency-Key` header, response replay, payload-conflict and concurrent-duplicate `409`, expiry, tenant/user scoping, invalid-key `400`, storage-unavailable `503`) enabled with `GlobalSettings.SetIdempotency()`, plus the cache-backed `CacheIdempotencyStore` registered by `AddCache` and `ServiceUnavailableException` mapped to `503`.
- Split API middleware extensions `UseCrosscuttingApiEarly()` and `UseCrosscuttingApiLate(settings)` for placing routing, CORS, authentication, authorization and antiforgery between the cross-cutting stages; `UseCrosscuttingApi(settings)` remains as a compatibility wrapper.
- Per-context persistence units of work: `IUnitOfWork<TContext>` and `ITransactionalUnitOfWork<TContext>` in `Persistence.Abstractions`, implemented by `UnitOfWork<TContext>` and registered by `ConfigurePersistenceLayer` for single- and multi-context setups.

### Changed

- `AddCrosscuttingApi` no longer calls `AddSerilog()` and does not replace the host `ILoggerFactory`; configure Serilog in the host (`UseCrosscuttingLogging()`/`UseSerilog(...)`). `UseCrosscuttingApiEarly()` registers Serilog request logging only when Serilog's `DiagnosticContext` is present.
- Query caching and cache invalidation behaviors are inserted between logging and transactional behavior (`Validation → Logging → QueryCaching → CacheInvalidation → Transactional → handler`), so cache hits skip transactions and invalidation runs only after a successful commit. `AddApplicationCaching()` throws a clear `InvalidOperationException` when called before `AddApplicationCrosscutting(...)`.
- Multi-context `ConfigurePersistenceLayer` overloads no longer register duplicate non-generic `IUnitOfWork`/`ITransactionalUnitOfWork` descriptors; typed per-context registrations are used and the non-generic aliases deterministically point to the first configured context.

### Fixed

- Security headers and the correlation ID header are preserved on exception-handled responses (re-applied on response start and before completion) and cover short-circuited responses such as idempotency validation errors, rate limiter `429`, health checks and ProblemDetails errors.
- `CustomExceptionHandler` now sets the HTTP response status code from the mapped `ProblemDetails`, so domain-neutral exceptions return their mapped status (for example `404` instead of `500`).
- Middleware ordering keeps correlation, security headers and exception handling before routing/CORS/authentication/authorization, and idempotency, rate limiting and health checks after them; rate limiting runs after routing.

## [2.1.0] - 2026-12-30

### Added

- Published `ang-Crosscutting.Domain` as a standalone package for identity-based domain entities and future pure domain primitives.
- Added the `Crosscutting-Domain` release workflow.

### Changed

- Moved `ConfigurationEntityBase<T>` from `Crosscutting.Domain` to `Crosscutting.Persistence` (`Crosscutting.Persistence.Configurations`) so the Domain package has no EF Core dependency.

## [2.0.2] - 2026-12-30

### Added

- Central Package Management via root `Directory.Packages.props`; package versions are declared only there.
- Shared build and packaging settings in `Directory.Build.props` and `Directory.Build.targets`, including `TreatWarningsAsErrors`, SourceLink metadata, and NuGet package validation against baseline `2.0.1`.
- Pull-request validation workflow `.github/workflows/ci.yml` with format check, tests, coverage collection (20% line floor), vulnerable-package audit, and package validation.
- `CHANGELOG.md`, `SECURITY.md`, and `CONTRIBUTING.md`.
- NuGet package metadata: central `Authors` and `PackageReleaseNotes`, plus per-package `PackageTags`.

### Changed

- Updated MSTest from `4.0.1` to `4.5.3`.
- Release workflows now pass the tag-derived `Version` to both build and pack so the assembly version inside each package matches the package version.
- Added `.editorconfig` and `.gitattributes`; cleaned the formatting baseline and removed UTF-8 BOMs from tracked source, project, and solution files.
- Migrated the solution file from `Crosscutting.sln` to `Crosscutting.slnx` and updated workflows and documentation.
- Removed the empty `Crosscutting.Notifications` and `Crosscutting.Notifications.Abstractions` placeholder projects and the unused `GitAction-pipeline.yml` file.

## [2.0.1] - 2026-12-29

### Added

- Integrated MSTest test project covering API configuration, cache, persistence, messaging, and domain identity; CI runs tests before packaging.
- `EntityBase<TKey>` for identity-based domain entity equality.

### Changed

- Hardened API registration: configurable CORS allowlist and security headers, fail-fast OpenTelemetry validation, and removal of EF8/HealthChecks UI storage while preserving `/health`.
- Hardened persistence: rollback reloads tracked modified/deleted entities and detaches added entities; DI owns `DbContext` lifetime; raw SQL is restricted to `FormattableString`.
- Added startup validation for MediatR message/handler contracts while keeping `ICommandBus`, `IQueryBus`, and `IEventBus` as the application-facing API.
- Cache registration validates Redis settings and supports `IConfiguration` and `Action<RedisSettingsBinder>` overloads with memory fallback.
- Aligned nullable reference types across published packages.

## [2.0.0] - 2026-12-27

### Changed

- Migrated the solution to .NET 10 and reorganized the codebase into modular NuGet packages published as `ang-Crosscutting.*`.
- Decoupled application dispatch behind `ICommandBus`, `IQueryBus`, and `IEventBus` with MediatR as the internal engine.

[Unreleased]: https://github.com/anavgil/Crosscutting/compare/v3.1.0.0...HEAD
[3.1.0]: https://github.com/anavgil/Crosscutting/compare/v3.0.0.0...v3.1.0.0
[3.0.0]: https://github.com/anavgil/Crosscutting/compare/v2.1.4.0...v3.0.0.0
[2.1.4]: https://github.com/anavgil/Crosscutting/compare/v2.1.2.0...v2.1.4.0
[2.1.2]: https://github.com/anavgil/Crosscutting/compare/v2.1.1.0...v2.1.2.0
[2.1.1]: https://github.com/anavgil/Crosscutting/compare/v2.1.0.0...v2.1.1.0
[2.1.0]: https://github.com/anavgil/Crosscutting/compare/v2.0.2.0...v2.1.0.0
[2.0.2]: https://github.com/anavgil/Crosscutting/compare/v2.0.1.0...v2.0.2.0
[2.0.1]: https://github.com/anavgil/Crosscutting/compare/v2.0.0.0...v2.0.1.0
[2.0.0]: https://github.com/anavgil/Crosscutting/releases/tag/v2.0.0.0
