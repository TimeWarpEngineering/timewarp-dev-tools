# Review framework — task 020

**Date:** 2026-12-16
**Host task:** kanban/in-progress/020-repo-explorer-detail-panes-and-deep-links/
**Diff scope:** branch `task/020-repo-explorer-detail-panes-and-deep-links` vs `master` (7 commits, 2483 lines). Product change is `e092d68` plus the audit chmod on the three new runfiles. Kitchen `review/` is untracked and out of the product diff.
**Plan / brief:** `task.md` — project, slice, and type panes with breadcrumbs, slug deep links under the plugin sub-path, tree and history in agreement, unknown-node message. Compared with `## Goal (implementer restatement)` in `work.md`.
**Effort:** 3 (by diff). Roster axes: general.
**Reviewer roster:** general
**Session IDs:** review oracle, grok; no vendor session id was supplied in the walk prompt. Implementer sessions are in `work.md` `## Session`.

## Budget (by-diff)

- Lines changed: 2483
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

**Date:** 2026-12-16
**Diff scope:** delta since round 1. Product change is `2293b54` (`RepoExplorerPage.FollowRouteAsync` re-follows until `RouteSubPath` matches the current sub-path). Kitchen notes for that fix are in the same commit. Round 1 files stay frozen.
**Plan / brief:** `task.md`, compared again with `## Goal (implementer restatement)`. The fix restores "a load of that URL selects the matching node" when a follow of the overview overlaps a later navigation.
**Effort:** 1 (this round's prompt). Roster axes: general.
**Reviewer roster:** general
**Session IDs:** review oracle, grok; no vendor session id was supplied in the walk prompt.

## Round 3

**Date:** 2026-12-16
**Diff scope:** delta since round 2. The behavior change is `f7b84e6` (`RoutedPage.FollowAsync` reads the URL inside its dispatcher work item; `HandlerTypeLink` waits on `data-node-key`). No product source change. Kitchen lands around it stay out of the product diff. Round 1 and round 2 files stay frozen.
**Plan / brief:** `task.md`, compared again with `## Goal (implementer restatement)`. The fix is the test harness for "a load of that URL selects the matching node" under bUnit, where `NavigateTo` publishes `Uri` on the renderer dispatcher.
**Effort:** 1 (this round's prompt). Roster axes: general.
**Reviewer roster:** general
**Session IDs:** grok, `GROK_SESSION_ID=01a27efd-1d69-7370-916d-cd4448677a26`.
