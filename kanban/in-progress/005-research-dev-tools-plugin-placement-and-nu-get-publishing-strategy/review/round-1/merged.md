# Round 1 — merged findings
**Date:** 2026-12-10
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues

### M1 — Severity: nit — Status: wontfix
- File: readme.md:20
- Description: The readme says a missing `SchemaVersion` means version 1 and leaves out the 0 case that `documentation/writing-a-plugin.md`, `glossary.md`, and timewarp-state task 176 state.
- Suggestion: "treats a missing `SchemaVersion`, or 0, as version 1".
- Source: general
- Disposition notes: wontfix (review oracle). The readme is a summary. The plugin guide and the glossary state the full rule, and task 176 owns the implementation. A missing integer property deserializes to 0, so the two cases are the same value to the viewer. The wording does not change what anyone builds, and it does not justify a fix pass and a second review round. A later readme edit can add the two words.

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

No screenshots were listed under `evidence/` for this task. None were viewed.
