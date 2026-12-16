# Review framework — task 023

**Date:** 2026-12-17
**Host task:** kanban/in-progress/023-repo-explorer-virtualize-long-lists-and-keyboard-tree-navigation/
**Diff scope:** branch `task/023-repo-explorer-virtualize-long-lists-and-keyboard` vs `master` (merge-base `8bdc9942`), plus the untracked review files in this kitchen. Product diff is the sidebar tree (`RepoExplorerTree`, `SidebarTree`, `repo-explorer-tree.js`, `FoldNode`, `FollowRoute`) and its tests.
**Plan / brief:** `task.md` — virtualize the Repo Explorer sidebar past a few hundred rows, keyboard-navigate it (including the Routes group), scroll a URL-selected row into view, keep the pane type list's own scroll, no version bump.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle on this walk (Grok). Implementer session recorded in `work.md`: `0bd28f74-aadc-4d26-aaa8-bd87dfb94215`.

## Budget (by-diff)

- Lines changed: 2565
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
