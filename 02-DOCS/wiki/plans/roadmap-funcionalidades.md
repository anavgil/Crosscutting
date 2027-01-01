---
type: plan
title: Crosscutting Feature Roadmap
description: Phased plan for domain, API, persistence, application, cache and integration capabilities, updated after release 3.0.0.
status: proposed
updated: 2027-01-01
---

# Crosscutting Feature Roadmap

## Purpose

Capture the post-2.1.0 feature ideas in one prioritised plan, with package
ownership, dependencies, compatibility notes and proposed releases. R1–R11
were delivered across releases 2.1.1, 2.1.2, 2.1.4 and 3.0.0; R12 remains
pending detailed analysis.

This is a planning document. Each initiative becomes its own FTD and pull
request when work starts; nothing here changes the current public API by
itself.

## Baseline

- Published packages: `ang-Crosscutting.Common`, `Domain`, `Application`,
  `Application.Caching`, `Api`, `Cache`, `Persistence` and
  `Persistence.Abstractions` at `3.0.0`.
- `Crosscutting.Domain` is pure BCL: no project or package references.
- `Application` references `Common` and `Persistence.Abstractions`;
  `Application.Caching` references `Application` and `Cache`; `Cache`
  references `Common`; `Persistence` references `Persistence.Abstractions`;
  `Api` references `Common`.
- Existing capabilities to build on: domain primitives and events,
  validation/logging/transactional/query-caching MediatR behaviors,
  `ICommandBus`/`IQueryBus`/`IEventBus`, FluentResults support, Hybrid Cache
  with tags and stampede protection, tenant-scoped keys and distributed lock,
  idempotent HTTP handling, EF repository/unit of work with safe rollback,
  auditing/soft delete, ProblemDetails exception handling, API versioning,
  security headers, rate limiting, health checks and OpenTelemetry.
- NuGet baseline is `3.0.0`; package validation is enabled for all eight
  published packages and format/build gates are mandatory. New packages need
  their own release workflow, NuGet Trusted Publishing policy and first-publish
  validation handling, as done for Domain and Application.Caching.

## Decision gates

Resolve these before the affected FTD starts; record the decision in that FTD.

1. **Cross-package wiring.** Transactional behavior, query caching and
   idempotency need contracts from Persistence/Cache. Prefer the smallest
   dependency change: add a package reference only when the dependency is an
   abstraction, otherwise create an optional bridge package. Do not leak EF,
   Redis or ASP.NET Core types into Domain or Common.
2. **Compatibility policy.** Adding members to a public interface is
   source-breaking for external implementers. For 2.x, prefer extension
   methods or new interfaces; reserve direct interface expansion for 3.0.0.
3. **Idempotency storage.** Default to an abstraction with a cache-backed
   implementation (Redis/memory) and optional relational persistence; define
   TTL, response snapshot format, concurrent-request handling and per-user or
   per-tenant key scoping.
4. **Outbox scope.** Decide package location, table/schema shape, dispatcher
   host, retry/backoff policy and dead-letter/poison-message handling before
   adding EF entities. No message-broker dependency is assumed.
5. **Privacy and safety.** Correlation headers must be validated and bounded;
   logs must not emit sensitive payloads; audit fields must respect privacy;
   soft delete needs documented escape hatches for admin queries.

## Prioritisation

| ID | Initiative | Package(s) | Size | SemVer | Depends on | Target |
|----|------------|------------|------|--------|------------|--------|
| R1 | `AggregateRoot<TId>` and domain events | Domain | S | 2.x minor | — | 2.2.0 |
| R2 | Value objects and strongly typed IDs | Domain | S | 2.x minor | — | 2.2.0 |
| R3 | End-to-end correlation ID | Api, Application | S/M | 2.x minor | — | 2.2.0 |
| R4 | Richer exception mapping and ProblemDetails | Api | S | 2.x minor | — | 2.2.0 |
| R5 | Audit fields and soft delete with EF interceptors | Persistence, Persistence.Abstractions | M | 2.x minor | — | 2.3.0 |
| R6 | Repository and specification usability | Persistence, Persistence.Abstractions | S/M | 2.x minor or 3.0.0 for interface changes | D2 | 2.3.0 |
| R7 | API conventions for paging/filtering/responses | Api, Application | S | 2.x minor | — | 2.3.0 |
| R8 | Cache key helpers and distributed lock | Cache | S/M | 2.x minor | — | 2.4.0 |
| R9 | Transactional pipeline behavior | Application + Persistence bridge | M | 2.x minor | D1, R5 | 2.4.0 |
| R10 | Query caching pipeline behavior | Application + Cache bridge | M | 2.x minor | D1 | 2.4.0 |
| R11 | Idempotent command handling | Application, Api, Cache/Persistence | M/L | 2.x minor | D1, D3, R8 | 2.4.0 |
| R12 | Outbox and inbox for reliable integration | New package or Persistence + Application | L | 3.0.0 | D4, R1, R5 | 3.0.0 (pending analysis) |

