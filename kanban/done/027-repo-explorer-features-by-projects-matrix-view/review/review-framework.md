# Review framework — task 027

**Date:** 2026-12-17
**Host task:** kanban/in-progress/027-repo-explorer-features-by-projects-matrix-view/
**Diff scope:** branch `task/027-repo-explorer-features-by-projects-matrix-view` vs `master` (4 commits, including the audit commit). Product delta is the Features × projects matrix, the label route, and their tests.
**Plan / brief:** `task.md` — a matrix of slice labels against projects, with counts, links, filter, hide-tests, view switching, and measurements at 1886 and 1280. No version bump.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** grok 01a28095-0ca3-7aa1-8d69-5f5521974fee

## Budget (by-diff)

- Lines changed: 1534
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

## Round 2

**Date:** 2026-12-17
**Diff scope:** `d8f5535..HEAD` only (the superseded-load wait in `repo-explorer-progress.render.cs`, plus the CI-fix record in `work.md`). Not the whole task diff.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** grok 01a280b2-6c49-7060-b7fd-74257ffde26a
**Turn cap:** 80 (effort-1 review rung)
**Screenshots judged:** `evidence/repo-explorer-matrix.png`, `evidence/repo-explorer-labels-identity.png`
