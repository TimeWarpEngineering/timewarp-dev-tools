# Round 2 — merged findings
**Date:** 2026-12-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-dev-tools-repo-explorer/repository-explorer.cs:194
- Description: Violation, re-checked on the fix delta. A repository that mapped was left out of the recent list when a later open replaced its load before the map finished. `Remember` now records every successful map with the generation assigned at load start, most recent generation first, deduped, capped at eight. A late finish slots behind loads that started after it. A root already listed from a later generation of the same root is left in place. `ReplacedLoad_Should_BeListedBehindTheLaterChoice` expects `[later, earlier]`. `ReplacedLoad_Should_NotPromoteARootALaterLoadListed` covers the no-promotion branch.
- Suggestion: none. The fix matches the round 1 suggestion.
- Source: general
- Disposition notes: Fixed in `96e48b9`. Verified by reading `Remember`, `StartLocked`, `RunAsync`, and the two overlap tests. A failed load still skips `Remember`.

## Duplicates / conflicts

- One reviewer. Nothing to collapse. No new findings on the fix delta.

## Evidence

Viewed `evidence/repo-explorer.png` (the Change repository popover on `/repo-explorer` at 1280×800, after three repositories were mapped in one host run). The file is unchanged since round 1. The fix does not touch the page.

The page heading is "Repo explorer". The page is that tool: the repository bar, the routes and projects tree, and the billing-api overview. The heading matches the content.

The popover sits at the right of the bar, under "Change repository…". "Recent" is under the path box, inside the popover. The rows are most recent first and once each: `/tmp/task022-evidence/billing-api` in bold with the word "current", then `/tmp/task022-evidence/orders-service`, then the long worktree path cut with an end ellipsis (`…/task-022-re…`). The popover stays inside the page. A red "1" (the overview count "Without a handler") and the tree counts 2, 5, and 16 sit at the popover's left edge. They are the page under the overlay. They do not cover the Recent rows.

The copy matches the control: "Repository", "Open", "Browse...", "Close", "Recent", and "current". The paths are the repository identities this chooser already uses. The three entries stay distinct. No finding from the page.
