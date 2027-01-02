# Wiki Log

## [2027-01-02] maintenance | Release v3.1.0.0 published
- Published: NuGet `3.1.0` for all eight packages (`v3.1.0.0` tag).
- Updated: `PackageValidationBaselineVersion` to `3.1.0` and closed `wiki/ftd/release-v3.1.0.0.md`.
- Verified: all 8 tag-triggered workflows succeeded and NuGet serves `3.1.0` for every package ID.

## [2027-01-02] release | Release v3.1.0.0 preparation
- Created `wiki/ftd/release-v3.1.0.0.md` and indexed it.
- Updated `CHANGELOG.md`: moved `[Unreleased]` to `[3.1.0] - 2027-01-02` and opened a fresh empty `[Unreleased]` section.

## [2027-01-02] feature | Configurable authentication and authorization
- Implemented configuration-driven JWT/OIDC authentication and claim-based RBAC in `Crosscutting.Api` plus `ICurrentUser`/`AnonymousCurrentUser` in `Crosscutting.Common`.
- Completed T001–T015, options validation, Production guard, `UseCrosscuttingApiIdentity()` stage, `permission:<name>` policies, minimal-host tests, documentation and progress ledger; merged PR #68 (`e7dfb27`).
- Verified Release build 0 warnings / 0 errors, format gate, 166 tests (2 Redis Docker tests inconclusive), vulnerability scan and package smoke `3.1.0` against baseline `3.0.0`.

## [2027-01-02] plan | Configurable authentication and authorization
- Added technical plan with architecture, contracts, testing strategy, sequencing and risks.
- Added 15 ordered TDD-shaped tasks with traces to AC1–AC12 and tier-1 risk forecasts.
- Added analyze report: GATE PASS (0 critical/high, 1 medium, 2 low).
- Labeled spec acceptance criteria `AC1`–`AC12` and marked the spec approved; medium finding resolved.
- Resolved both low findings: plan testing strategy now composes a minimal real host (WebApplication + Kestrel loopback + HttpClient); duplicated stale-permission risk removed from plan and kept only in spec assumptions.
- Recorded implementation decisions for config sections, policy convention and `ICurrentUser` placement.

## [2027-01-02] spec | Configurable authentication and authorization
- Drafted the ASDD spec for configuration-driven authentication and RBAC authorization.
- Recorded approved toggle defaults, production guard and disabled-mode semantics.

## [2027-01-01] docs | Sync after 3.0.0
- Updated README, AGENTS, CHANGELOG and roadmap for the 3.0.0 Redis namespace release and restored package validation.
- Created: `wiki/ftd/docs-sync-3.0.md` and indexed it.

## [2027-01-01] maintenance | Enable package validation at 3.0.0
- Re-enabled package validation globally and for Application.Caching.
- Set PackageValidationBaselineVersion to 3.0.0 and verified all 8 packages.

## [2027-01-01] maintenance | Redis namespace correction
- Removed the misspelled Redis namespace and moved RedisSettingsBinder/setup to Crosscutting.Common.Configurations.Redis.
- Verified build, format and tests; package compatibility is intentionally broken.

## [2026-12-31] maintenance | Asp.Versioning patch updates
- Updated Asp.Versioning.Http 10.2.3 → 10.2.4 and Asp.Versioning.Mvc.ApiExplorer 10.2.1 → 10.2.3.
- Verified build, format and tests; no deliberate pins were changed.

## [2026-12-31] feature | FluentResults integration
- Added opt-in typed Result errors, validation behavior support and API ProblemDetails mapping while preserving existing contracts.
- Added tests and updated README/CHANGELOG/AGENTS/wiki.

## [2026-12-31] bug fix | MediatR validator scoped resolution
- Fixed startup validation to inspect `IServiceCollection` handler descriptors instead of instantiating handlers from the root provider.
- Added scoped-handler regression coverage and updated CHANGELOG/wiki.

## [2026-12-31] maintenance | DI and middleware hardening
- Created: `wiki/ftd/di-middleware-hardening.md` and indexed it.
- Updated: README pipeline/caching/persistence guidance, AGENTS and CHANGELOG.

