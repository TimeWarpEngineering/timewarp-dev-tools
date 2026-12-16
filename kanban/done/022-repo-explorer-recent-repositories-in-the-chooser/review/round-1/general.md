# Round 1 — general
**Date:** 2026-12-16
**Scope reviewed:** branch `task/022-repo-explorer-recent-repositories-in-the-chooser` vs `master`, the code it reaches (chooser page, `RepositoryExplorer`, `RepoExplorerState` adopt and chooser-open), the recorded `## Results` and `### How to validate`, and `evidence/repo-explorer.png` as a product page. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The chooser lists repositories this host run has mapped, most recent first, once each, capped at eight, owned by `RepositoryExplorer` and copied into page state when a load is adopted and when the popover opens. Picking an entry calls the same Open as a typed path. A failed load leaves the list alone, nothing is persisted, and the recorded build and runfile results cover the change. One overlap path drops a repository that did map: `Remember` returns without recording when a later open has already replaced that load, and the overlap test locks the omission in.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-dev-tools-repo-explorer/repository-explorer.cs:195
- Description: Violation. A repository that mapped is left out of the recent list when a later open replaced its load before the map finished. Trigger: `OpenAsync` of an earlier root whose loader is held, then `OpenAsync` of a later root that maps, then release the earlier load so it finishes last with a map (`ReplacedLoad_Should_NotJumpAheadOfTheLaterChoice` in `tests/timewarp-dev-tools-tests/repository-explorer.recent.cs:167` asserts the list is only `[later]`). Impact: the earlier root is absent, so the chooser does not list every repository mapped this host run (task requirement; goal restatement: each load that maps a repository puts its root first, deduped, capped at eight). The current-load guard stops the late map from jumping ahead, and it also drops the root. `## Results` describes that narrower rule; the goal does not.
- Suggestion: Record every successful map, ordered by the generation assigned when the load started, most recent generation first, deduped, capped at eight. A late finish then slots behind loads that started after it, and an older root already in the list is not promoted. Delete the early return that skips `Remember` when `CurrentLoadRun` is a different run. Update the overlap test so the list is `[later, earlier]`, and keep an assertion that the late map is not first. Recurrence: that test. Say the same rule in the Design region on `RepositoryExplorer` (the current sentence says a replaced load is not added).
- Status: open
