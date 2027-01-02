---
type: analysis
title: Analysis — Configurable Authentication and Authorization
description: Pre-implementation consistency report across constitution, spec, plan and tasks.
tags: [sdd, analysis, auth, security]
timestamp: 2027-01-02T00:00:00Z
topic: sdd
slug: configurable-auth-authorization
status: complete
---

# Analysis — Configurable Authentication and Authorization

> Spec: [../specs/configurable-auth-authorization.md](../specs/configurable-auth-authorization.md) · Plan: [../plans/configurable-auth-authorization.md](../plans/configurable-auth-authorization.md) · Constitution: [../constitution.md](../constitution.md)
> Analyzed: 2027-01-02

## Verdict

**GATE: PASS** — 0 CRITICAL, 0 HIGH, 1 MEDIUM, 2 LOW.

## Coverage map

Acceptance criteria are the 12 bullets in spec §Acceptance in order (referred to as AC1–AC12 in plan/tasks).

| REQ-ID | Spec requirement (short) | Plan section | Task(s) | Status |
| --- | --- | --- | --- | --- |
| AC1 | No config outside Production → disabled, warning, anonymous current user | §3 Options, §4 Disabled flow, §5 AC1 | T004, T005, T006, T007 | covered |
| AC2 | Disabled in Production without opt-out → startup fails | §3 Validation rules, §5 AC2 | T004, T005, T006, T007 | covered |
| AC3 | Disabled in Production with explicit opt-out → starts with warning | §3 Validation rules, §5 AC3 | T004, T005, T006, T007 | covered |
| AC4 | Auth enabled with missing/invalid required settings → startup fails | §3 Validation rules, §5 AC4 | T004, T005 | covered |
| AC5 | Authz enabled while auth disabled → startup fails actionable | §3 Validation rules, §5 AC5 | T004, T005 | covered |
| AC6 | Auth enabled, no/invalid token → 401, handler not executed | §3 JwtBearer contract, §4 Primary flow, §5 AC6 | T001, T008, T009 | covered |
| AC7 | Auth enabled, valid token → handler executes, current user claims exposed | §2 HttpContextCurrentUser, §3 ICurrentUser, §4 Primary flow, §5 AC7 | T002, T003, T008, T009 | covered |
| AC8 | Authz enabled, valid token lacking permission/role → 403, handler not executed | §3 Permission policies, §5 AC8 | T010, T011 | covered |
| AC9 | Authz enabled, valid token with permission/role → handler executes normally | §3 Permission policies, §5 AC9 | T010, T011 | covered |
| AC10 | Auth disabled, protected endpoint executes anonymously without 401/403 | §2 Disabled middleware behaviour, §4 Disabled flow, §5 AC10 | T002, T003, T006, T007 | covered |
| AC11 | Auth enabled + authz disabled: anonymous 401; valid token executes without RBAC checks | §2 PermissionPolicyProvider note, §3 policy behaviour, §5 AC11 | T009, T010, T011 | covered |
| AC12 | Repo gates: Release build 0/0, format, tests, package validation without suppression | §0 Quality gates, §5 AC12, §6 docs/gates | T001, T012, T013, T014, T015 | covered |

**Backward map / drift check:** all plan sections and tasks map to AC1–AC12 or constitution §2/§8 (T013 docs, T014 decision record, T015 gates). No plan work introduces local Identity accounts, token issuance, external permission store, new projects/packages, Persistence changes or workflow changes — all explicitly out of scope in spec.

## Findings

| # | Severity | Type | Artifact A (loc) | Artifact B (loc) | Conflict | Resolve in |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | MEDIUM | Ambiguity | Spec §Acceptance (bullets unnumbered) | Plan §1/§5 and Tasks Trace column (`AC1`–`AC12`) | Acceptance criteria are cited by positional ID `AC1`–`AC12`, but the spec does not label the bullets; an isolated implementer must count bullets to map a trace ID. | `specify` (optional: add `ACn` labels to spec bullets) or accept mapping as documented in this report; tasks are still executable |
| 2 | LOW | Ambiguity | Plan §5 Testing strategy (in-process `ApplicationBuilder` + manual `SetEndpoint`) | Spec §How it proves it ("compose a minimal host") | Plan tests compose the middleware pipeline on `ApplicationBuilder` rather than a full HTTP host; this still exercises real middleware/DI/startup validators but is not a socket-level host test. | `plan` (accepted as the offline integration level; startup validation tests use host/options validation path) |
| 3 | LOW | Duplication | Spec §Points to clarify (typed assumptions) | Plan §7 Risks (stale token permissions row) | The accepted limitation (token-carried permission claims may be stale until refresh) appears in both spec assumptions and plan risks; wording differs slightly but is consistent. | `plan`/`clarify` (note existing; no conflict) |

### Why MEDIUM/LOW matter at implement time

- Finding #1: without labels, a blind worker can mis-map `AC8` to the wrong bullet and implement the wrong assertion. Mitigation: the coverage map above is the canonical mapping; optionally label bullets in a spec touch-up before implementation.
- Finding #2: pipeline-level tests will not detect transport/HTTP hosting issues; risk is low because the consumed packages are library extensions and startup validation is tested through the options/host path.
- Finding #3: no action needed; keep both statements consistent when documenting the deferred external permission store.

## Recommended routing

- No CRITICAL/HIGH blockers. Proceed to `implement` on the feature branch after user approval of this plan/tasks/analysis set.
- Optional: add `AC1`–`AC12` labels to the spec acceptance list (or keep the coverage map as the authoritative mapping).
- During implementation, keep the tests described for AC1–AC12 green and update README/AGENTS/CHANGELOG per T013–T015.
