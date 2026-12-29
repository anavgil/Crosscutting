---
type: tasks
status: completed
feature: P2 Persistence Remediation
spec: spec-p2-persistence.md
plan: plan-p2-persistence.md
version: 0.1.0
---

# Tasks: P2 Persistence Remediation

- [x] T1: Implement real rollback for Modified/Deleted/Added states.
- [x] T2: Add or preserve async rollback API if appropriate.
- [x] T3: Remove raw string SQL overload from interface and implementation.
- [x] T4: Remove DbContext.Dispose from UnitOfWork ownership.
- [x] T5: Add disposal guards and repository cache cleanup.
- [x] T6: Add EF InMemory smoke for rollback and disposed context ownership.
- [x] T7: Pack Persistence and Abstractions; verify public API metadata.
- [x] T8: Update README/AGENTS with lifecycle semantics.
