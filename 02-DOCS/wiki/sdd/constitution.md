---
type: constitution
title: Crosscutting — Constitution
description: Ratified project constitution for architecture and delivery decisions.
tags: [sdd, constitution]
timestamp: 2026-12-29T00:00:00Z
topic: sdd
status: ratified
version: 1.0.0
---

# Crosscutting — Constitution

This document defines the non-negotiable rules for implementation and delivery decisions in this repository.

## 1. Stack canon

- The solution targets **.NET 10 / `net10.0`**.
- The projects are `Microsoft.NET.Sdk` class libraries; there is no runnable application entrypoint.
- The solution contains 9 `.csproj` projects under `Crosscutting.sln`.
- NuGet package identities use `ang-<AssemblyName>`.
- Consumer wiring is through extension methods such as `AddCrosscuttingApi`, `AddApplicationCrosscutting`, `AddCache`, `UseCrosscuttingApi`, and `UseCrosscuttingLogging`.
- Do not change `net10.0` to match a future SDK without an explicit migration decision.
- Do not introduce a `global.json` merely to constrain the SDK.

## 2. Quality bar

Every mergeable change must satisfy all applicable gates:

- `dotnet build Crosscutting.sln` — 0 errors and 0 warnings.
- `dotnet build Crosscutting.sln -c Release` — 0 errors and 0 warnings.
- No NU1902 or NU1903 vulnerability warnings.
- Affected publishable packages must pass a pack smoke test.
- A consumer smoke test is required when DI, package metadata, or runtime registration changes.
- Generated `bin/` and `obj/` directories are never edited or committed.

## 3. Conventions

- Preserve directory, project, assembly, namespace, and workflow naming traps exactly as documented in `AGENTS.md`.
- Do not rename `Croscutting.Common/` or `Crosscutting.Base/` as a cleanup exercise.
- Match `Nullable` settings to the project being edited; do not normalize the repository-wide inconsistency.
- Public APIs require XML documentation for new types and members.
- Prefer focused, compatible changes over unrelated cleanup.
- Package upgrades are deliberate product decisions, especially MediatR, platform packages, and EF Core.
- Do not change package pins to future major lines without explicit review.

## 4. Branching & shipping

- Code changes belong on feature branches and reach `main` through pull request.
- Do not commit implementation changes directly to `main`.
- All publishable packages use NuGet Trusted Publishing (OIDC), not long-lived API keys.
- NuGet publication occurs only for tags matching `v*`.
- A release tag is created only after merge and verification.
- The 6 package workflows must keep the TFM and release policy in sync: Common, Application/Base, Api, Cache, Persistence, and Persistence.Abstractions.
- Workflow `paths:` filters must match real directories and direct dependencies.

## 5. Security & privacy floor

- No secrets, API keys, credentials, or environment-specific values are committed.
- Configuration with required values must fail fast with clear diagnostics.
- SQL and data access must use parameterized APIs; avoid raw string interpolation.
- Security headers and CORS policies must be configurable and secure by default.
- Vulnerability overrides must remain explicit until replaced by a verified upgraded package line.
- External HTTP, Redis, Kubernetes, OpenTelemetry, and NuGet integrations must not escape untrusted input or secrets where they should not.

## 6. UX / accessibility floor

- The repository has no UI project, so this constitution imposes no browser or accessibility budget currently.
- If an ASP.NET or UI-facing project is added later, it must define accessible errors, navigation, forms, keyboard behavior, and security headers before implementation.

## 7. Performance budgets

- No benchmark baseline exists today.
- Cache changes must preserve local/distributed tiers and Hybrid Cache stampede protection.
- Cache TTLs and tags must be explicit for each cache entry.
- Public API changes must not add avoidable synchronous I/O or blocking calls.
- Introduce benchmark evidence before declaring a performance-sensitive optimization complete.

## 8. Knowledge & decisions

- Durable decisions live in `02-DOCS/wiki/` or `AGENTS.md`, not only in chat.
- Major migrations, licensing decisions, package replacements, and public API breaks require a written decision record.
- Dependency upgrades must be traceable to a package pin, a known incompatibility, or a security advisory.
- The README describes consumer-facing behavior; `AGENTS.md` describes repository implementation rules.

## Definition of Done

A change is mergeable only when:

- The feature document or SDD spec is complete and approved when required.
- The branch is based on current `main`.
- The implementation is scoped to the approved behavior.
- `dotnet build Crosscutting.sln` returns 0 warnings and 0 errors.
- `dotnet build Crosscutting.sln -c Release` returns 0 warnings and 0 errors.
- Affected packages pass their pack smoke test.
- Consumer-facing package behavior is smoke-tested when DI or runtime registration changes.
- Public API, README, `AGENTS.md`, and CI documentation are updated when applicable.
- The diff is reviewed for correctness and security.
- The pull request is approved and merged before a release tag is created.

## Amendment log

| Date | Version | Change | Why |
|------|---------|--------|-----|
| 2026-12-29 | draft | Initial draft generated by `rsc onboard`. | Establish the SDD floor before first ASDD feature. |
| 2026-12-29 | 1.0.0 | Ratified by the project owner. | Approved the repository-specific stack, quality, security, shipping, and documentation rules. |
