# Review framework — task 026

**Date:** 2026-12-16
**Host task:** kanban/in-progress/026-repo-explorer-flag-projects-whose-slice-root-matches-nothing/
**Diff scope:** branch `task/026-repo-explorer-flag-projects-whose-slice-root` vs `master` (3 commits ahead). Product diff is the repo-explorer map, overview, tree, tests, readme, and the kitchen evidence. Review files under `review/` are untracked kitchen writes.
**Plan / brief:** `task.md` — flag each project whose slice root matches no namespace, keep the Outside slices grouping, and state the outside-slices count out of the total.
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** implementer 78f2666c-7470-485f-b692-1d1a502ff616 (claude); reviewer round 1 01a27fc0-be8a-75a3-a975-8368fb7f71e2 (grok); reviewer round 2 grok-4.7 (session id not exposed to this oracle); fix pass 7eedc887-9f08-4915-857f-8847ae016344 (claude)

## Round 2 scope

Delta since round 1: commit `0ddfb49` (mark "unmatched root", overview fact "Unmatched slice roots", pane fact "Slice root match", glossary rows, render-test assertions, evidence retake). Prior rounds stay immutable. Roster remains general, effort 2.

## Budget (by-diff)

- Lines changed: 204
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
- Screenshot evidence is judged as a product page (title, placement, copy) and named in `merged.md` under `## Evidence`
