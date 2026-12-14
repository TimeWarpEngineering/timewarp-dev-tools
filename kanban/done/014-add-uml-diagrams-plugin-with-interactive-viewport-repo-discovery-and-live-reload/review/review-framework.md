# Review framework — task 014

**Date:** 2026-12-14
**Host task:** kanban/in-progress/014-add-uml-diagrams-plugin-with-interactive-viewport-repo-discovery-and-live-reload/
**Diff scope:** branch `task/014-add-uml-diagrams-plugin-with-interactive-viewport` vs `master` (4 commits, diagrams plugin, host registration, fixtures, Jaribu tests, evidence screenshots)
**Plan / brief:** `task.md` — TimeWarp.DevTools.Diagrams plugin (`/diagrams`): repository chooser, static Ramani and observed-package discovery, interactive Pele viewport, debounced live reload, read-only source pane
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** review oracle (grok), 2026-12-14

## Budget (by-diff)

- Lines changed: 557
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
- Judge the evidence screenshots as product pages (title, placement, copy), and name each viewed file under `## Evidence` in `merged.md`

## Round 2

**Date:** 2026-12-14
**Diff scope:** commit `e3306f4` (M1 catalog re-read, M2 glossary) against the round-1 tree. The whole-branch scope above stays the round-1 record.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle (grok), 2026-12-14
