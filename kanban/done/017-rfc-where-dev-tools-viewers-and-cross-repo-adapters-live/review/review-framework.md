# Review framework — task 017

**Date:** 2026-12-14
**Host task:** kanban/in-progress/017-rfc-where-dev-tools-viewers-and-cross-repo-adapters-live/
**Diff scope:** branch `task/017-rfc-where-dev-tools-viewers-and-cross-repo` vs `master` (merge-base `f7b12508e12fc49c61a947bd44fc4d27f566e05c`), 3 commits, plus this uncommitted kitchen. 57 files, +1113/−2310.
**Plan / brief:** Fold RFC 017 into this repo: placement rule 1A, Diagrams option 2E (generic viewport and a provider contract, domain readers removed), standalone host decision 5A, and the filed provider tasks (timewarp-ramani 049, timewarp-muundo 014, timewarp-ganda 837).
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** implementer-claude session 0b5d04df-19e2-4d47-88a0-80b284eb365d; review oracle Grok 4.7 session 01a27409-c48c-7583-95af-e003eb3025f2

## Budget (by-diff)

- Lines changed: 3423
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
- Judge listed screenshots as product pages (title, placement, copy), and name each viewed file under `## Evidence` in `merged.md`
