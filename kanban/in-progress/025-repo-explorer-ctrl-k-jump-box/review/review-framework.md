# Review framework — task 025

**Date:** 2026-12-17
**Host task:** kanban/in-progress/025-repo-explorer-ctrl-k-jump-box/
**Diff scope:** branch `task/025-repo-explorer-ctrl-k-jump-box` vs merge-base `072863e` (master). Product diff is the Ctrl+K jump box: `jump-index.cs`, `RepoExplorerJumpBox.razor` and its CSS, `repo-explorer-jump.js`, the repository-bar mount on `RepoExplorerPage.razor`, the plugin readme, and `repo-explorer-jump.render.cs` plus `repo-explorer-jump.browser.cs`. Kitchen evidence and `work.md` ride along. 14 files, +1811 / −12. Untracked `review/` is this round.
**Plan / brief:** `task.md` — Ctrl+K / Cmd+K jump box over types, routes, slices and projects; rank exact, prefix, substring, then capital initials; scope chips with counts; capped list with a total; Enter opens the 020/021 deep link; both themes; no version bump.
**Effort:** 3 (by-diff, 1823 lines). Roster axes: general only.
**Reviewer roster:** general
**Session IDs:** implementer session 90401980-6dad-409a-9afe-2ae8d46a90af (work.md). Fix pass session d346bd29-fa78-44d0-b309-c69f87d0a8b0. Review oracles are Grok walks; the harness did not expose a vendor session id.

## Round 2

**Date:** 2026-12-17
**Diff scope:** the delta since round 1 (`cbaa816..HEAD`, fix `28d959c`), not the whole task diff. Product change is `WrapAtSeparators` in `RepoExplorerJumpBox.razor`, `overflow-wrap: break-word` in `RepoExplorerJumpBox.razor.css`, and the `<wbr>` assertions in `repo-explorer-jump.render.cs`. Retaken screenshots and the kitchen `work.md` notes ride along.
**Effort:** 1 (general only), as in Budget above.

## Round 3

**Date:** 2026-12-17
**Diff scope:** the delta since round 2 (`28d959c..HEAD`, fix `7f88ea3`), not the whole task diff. Product change is the jump query `@bind` (`oninput`) in `RepoExplorerJumpBox.razor`, `data-shortcut="ready"` in `repo-explorer-jump.js`, the browser test waiting for that attribute, and the sidebar focus guard in `RepoExplorerTree.razor` (`OnRowFocus` while `FocusPending`, and `FocusRequestedOnTree`). Screenshots were not retaken; this round still opens `evidence/repo-explorer-jump-box.png` and `evidence/repo-explorer-dark.png`.
**Effort:** 1 (general only).

## Budget (by-diff)

- Lines changed: 143
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
