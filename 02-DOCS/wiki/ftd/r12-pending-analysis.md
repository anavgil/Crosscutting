---
type: ftd
title: R12 Outbox and Inbox Pending Analysis
description: Records that R12 (outbox and inbox) is deferred pending a detailed analysis before an implementation FTD is opened.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: docs/r12-pending-analysis
---

# R12 Outbox and Inbox Pending Analysis

## Intent

Record the decision not to start R12 (outbox and inbox for reliable integration, planned for 3.0.0) yet, because it needs a detailed analysis before implementation.

## Decision

R12 is marked **pending detailed analysis** in the roadmap. No implementation FTD or code starts until the following D4 questions are answered and reviewed:

- Package ownership: new NuGet package (with release workflow and Trusted Publishing policy) or extension of Persistence + Application.
- Outbox/inbox table and schema shape, plus migration ownership.
- Dispatcher hosting model and in-process `IEventBus` integration without mandating a broker.
- Retry/backoff policy, poison-message handling and observability.
- Inbox deduplication key and retention/cleanup strategy.

## Scope

- Update the roadmap prioritisation table and R12 section to show the pending-analysis status.
- Add this decision record to the wiki index and log.

## Non-goals

- No code, schema, package, workflow or API changes.
- No implementation FTD for R12.

## Checklist

- [x] Roadmap marks R12 as pending detailed analysis.
- [x] Decision recorded in the wiki index and log.
- [x] Wiki link check passes.

## Evidence

- `02-DOCS/wiki/plans/roadmap-funcionalidades.md`: R12 target marked `3.0.0 (pending analysis)`, status note added to the prioritisation table and R12 section.
- `02-DOCS/wiki/index.md` and `02-DOCS/wiki/log.md` updated.

## Next step

Resolve the D4 decision gate in a dedicated analysis before opening an R12 implementation FTD.
