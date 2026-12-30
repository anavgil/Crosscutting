---
type: ftd
title: Documentation Index and Log
description: Adds the wiki index and operation log so the existing documentation is cataloged for rsc and agents.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: chore/wiki-scaffolding
merged: 2026-12-30
---

# Documentation Index and Log

## Intent

Provide the machine-readable catalog (`index.md`) and operation log (`log.md`) that rsc's wiki protocol expects, covering all existing documentation in `02-DOCS/wiki/`.

## Scope

- Create `02-DOCS/wiki/index.md` with sections for `ftd`, `harness` and `sdd`, one row per existing article.
- Create `02-DOCS/wiki/log.md` with the initial maintenance entry, newest first.
- Keep historical FTD/SDD documents unchanged.
- Use relative markdown links, no wikilinks and no frontmatter in reserved files.

## Non-goals

- No changes to existing FTD/SDD/harness content.
- No `scores.json`, `gaps.md` or Obsidian `.base` views.
- No rsc Brain connection or external sync.

## Checklist

- [x] `index.md` lists every existing wiki article with summary, update date and score placeholder.
- [x] `log.md` created with initial entry.
- [x] All index links resolve and no article is missing.
- [x] Index/log contain no frontmatter or wikilinks.

## Evidence

- `index.md` contains 31 links, no duplicates; all point to existing files under `ftd/`, `harness/` or `sdd/`.
- Coverage check: 31 wiki articles (excluding `index.md` and `log.md`) and 31 indexed links; missing links 0, missing from index 0.
- `index.md` and `log.md` do not start with frontmatter and contain no `[[wikilinks]]`.
- Historical FTD/SDD/harness articles were not modified.

## Next step
Fusionado en main el 2026-12-30 (cb73e08).