> **R12 status:** pending detailed analysis. Do not open an implementation FTD
> until the scope and the D4 decision gate (package ownership, schema,
> dispatcher host, retry/backoff and poison-message handling) are reviewed.

## Phase 1 — Domain foundations and API visibility (2.2.0)

### R1 — `AggregateRoot<TId>` and domain events

- Add a pure domain `AggregateRoot<TId>` that composes `EntityBase<TId>` and
  owns a private list of `IDomainEvent`.
- Expose `AddDomainEvent`, `DomainEvents` as read-only and
  `DequeueDomainEvents()`/`ClearDomainEvents()`.
- Keep `EntityBase<TKey>` unchanged so existing entities remain compatible;
  document how later persistence/outbox work can dispatch events.

**Acceptance:** unit tests for identity equality, event order, dequeue/clear
and no external dependencies in the Domain package.

### R2 — Value objects and strongly typed IDs

- Add `ValueObject` equality semantics based on all declared components and a
  `ValueObject<T>` base if useful.
- Add `StronglyTypedId<TValue>` (or equivalent) for `Guid`, `int`, `long` and
  `string` identifiers with equality, ordering and conversion ergonomics.
- Keep types serializable by `System.Text.Json` and friendly to EF value
  converters; do not add EF references to Domain.

**Acceptance:** equality/hash tests, JSON round-trip tests and sample EF value
converter usage documented in README.

### R3 — End-to-end correlation ID

- Replace the random `Guid` inside `RequestResponseLoggingBehavior` with the
  active HTTP/activity correlation ID; generate one when called outside HTTP.
- Add middleware/options to read or generate `X-Correlation-Id`, validate
  length/characters, scope the value in Serilog `LogContext`, echo it in the
  response and expose it in ProblemDetails.
- Add it to structured logs without logging full sensitive request payloads by
  default (make payload logging opt-in/redacted).

**Acceptance:** middleware and behavior tests cover supplied, missing and
invalid headers; logs include the same ID across API and application layers.

### R4 — Richer exception mapping and ProblemDetails

- Keep `GlobalExceptionHandler` as the single handler and expand mappings:
  not found → 404, conflict → 409, forbidden/unauthorized → 403/401, request
  validation → 400, unhandled → 500.
- Define/reuse small exception primitives (`NotFoundException`,
  `ConflictException`, etc.) in Common only where they are domain-agnostic.
- Standardise ProblemDetails extensions: `traceId`, `correlationId`, field
  errors and safe inner-error details only outside production.

**Acceptance:** tests per exception type and status code; no stack traces or
sensitive details leak in production responses.

## Phase 2 — Persistence governance and API consistency (2.3.0)

### R5 — Audit fields and soft delete

- Add optional contracts such as `IAuditableEntity`
  (`CreatedAt/CreatedBy`, `UpdatedAt/UpdatedBy`) and `ISoftDeletable`
  (`IsDeleted`, `DeletedAt/DeletedBy`).
- Register EF `SaveChangesInterceptor`s (or equivalent hooks) in
  `ConfigurePersistenceLayer` to populate fields and convert deletes.
- Apply global query filters for soft-deleted entities with a documented
  `IgnoreQueryFilters`/admin path; handle cascade and unique-index caveats.
- Source user identity from an abstraction (no hard dependency on ASP.NET
  `IHttpContextAccessor` in Persistence).

**Acceptance:** tests for create/update/delete, soft-delete queries, ignored
filters and audit values; provider behaviour checked with relational tests.

### R6 — Repository and specification usability

- Add convenience read operations (`ExistsAsync`, `CountAsync`, `AnyAsync`,
  `GetByIdAsync`, range add/remove) without breaking `IRepository<TEntity>`.
- Prefer extension methods or a new extended interface in 2.x; only expand the
  existing interface in a major release.
- Improve specifications with criteria composition (`And`, `Or`, `Not`),
  multiple ordering clauses (`ThenBy`) and safer include/paging handling.

**Acceptance:** extension/interface compatibility checked against package
the package baseline at the time of delivery (`2.1.0`); specification tests cover composed filters and ordering.

### R7 — API conventions for paging, filtering and responses

- Build on the existing versioning support instead of adding a second scheme.
- Reuse `PagedResult`, `ApiPagedRequest` and `ApiResponseBase` to define
  standard query validation, page metadata and response envelopes.
- Provide small helpers/validators for page/pageSize limits, sorting/filtering
  conventions and consistent error responses.

**Acceptance:** tests for invalid paging, response metadata and endpoint usage;
README section with a complete endpoint example.

## Phase 3 — Application pipeline and cache utilities (2.4.0)

