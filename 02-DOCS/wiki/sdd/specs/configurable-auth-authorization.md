---
type: spec
title: Spec — Configurable Authentication and Authorization
description: WHAT and WHY for configuration-driven authentication and RBAC authorization in Crosscutting APIs.
tags: [sdd, spec, auth, security]
timestamp: 2027-01-02T00:00:00Z
topic: sdd
slug: configurable-auth-authorization
status: completed
branch: spec/configurable-auth-authorization
---

# Spec — Configurable Authentication and Authorization

> Slug: `configurable-auth-authorization` · Status: completed · Created: 2027-01-02
> Inherits: [constitution](../constitution.md)

## Problem & why

Crosscutting APIs leave the authentication and authorization stages to the consuming application, so every service must wire identity integration by hand. Services therefore differ in how they enable identity, validate tokens, map claims, enforce permissions and behave locally when identity is not configured. There is no single configuration-driven way to turn authentication and authorization on or off per environment.

## Cost of not building it

Every service repeats identity wiring and can drift in security defaults. Switching an environment between anonymous development and authenticated production requires code changes and redeployments, and an accidental misconfiguration can silently leave endpoints open or return unexplained failures. Operators also lack a consistent startup failure when identity configuration is incomplete.

## The cheapest alternative

Document a manual per-service wiring recipe for authentication and authorization. It reduces duplication on paper, but each service still edits code to toggle identity and still interprets security defaults differently. That does not satisfy the requirement to enable or disable the capability through configuration alone, and it leaves the accidental-open risk unguarded.

## Goals

- Enable or disable authentication and authorization per host through configuration alone, without changing application code.
- When authentication is enabled, validate incoming bearer tokens from a configured OAuth2/OpenID Connect provider and expose the authenticated principal to application and persistence abstractions.
- When authorization is enabled, enforce RBAC permission requirements on protected endpoints with standard `401`/`403` outcomes.
- Fail fast at startup when enabled configuration is incomplete or inconsistent, and guard against identity being silently disabled in Production.
- Preserve existing API behaviour when neither feature is configured.

## Non-goals / out of scope

- Local user accounts, password storage or ASP.NET Core Identity user management.
- Token issuance, login/refresh endpoints, consent screens or social login.
- Microsoft Identity / Entra-specific integration beyond standard OAuth2/OpenID Connect bearer-token validation; deferred.
- Admin UI for roles or permissions, and an external permission lookup store in this iteration.
- MQTT, RabbitMQ, mailing and other roadmap features.
- Breaking existing public APIs or adding package-validation suppression files.

## Users & context

- **Host service owner**: configures a Crosscutting-based API per environment (local development, staging, production) and expects identity to be toggled without code edits.
- **API client**: sends a bearer token to protected endpoints and expects normal responses when authorised.
- **Operator**: starts the service and needs immediate, actionable feedback when identity configuration is missing or contradictory.

## What the user can do

- A host owner can enable or disable authentication and authorization through configuration sections, choosing different values per environment without modifying code.
- An API client can call protected endpoints with a valid access token and, when holding the required role or permission, execute the endpoint normally.
- An operator can start the host in an invalid or unsafe identity configuration and observe an immediate startup failure with a clear message.
- When both features are disabled and allowed for the environment, clients can reach endpoints subject to the existing crosscutting pipeline without presenting a token.

## What result they get

- **Disabled in a non-production environment**: the host starts, logs a warning that authentication/authorization are disabled, and the current user is anonymous. Protected endpoints pass authorization as decided.
- **Disabled in Production without explicit opt-out**: startup fails with a clear configuration error and no request is served.
- **Enabled but incomplete or contradictory**: startup fails before the host serves requests (for example missing issuer/audience/keys, or authorization enabled while authentication is disabled).
- **Authentication enabled**: a missing, malformed or invalid token returns `401` and does not execute the handler; a valid token executes the handler and populates the current user.
- **Authorization enabled**: a valid token lacking the required role/permission returns `403` and does not execute the handler; a valid token with the required permission returns the handler's normal response.
- **Disabled authentication**: requests to protected endpoints execute the handler as anonymous without authentication `401`/`403` responses.

## What it must respect

