# Round 1 — merged findings
**Date:** 2026-12-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/timewarp-dev-tools-repo-explorer/repository-explorer.cs:195
- Description: Violation. A repository that mapped is left out of the recent list when a later open replaced its load before the map finished. Trigger: `OpenAsync` of an earlier root whose loader is held, then `OpenAsync` of a later root that maps, then release the earlier load so it finishes last with a map (`ReplacedLoad_Should_NotJumpAheadOfTheLaterChoice` in `tests/timewarp-dev-tools-tests/repository-explorer.recent.cs:167` asserts the list is only `[later]`). Impact: the earlier root is absent, so the chooser does not list every repository mapped this host run (task requirement; goal restatement: each load that maps a repository puts its root first, deduped, capped at eight). The current-load guard stops the late map from jumping ahead, and it also drops the root. `## Results` describes that narrower rule; the goal does not.
- Suggestion: Record every successful map, ordered by the generation assigned when the load started, most recent generation first, deduped, capped at eight. A late finish then slots behind loads that started after it, and an older root already in the list is not promoted. Delete the early return that skips `Remember` when `CurrentLoadRun` is a different run. Update the overlap test so the list is `[later, earlier]`, and keep an assertion that the late map is not first. Recurrence: that test. Say the same rule in the Design region on `RepositoryExplorer` (the current sentence says a replaced load is not added).
- Source: general
- Disposition notes:

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Viewed `evidence/repo-explorer.png` (the Change repository popover on `/repo-explorer` at 1280×800, after three repositories were mapped in one host run).

The page heading is "Repo explorer". The page is that tool: the repository bar, the routes and projects tree, and the billing-api overview. The heading matches the content.

The popover sits at the right of the bar, under "Change repository…". "Recent" is under the path box, inside the popover. The rows are most recent first and once each: `/tmp/task022-evidence/billing-api` in bold with the word "current", then `/tmp/task022-evidence/orders-service`, then the long worktree path cut with an end ellipsis (`…/task-022-re…`). The popover stays inside the page. A red "1" (the overview count "Without a handler", which uses the `.missing` color) and a few tree counts sit just outside the popover's left edge. They are the page under the overlay. They do not cover the Recent rows.

The copy matches the control: "Repository", "Open", "Browse...", "Close", "Recent", and "current". The paths are the repository identities this chooser already uses. The end ellipsis hides the tail of the long path; the row is still that path, and the three entries stay distinct in this shot. No finding from the page.
