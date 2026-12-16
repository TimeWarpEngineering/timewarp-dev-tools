# Review framework — task 021

**Date:** 2026-12-16
**Host task:** kanban/in-progress/021-repo-explorer-routes-in-the-tree-and-the-route-to-handler-chain/
**Diff scope:** branch `task/021-repo-explorer-routes-in-the-tree-and-the-route-to` vs merge-base `239198a` (master...HEAD). Product change is the repo-explorer route tree, route pane, and route links, plus the audit commit that sets the executable bit on the new runfile. Kitchen evidence and `work.md` are in the same range.
**Plan / brief:** `task.md` — Routes in the sidebar tree by area, a route pane with the chain card, `routes/{verb}/{template-slug}` links, retire the flat table and `#type-…` anchors. No loader, map-record, version, or release change.
**Effort:** 3 (by-diff, 1796 lines). Roster axes: general only.
**Reviewer roster:** general
**Session IDs:** review oracle on this walk (Grok). Implementer session is in `work.md` (b86f0fe9-3557-4f1d-a22e-52afecaad818).

## Budget (by-diff)

- Lines changed: 146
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

## Round 2

**Date:** 2026-12-16
**Diff scope:** commits `2600567` and `24e4484` since round 1 (`d6da949`). Product delta is `.route-row .node-name` wrapping in `RepoExplorerPage.razor.css` and the recaptured `repo-explorer-routes-post-api-admin-roles-*` screenshots. Kitchen notes in the same commits.
**Effort:** 1 (general only). Roster axes: general. Turn cap 80.
**Re-review:** M1 (route-template ellipsis), plus the fix delta for new defects.
**Session IDs:** review-2 oracle on this walk (Grok).
