# Review framework — task 012

**Date:** 2026-12-11
**Host task:** kanban/in-progress/012-scroll-the-shell-content-and-choose-the-repository-in-the-repo-explorer-page/
**Diff scope:** branch `task/012-scroll-the-shell-content-and-choose-the-repository` vs merge-base `0c97eed` (`master...HEAD`, 4 commits, product diff in `source/`, `tests/`, `documentation/writing-a-plugin.md`, `readme.md`, and this task's `evidence/`). Local master is one empty kanban land ahead (`7ad500d`); that commit is outside this review.
**Plan / brief:** Task 012. Scroll the shell content (cause: FluentUI `body { overflow: hidden }` plus a shell that grew past the viewport) and choose the repository on the Repo Explorer page (path box and server-side folder browse). Goal restatement in `task.md` matches the original task. No misread.
**Effort:** round 1 was 3 (general); this round is 2 (general)
**Reviewer roster:** general
**Session IDs:** round 1 grok `01a263fe-e6c4-7af3-b48e-6cb86bdc06c3`. Round 2 grok `01a2640d-42b7-74c0-9d30-3b1b1f7e4ef3`. Implementer sessions are on `task.md`.

## Round 2 scope

**Date:** 2026-12-11
**Diff scope:** fix-pass delta `7c1c88e..16a6084` (product files only). Re-check M1 and M2 on that delta, and judge the listed evidence screenshots as product pages. Round 1 files stay as they were.
**Effort:** 2
**Reviewer roster:** general
**Session ID:** grok `01a2640d-42b7-74c0-9d30-3b1b1f7e4ef3`

## Budget (by-diff)

- Lines changed: 240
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
- Listed screenshots under `evidence/` are judged as product pages (title, placement, copy). `merged.md` names each file viewed.