## [2026-12-31] maintenance | R12 outbox and inbox deferred
- Created: `wiki/ftd/r12-pending-analysis.md` and indexed it.
- Updated: roadmap R12 status to pending detailed analysis.

## [2026-12-31] maintenance | Idempotent command handling
- Created: `wiki/ftd/idempotent-commands.md` and indexed it.
- Updated: README idempotency usage, AGENTS and CHANGELOG.

## [2026-12-31] maintenance | Query caching pipeline behavior
- Created: `wiki/ftd/query-caching.md` and indexed it.
- Updated: README query caching usage, AGENTS, CONTRIBUTING and CHANGELOG.

## [2026-12-31] maintenance | Transactional pipeline behavior
- Created: `wiki/ftd/transactional-pipeline.md` and indexed it.
- Updated: README transaction semantics, AGENTS and CHANGELOG.

## [2026-12-31] maintenance | Cache key helpers and distributed lock
- Created: `wiki/ftd/cache-keys-distributed-lock.md` and indexed it.
- Updated: README cache usage, AGENTS and CHANGELOG.

## [2026-12-31] maintenance | API conventions for paging, filtering and responses
- Created: `wiki/ftd/api-conventions.md` and indexed it.
- Updated: README API conventions with endpoint example and CHANGELOG.

## [2026-12-31] maintenance | Repository and specification usability
- Created: `wiki/ftd/repository-specifications.md` and indexed it.
- Updated: README repository/specification usage and CHANGELOG.

## [2026-12-31] maintenance | Auditing and soft delete with EF interceptors
- Created: `wiki/ftd/audit-soft-delete.md` and indexed it.
- Updated: README persistence behavior, AGENTS and CHANGELOG.

## [2026-12-30] maintenance | Rich exception mapping and ProblemDetails
- Created: `wiki/ftd/rich-exception-mapping.md` and indexed it.
- Updated: README exception behavior and CHANGELOG.

## [2026-12-30] maintenance | End-to-end correlation ID
- Created: `wiki/ftd/correlation-id.md` and indexed it.
- Updated: README usage, CHANGELOG and API/application correlation documentation.

## [2026-12-30] maintenance | Value objects and strongly typed IDs
- Created: `wiki/ftd/value-objects-strongly-typed-ids.md` and indexed it.
- Updated: README domain primitives usage and CHANGELOG.

## [2026-12-30] maintenance | Aggregate root and domain events
- Created: `wiki/ftd/aggregate-root-domain-events.md` and indexed it.
- Updated: `CHANGELOG.md` and README domain usage.

## [2026-12-30] maintenance | Feature roadmap plan
- Created: `wiki/plans/roadmap-funcionalidades.md` with 12 prioritised initiatives across four release phases.
- Updated: `wiki/index.md` with the new plans section.

## [2026-12-30] maintenance | Release v2.1.0.0 published
- Published: NuGet `2.1.0` for all seven packages including `ang-Crosscutting.Domain`.
- Updated: `PackageValidationBaselineVersion` to `2.1.0` and re-enabled package validation for Domain.

## [2026-12-30] maintenance | Release v2.1.0.0
- Created: `wiki/ftd/release-v2.1.0.0.md` and indexed it.
- Updated: `CHANGELOG.md` prepared for `2.1.0`.

## [2026-12-30] maintenance | Domain package
- Created: `wiki/ftd/domain-package.md` and indexed it.
- Updated: published package catalog from six to seven packages.

## [2026-12-30] maintenance | Complete wiki scaffolding
- Added: `inbox/`, `raw/`, `raw/worklog/`, `audits/`, `attachments/` and `wiki/reports/`.
- Added: `.rscignore`, `.gitignore`, `wiki/gaps.md`, `wiki/scores.json`, `wiki/.ingested.json` and `.base` views.
- Created: `wiki/ftd/wiki-scaffolding.md` and indexed it.

## [2026-12-30] maintenance | Initial documentation index
- Created: `wiki/index.md` cataloging the existing ftd, harness and sdd articles.
- Created: `wiki/log.md` operation log.
- Created: `wiki/ftd/wiki-index.md` recording the indexing work.