### R8 — Cache key helpers and distributed lock

- Add key/prefix helpers for consistent cache keys and tenant scoping; keep
  tags as the invalidation mechanism.
- Add an `IDistributedLock` abstraction with a Redis-backed implementation and
  a clear failure mode when Redis is disabled; define lease/timeout semantics.
- Keep lock acquisition cancellation-aware and avoid holding locks during long
  I/O inside the user handler.

**Acceptance:** tests for key conventions, lock acquire/release/lease expiry
and Redis-unavailable behavior.

### R9 — Transactional pipeline behavior

- Introduce an opt-in marker such as `ITransactionalRequest` for commands.
- Add a MediatR pipeline behavior that opens a transaction through a small
  persistence abstraction, executes the handler, calls `CompleteAsync` and
  invokes `RollbackAsync` on failure; preserve cancellation tokens.
- Decide the bridge package strategy (D1); document that domain events still
  need outbox semantics for reliability after commit.

**Acceptance:** tests for commit, rollback, cancellation and nested/registered
behavior ordering; no EF types in application-facing contracts.

### R10 — Query caching pipeline behavior

- Add an opt-in `ICacheableQuery` contract with key, tags and entry options.
- Add a behavior that resolves the cache through `ICacheService` and respects
  cancellation; invalidate by tags from write commands where practical.
- Decide whether the implementation lives in an optional bridge package to keep
  `Crosscutting.Application` free of a Cache dependency.

**Acceptance:** tests for cache hit/miss, tag invalidation, options propagation
and no caching of failed results.

### R11 — Idempotent command handling

- Add an opt-in idempotency contract and an HTTP `Idempotency-Key` middleware
  or endpoint filter for mutating requests.
- Store a keyed result snapshot with TTL via an abstraction; default to a
  cache-backed implementation and allow a persistence-backed store later.
- Handle concurrent duplicate requests, payload mismatches, tenant/user scoping
  and safe replay of status code/body; reject keys that are too long or reused
  with a different request.

**Acceptance:** tests for first request, replay, conflicting payload, expiry,
concurrent duplicates and storage-unavailable behavior.

## Phase 4 — Reliable integration (3.0.0)

### R12 — Outbox and inbox (pending detailed analysis)

> **Status:** deferred on 2026-12-31 pending a detailed analysis of package
> ownership, schema/migrations, dispatcher hosting, retry/backoff and inbox
> deduplication. See `wiki/ftd/r12-pending-analysis.md`.

- Persist domain/integration events in the same transaction as entity changes
  through an outbox table and dispatcher/background service.
- Add retries/backoff, poison-message handling and observability; support
  in-process `IEventBus` dispatch without mandating a broker.
- Add inbox/deduplication metadata for handlers that process external messages,
  with a stable event/idempotency key checked before side effects.
- Define schema/migrations and cleanup/retention; decide package ownership and
  whether this is a separate NuGet package (with workflow and Trusted
  Publishing policy).

**Acceptance:** transactional outbox tests (commit/rollback), dispatcher retry
tests, duplicate consumption tests, schema migration notes and operational
documentation. This is the only planned major-version initiative because it
may revisit interfaces shaped in 2.x.

## Risks and guardrails

- **Dependency bloat:** keep Domain pure; avoid adding EF/Redis/ASP.NET types
  to core packages. Bridge decisions are explicit and documented in AGENTS.md.
- **Public API breakage:** package validation will flag breaking changes;
  prefer additive extension methods/new contracts until 3.0.0.
- **Distributed testability:** Redis lock/idempotency tests need Testcontainers
  and Docker; keep memory fallbacks and mark skips clearly.
- **EF behaviour:** interceptors and global filters differ across providers;
  test with a relational provider where possible and document escape hatches.
- **Security:** correlation IDs are untrusted input; idempotency responses may
  contain sensitive data; audit/soft-delete fields need access controls.
- **Operational cost:** new packages require release workflow, Trusted
  Publishing policy and baseline bump. Prefer existing packages unless the
  separation clearly reduces dependency weight.

## Definition of done per FTD

- FTD in `02-DOCS/wiki/ftd/` with scope, checklist and observed evidence.
- Unit tests plus integration tests where infrastructure is involved.
- README/CHANGELOG/AGENTS updates when public API or architecture changes.
- `dotnet format` verification, Release build with 0 warnings/0 errors,
  vulnerability audit and package validation against the current baseline.
- Release only through a `v*` tag; bump `PackageValidationBaselineVersion`
  after NuGet confirms the new version.

## Suggested start

1. **R1 + R2** in Domain: small, pure and independent; one or two FTDs.
2. **R3 + R4** in API/Application: quick observable value.
3. Then **R5 + R6** in Persistence, followed by the pipeline items after the
   bridge-package decision.
