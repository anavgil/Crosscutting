---
type: tasks
status: completed
feature: P1 Audit Remediation
spec: spec-p1-audit.md
plan: plan-p1-audit.md
version: 0.1.0
---

# Tasks: P1 Audit Remediation

- [x] T1: Add typed CORS options and bind/configure safe defaults.
- [x] T2: Add typed security header options and validator; CSP report-only default.
- [x] T3: Replace hardcoded security middleware and permissive CORS.
- [x] T4: Add OTel options validator and startup validation.
- [x] T5: Replace direct OTel binding with `IOptions<ObservabilityOptions>`.
- [x] T6: Investigate and select EF10-compatible HealthChecks UI storage or alternate behavior.
- [x] T7: Remove EF Core 8 package lineage from `Crosscutting.Api` dependency graph.
- [x] T8: Add consumer smoke coverage for CORS, security headers, OTel and HealthChecks.
- [x] T9: Update README/AGENTS/constitution if behavior changed.
- [x] T10: Run build, pack and package dependency gates; report evidence.
