# Knowledge Base Index

## ftd

Feature-driven development records: intent, scope, checklist, evidence and outcome.

| Article | Summary | Updated | Score |
|---------|---------|---------|-------|
| [Release v3.1.0.0](ftd/release-v3.1.0.0.md) | Prepares and publishes minor release v3.1.0.0 (NuGet 3.1.0) for the eight `ang-Crosscutting.*` packages with configurable authentication and authorization. | 2027-01-02 | — |
| [Documentation Sync after 3.0.0](ftd/docs-sync-3.0.md) | Aligns README, AGENTS, CHANGELOG and roadmap with the 3.0.0 release and restored package validation. | 2027-01-01 | — |
| [Aggregate Root and Domain Events](ftd/aggregate-root-domain-events.md) | Adds `AggregateRoot<TKey>` and `IDomainEvent` to `ang-Crosscutting.Domain`. | 2026-12-30 | — |
| [API Conventions for Paging, Filtering and Responses](ftd/api-conventions.md) | Adds paging validation, query parsing and response envelope conventions on existing Application types. | 2026-12-31 | — |
| [Auditing and Soft Delete with EF Interceptors](ftd/audit-soft-delete.md) | Adds audit fields, soft delete and opt-in query filters backed by EF Core interceptors. | 2026-12-31 | — |
| [Build and Packaging Hardening](ftd/build-packaging-hardening.md) | Centralizes shared build/package properties, aligns assembly version with release tag, enables NuGet package validation. | 2026-12-30 | — |
| [Cache Key Helpers and Distributed Lock](ftd/cache-keys-distributed-lock.md) | Adds tenant-scoped cache key/tag helpers and a Redis-backed distributed lock with explicit disabled mode. | 2026-12-31 | — |
| [Query Caching Pipeline Behavior](ftd/query-caching.md) | Adds opt-in query caching and tag invalidation through an optional Application.Caching bridge package. | 2026-12-31 | — |
| [Central Package Management](ftd/central-package-management.md) | Moves NuGet package versions into root `Directory.Packages.props` (Central Package Management). | 2026-12-30 | — |
| [End-to-End Correlation ID](ftd/correlation-id.md) | Propagates a validated correlation identifier across HTTP, Serilog, application logging and ProblemDetails. | 2026-12-30 | — |
| [Repository and Specification Usability](ftd/repository-specifications.md) | Adds repository extension helpers, specification composition and secondary ordering without breaking 2.x interfaces. | 2026-12-31 | — |
| [Rich Exception Mapping and ProblemDetails](ftd/rich-exception-mapping.md) | Adds domain-neutral HTTP exceptions and a shared mapper for consistent API ProblemDetails. | 2026-12-30 | — |
| [Transactional Pipeline Behavior](ftd/transactional-pipeline.md) | Adds opt-in transactional command execution through persistence abstractions and EF unit-of-work transactions. | 2026-12-31 | — |
| [CI Validation on Pull Requests and Coverage](ftd/ci-pr-validation.md) | Adds read-only PR validation with tests, coverage floor, vulnerability audit and package validation. | 2026-12-30 | — |
| [Documentation, Metadata and Cleanup](ftd/docs-metadata-cleanup.md) | Adds changelog/security/contributing docs, enriches NuGet metadata, removes empty notification placeholders. | 2026-12-30 | — |
| [Domain Package](ftd/domain-package.md) | Publishes `ang-Crosscutting.Domain` as a pure domain package and moves `ConfigurationEntityBase<T>` to Persistence. | 2026-12-30 | — |
| [Formatting Baseline and Git Attributes](ftd/formatting-baseline.md) | Cleans the `dotnet format` baseline, gates format verification in CI and adds `.gitattributes`. | 2026-12-30 | — |
| [Idempotent Command Handling](ftd/idempotent-commands.md) | Adds opt-in HTTP `Idempotency-Key` handling with a cache-backed result store, tenant/user scoping and safe response replay. | 2026-12-31 | — |
| [Enable Package Validation at 3.0.0](ftd/enable-package-validation-3.0.md) | Restores package validation and establishes 3.0.0 as the NuGet API compatibility baseline. | 2027-01-01 | — |
| [Redis Namespace Correction](ftd/namespace-redis-correction.md) | Removes the misspelled Redis namespace in a deliberate breaking API cleanup. | 2027-01-01 | — |
| [Asp.Versioning Patch Updates](ftd/asp-versioning-patch-updates.md) | Updates Asp.Versioning.Http and Asp.Versioning.Mvc.ApiExplorer to their latest patch-compatible releases. | 2026-12-31 | — |
| [FluentResults Integration](ftd/fluent-results-integration.md) | Adds opt-in FluentResults validation and typed error/ProblemDetails mapping without changing existing application contracts. | 2026-12-31 | — |
| [MediatR Validator Scoped Resolution](ftd/mediatr-validator-scoped-resolution.md) | Fixes startup validation of MediatR handlers so scoped dependencies are not resolved or instantiated from the root provider. | 2026-12-31 | — |
| [DI and Middleware Hardening](ftd/di-middleware-hardening.md) | Fixes DI/middleware ordering: host logging preservation, early/late API pipeline, cache-before-transaction order and per-context units of work. | 2026-12-31 | — |
| [R12 Outbox and Inbox Pending Analysis](ftd/r12-pending-analysis.md) | Records that R12 is deferred pending a detailed analysis before implementation. | 2026-12-31 | — |
| [Ignore Obsidian local configuration](ftd/ignore-obsidian.md) | Ignores local Obsidian vault configuration under `02-DOCS/.obsidian/`. | 2026-12-30 | — |
| [Release v2.0.2.0](ftd/release-v2.0.2.0.md) | Prepares and publishes patch release v2.0.2.0 (NuGet 2.0.2) for the six `ang-Crosscutting.*` packages. | 2026-12-30 | — |
| [Release v2.1.0.0](ftd/release-v2.1.0.0.md) | Prepares and publishes minor release v2.1.0.0 (NuGet 2.1.0) for the seven `ang-Crosscutting.*` packages, including Domain. | 2026-12-30 | — |
| [Solution .slnx Migration](ftd/slnx-migration.md) | Migrates `Crosscutting.sln` to XML-based `Crosscutting.slnx` and updates workflows and docs. | 2026-12-30 | — |
| [Documentation Index and Log](ftd/wiki-index.md) | Adds `wiki/index.md` and `wiki/log.md` to catalog the existing documentation. | 2026-12-30 | — |
| [Wiki Scaffolding](ftd/wiki-scaffolding.md) | Completes the `02-DOCS/` structure expected by rsc: inbox, raw, audits, attachments, reports and wiki metadata. | 2026-12-30 | — |
| [Value Objects and Strongly Typed IDs](ftd/value-objects-strongly-typed-ids.md) | Adds `ValueObject` and `StronglyTypedId<TValue>` to `ang-Crosscutting.Domain`. | 2026-12-30 | — |

