# Review framework — task 024

**Date:** 2026-12-16
**Host task:** kanban/in-progress/024-repo-explorer-show-load-progress-for-a-large-map/
**Diff scope:** branch `task/024-repo-explorer-show-load-progress-for-a-large-map` vs merge-base `8337f2de` (master), commits through `df31b59`. Product diff is the repo-explorer load progress (loader stages, `RepositoryExplorer` `LoadRun`, `RepoExplorerState`, the page line, two runfiles) plus the task kitchen and three evidence screenshots. Audit commit `df31b59` only sets the executable bit on the two new runfiles.
**Plan / brief:** `task.md` — show opening the solution, the design-time build, and mapping project n of N, with elapsed time, on `RepoExplorerState`, without a stale stage after a superseded load, measured on `timewarp-architecture`. No version bump.
**Effort:** 3 (by-diff, 1063 lines). Roster axis is general only.
**Reviewer roster:** general
**Session IDs:** general reviewer Grok session `01a27f53-c785-7b61-9d04-79c00006e2bd`. Implementer session `9d41c370-5c17-433b-aa14-e7c6884bf601` (recorded in `work.md`).

## Budget (by-diff)

- Lines changed: 1063
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
- Compare `## Goal (implementer restatement)` with `task.md`. A mismatch is a misread under `## Learnings` in `work.md`.
