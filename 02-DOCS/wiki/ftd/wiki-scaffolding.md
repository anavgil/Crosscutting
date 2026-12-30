---
type: ftd
title: Wiki Scaffolding
description: Completes the 02-DOCS folder structure expected by the rsc wiki protocol.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: chore/wiki-scaffolding
merged: 2026-12-30
---

# Wiki Scaffolding

## Intent

Complete the `02-DOCS/` layout expected by rsc so inbox ingestion, raw sources, worklogs, audits, reports and wiki metadata have their canonical locations.

## Scope

- Add `inbox/README.md` and `inbox/_processed/.gitkeep`.
- Add `raw/`, `raw/worklog/`, `audits/`, `attachments/` and `wiki/reports/` placeholders.
- Add `02-DOCS/.rscignore` from the rsc default scan boundary.
- Add `02-DOCS/.gitignore` for regenerated and per-run surfaces.
- Add `wiki/gaps.md`, `wiki/scores.json` and `wiki/.ingested.json`.
- Add optional Obsidian `.base` views in `wiki/`.
- Register this FTD in `wiki/index.md` and `wiki/log.md`.
- Keep `02-DOCS/.obsidian/` untracked per repository root `.gitignore`.

## Non-goals

- No changes to existing FTD/SDD/harness content.
- No tracking of Obsidian per-machine configuration.
- No rsc Brain connection or external sync.

## Checklist

- [x] Inbox, raw/worklog, audits, attachments and reports structure created.
- [x] `.rscignore`, `.gitignore` and wiki metadata files created.
- [x] Base views added.
- [x] Index and log updated and all links resolve.
- [x] Ignored/generated paths behave as expected.

## Evidence

- Structure includes `inbox/README.md`, `inbox/_processed/.gitkeep`, `raw/.gitkeep`, `raw/worklog/.gitkeep`, `audits/.gitkeep`, `attachments/README.md` and `wiki/reports/.gitkeep`.
- Added `02-DOCS/.rscignore`, `02-DOCS/.gitignore`, `wiki/gaps.md`, `wiki/scores.json`, `wiki/.ingested.json` and the three `.base` views.
- `scores.json` and `.ingested.json` parse as valid JSON (`{}`); all `.base` files parse as valid YAML.
- Index verification: 32 links for 32 articles (excluding reserved `index.md`, `log.md`, `gaps.md`); 0 broken, missing or extra links.
- Ignore checks: `02-DOCS/.obsidian/app.json` ignored by root `.gitignore`; `wiki/dashboard.html`, `audits/*.html` and `inbox/_processed/*` ignored by `02-DOCS/.gitignore`; `inbox/_processed/.gitkeep` remains trackable via negation.

## Next step
Fusionado en main el 2026-12-30 (cb73e08).