## plans

Feature roadmap and phased delivery plans.

| Article | Summary | Updated | Score |
|---------|---------|---------|-------|
| [Crosscutting Feature Roadmap](plans/roadmap-funcionalidades.md) | Prioritised roadmap after v2.1.0 covering domain, API, persistence, application, cache and outbox initiatives. | 2026-12-30 | — |

## harness

Control-plane profile, accepted harness plan and recorded decisions for this workspace.

| Article | Summary | Updated | Score |
|---------|---------|---------|-------|
| [Harness decisions](harness/decisions.md) | Append-only record of accepted harness plan, project kind, SDD and stack decisions. | 2026-12-29 | — |
| [Accepted harness plan](harness/installation-plan.md) | Plan of selected agents, skills, guards, tools and routing for this workspace. | 2026-12-29 | — |
| [User profile](harness/user-profile.md) | Working preferences: technical level, project kind and goal. | 2026-12-29 | — |

## sdd

Spec-driven development artifacts: constitution, specs, plans and task checklists.

| Article | Summary | Updated | Score |
|---------|---------|---------|-------|
| [Crosscutting — Constitution](sdd/constitution.md) | Ratified non-negotiable architecture, security, platform and delivery rules. | 2026-12-29 | — |
| [Spec: Configurable Authentication and Authorization](sdd/specs/configurable-auth-authorization.md) | Configuration-driven authentication and RBAC authorization with safe defaults and fail-fast validation. | 2027-01-02 | — |
| [Plan: Configurable Authentication and Authorization](sdd/plans/configurable-auth-authorization.md) | Technical plan and task list for config-driven JWT authentication and claim-based RBAC authorization. | 2027-01-02 | — |
| [Analysis: Configurable Authentication and Authorization](sdd/analysis/configurable-auth-authorization.md) | Pre-implementation consistency gate across constitution, spec, plan and tasks (PASS). | 2027-01-02 | — |
| [Progress: Configurable Authentication and Authorization](sdd/progress/configurable-auth-authorization.md) | Append-only T001–T015 implementation ledger with red/green evidence, controls, docs and cleanup. | 2027-01-02 | — |
| [SDD Decisions](sdd/decisions.md) | Append-only implementation decisions for configuration sections, RBAC policies, `ICurrentUser` placement and hardening. | 2027-01-02 | — |
| [Spec: P1 Audit Remediation](sdd/spec-p1-audit.md) | Problem and goals for configurable CORS/security headers, OTel validation and removing EF8 lineage. | 2026-12-29 | — |
| [Plan: P1 Audit Remediation](sdd/plan-p1-audit.md) | Implementation plan for CORS, security headers, OTel validator and dependency cleanup. | 2026-12-29 | — |
| [Tasks: P1 Audit Remediation](sdd/tasks-p1-audit.md) | Checklist of P1 remediation tasks and completion state. | 2026-12-29 | — |
| [Spec: P2 Cache Configuration](sdd/spec-p2-cache.md) | Goals for Redis settings binding/validation and memory fallback. | 2026-12-29 | — |
| [Plan: P2 Cache Configuration](sdd/plan-p2-cache.md) | Plan for options binding, validators and configuration overloads. | 2026-12-29 | — |
| [Tasks: P2 Cache Configuration](sdd/tasks-p2-cache.md) | Checklist for Redis validator, overloads, fallback and smoke checks. | 2026-12-29 | — |
| [Spec: P2 MediatR Validation](sdd/spec-p2-mediatr.md) | Startup validation requirements for commands, queries and events. | 2026-12-29 | — |
| [Plan: P2 MediatR Validation](sdd/plan-p2-mediatr.md) | Plan for the message contract validator and hosted startup registration. | 2026-12-29 | — |
| [Tasks: P2 MediatR Validation](sdd/tasks-p2-mediatr.md) | Checklist for validator, buses, diagnostics and consumer smoke. | 2026-12-29 | — |
| [Spec: P2 Persistence Remediation](sdd/spec-p2-persistence.md) | Goals for real rollback, safe raw SQL and `DbContext` ownership. | 2026-12-29 | — |
| [Plan: P2 Persistence Remediation](sdd/plan-p2-persistence.md) | Plan for rollback semantics, SQL restrictions and disposal ownership. | 2026-12-29 | — |
| [Tasks: P2 Persistence Remediation](sdd/tasks-p2-persistence.md) | Checklist for rollback, SQL API removal, ownership and smoke tests. | 2026-12-29 | — |
| [Spec: P3 Domain, Notifications and Nullability](sdd/spec-p3-domain-nullability.md) | Goals for domain primitives, placeholder decision and NRT alignment. | 2026-12-29 | — |
| [Plan: P3 Domain, Notifications and Nullability](sdd/plan-p3-domain-nullability.md) | Plan for `EntityBase`, nullability and placeholder handling. | 2026-12-29 | — |
| [Tasks: P3 Domain, Notifications and Nullability](sdd/tasks-p3-domain-nullability.md) | Checklist for `EntityBase`, tests and NRT enablement. | 2026-12-29 | — |
| [Spec: P3 Test Infrastructure](sdd/spec-p3-tests.md) | Goals for MSTest coverage across core P1/P2 behavior. | 2026-12-29 | — |
| [Plan: P3 Test Infrastructure](sdd/plan-p3-tests.md) | Plan for test project, dependencies and test coverage. | 2026-12-29 | — |
| [Tasks: P3 Test Infrastructure](sdd/tasks-p3-tests.md) | Checklist for test project, cases and CI test step. | 2026-12-29 | — |

> **Score**: composite quality score (inbound links, source count, cited count,
> freshness; minus conflicts and orphan penalty). Regenerated on every
> Maintenance Pass.