- Existing pipeline order: authentication and authorization remain between `UseCrosscuttingApiEarly()` and `UseCrosscuttingApiLate(...)`, so idempotency sees the authenticated user/tenant and rate limiting sees the routed endpoint.
- Existing API behaviour when neither feature is configured, including correlation IDs, security headers, exception mapping, idempotency and health checks.
- `ICurrentUserProvider` semantics: auditing and idempotency keep working with a null/anonymous user when identity is disabled.
- Dependency graph: no ASP.NET Core types in `Domain`, `Common` or `Persistence.Abstractions`; application code depends on abstractions only.
- Security defaults: strict token validation when enabled, no secrets in logs, no silent insecure fallback, and no package-validation suppression; the current NuGet baseline is `3.0.0`.

## How it proves it

Automated tests compose a minimal host in each configuration state and assert startup success/failure, warning logs and HTTP status codes for missing token, invalid token, missing permission, valid permission and disabled mode. Build, format, test and package-validation results are recorded in the verification artifact. Manual inspection alone is not accepted evidence.

## Behaviour

- **Main path**: host configuration enables authentication and optionally authorization; a request with a valid token and required permission reaches the handler with an authenticated current user.
- **Edge cases**: missing section or flag defaults to disabled; authorization enabled with authentication disabled fails startup; disabled in Production fails startup unless explicit opt-out; valid token with multiple roles/permissions is evaluated deterministically; repeated requests remain consistent.
- **Error paths**: missing or invalid token returns `401` without executing the handler; insufficient permission returns `403`; startup configuration errors fail with an actionable message that does not disclose secret values; disabled mode emits a warning log.

## Acceptance criteria

- **AC1** — Given no authentication or authorization configuration, When the host starts outside Production, Then both are disabled, a warning is logged, and the current user is anonymous.
- **AC2** — Given authentication and authorization disabled in Production without explicit opt-out, When the host starts, Then startup fails and no request is served.
- **AC3** — Given disabled in Production with explicit opt-out, When the host starts, Then startup succeeds and a warning is logged.
- **AC4** — Given authentication enabled with missing or invalid required settings, When the host starts, Then startup fails before serving requests.
- **AC5** — Given authorization enabled while authentication is disabled, When the host starts, Then startup fails with an actionable configuration error.
- **AC6** — Given authentication enabled, When a protected endpoint is called without a token or with an invalid token, Then the response is `401` and the handler is not executed.
- **AC7** — Given authentication enabled, When a protected endpoint is called with a valid token, Then the handler executes and the current user exposes the expected identity/tenant claims.
- **AC8** — Given authorization enabled, When a valid token lacks the required role/permission, Then the response is `403` and the handler is not executed.
- **AC9** — Given authorization enabled, When a valid token has the required role/permission, Then the handler executes and returns its normal response.
- **AC10** — Given authentication disabled, When a request hits a protected endpoint, Then the handler executes as anonymous without authentication `401`/`403` responses.
- **AC11** — Given authentication enabled and authorization disabled, When a protected endpoint is called anonymously, Then it returns `401`; when called with a valid token, the handler executes without RBAC permission checks.
- **AC12** — Given the repository gates, When Release build, format verification, tests and package validation run, Then all pass with 0 warnings/0 errors and no suppression file.

## Points to clarify

- **suposición tomada** — Missing section or flag defaults both features to disabled, and Production requires an explicit opt-out to stay disabled. *Base:* approved decision on 2027-01-02. *Riesgo:* the exact opt-out setting name is a plan detail.
- **suposición tomada** — When authentication is disabled, authorization requirements are satisfied and the current user is anonymous. *Base:* approved decision on 2027-01-02. *Riesgo:* none if this remains the intended contract.
- **suposición tomada** — When authentication is enabled and authorization is disabled, endpoints still require a valid token where authentication is required, but RBAC permission checks are skipped. *Base:* preserves the security meaning of enabling authentication while allowing RBAC to be turned off. *Riesgo:* if the expectation is that disabling authorization also permits anonymous access, the acceptance criteria change.
- **suposición tomada** — Initial RBAC evaluates roles/permissions carried as claims in the validated token; server-side permission lookup is deferred. *Base:* avoids introducing a persistence schema in the first iteration. *Riesgo:* permission changes stay stale until token refresh; revisit if dynamic permissions are required.
- **decisión diferida** — Microsoft Identity / Entra-specific integration and ASP.NET Core Identity local accounts.
- **decisión diferida** — Token issuance/login/refresh flows, permission admin UI and external permission store.
- **área no formulable** — Multi-tenant claim-mapping nuances; details may graduate during plan or implementation if tenant scoping needs custom mapping.
