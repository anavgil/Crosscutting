---
type: ftd
title: Ignore Obsidian local configuration
description: Ignores the local Obsidian vault configuration under 02-DOCS/.obsidian/.
status: done
lane: ftd
author: Alberto Navarro Gil
branch: chore/ignore-obsidian
merged: 2026-12-30
---

# Ignore Obsidian local configuration

## Intent

Keep machine-local Obsidian configuration out of `git status` and commits.

## Scope

- Add `02-DOCS/.obsidian/` to `.gitignore`.
- Verify the directory is ignored and no tracked files are affected.

## Non-goals

- No changes to docs content, build, CI, or packages.
- Do not track any Obsidian configuration files.

## Checklist

- [x] Rule added to `.gitignore`.
- [x] `git status` clean of Obsidian files.

## Evidence

- `git check-ignore -v 02-DOCS/.obsidian/workspace.json` reports `.gitignore:461:02-DOCS/.obsidian/`.
- `git status --short` shows only `.gitignore` and this FTD document; `02-DOCS/.obsidian/` no longer appears.
- `git ls-files 02-DOCS/.obsidian` returns 0 tracked files.

## Next step
Fusionado en main el 2026-12-30 (1765a70).
