# Review framework — task 019

**Date:** 2026-12-16
**Host task:** kanban/in-progress/019-repo-explorer-bounded-split-pane-with-a-project-slice-and-type-tree/
**Diff scope:** branch `task/019-repo-explorer-bounded-split-pane-with-a-project` vs merge-base `f60b7f6` (master). 29 files, +2521/−356. Product surface is `RepoExplorerPage`, its CSS, `RepoExplorerState` tree actions, `RepositoryTreeView`, `TestProjectRule`, and `RepositoryExplorerResult.TestFrameworks`.
**Plan / brief:** `task.md` — bounded split pane, Projects → slices → types tree, D4 test-project rule, Change repository popover, overview pane. Design input is task 018 decision D1 and D4.
**Effort:** 3 (general only; by-diff budget)
**Reviewer roster:** general
**Session IDs:** review oracle (grok, task-work review, 2026-12-16). Implementer session `54f346d1-2dfe-40ce-a180-56dfa9c11d74` is recorded in `work.md`.

## Budget (by-diff)

- Lines changed: 2877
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
- Screenshot listed for this round: `evidence/repo-explorer.png`. Judge it as a product page (title, placement, copy). `merged.md` names each screenshot viewed.
