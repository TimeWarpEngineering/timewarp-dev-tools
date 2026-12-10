# Review framework

## Budget (by-diff)

- Lines changed: 124
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-12-10
**Host task:** kanban/in-progress/005-research-dev-tools-plugin-placement-and-nu-get-publishing-strategy/
**Diff scope:** branch `task/005-research-dev-tools-plugin-placement-and-nu-get` vs `master` (merge base): `readme.md`, `documentation/writing-a-plugin.md`, `glossary.md`, kitchen `task.md` and `report/analysis.md`. Follow-up tasks checked on origin/master of timewarp-state (176), timewarp-architecture (595, 422), and this repository (007).
**Plan / brief:** `## Goal (implementer restatement)` in task.md: write the emitter/viewer, ingest `SchemaVersion`, and thin-host rules into readme and writing-a-plugin, and file the follow-up tasks.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle, Claude Opus 5.5 (claude-opus-5-5), ganda task work review node

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Re-verify falsifiable claims by reading the diff and the kitchen `## Results` / `### How to validate` record
- No full build, test run, audit, or hooks; one targeted command may check one suspected bug
- Prior rounds are immutable; new work goes in `round-(N+1)/`
