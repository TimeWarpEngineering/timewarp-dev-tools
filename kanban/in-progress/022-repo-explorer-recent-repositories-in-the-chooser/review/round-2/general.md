# Round 2 — general
**Date:** 2026-12-16
**Scope reviewed:** the M1 fix delta (commit `96e48b9`): `source/timewarp-dev-tools-repo-explorer/repository-explorer.cs` and `tests/timewarp-dev-tools-tests/repository-explorer.recent.cs`, the updated `## Results` and `### How to validate` in `work.md`, and `evidence/repo-explorer.png` as a product page. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

`Remember` records every load that brings a map. Each entry keeps the generation `StartLocked` assigned when that load started. The list is that generation descending, one root each, capped at eight. A replaced load that finishes last is listed behind the choice that replaced it. A later load of the same root stays where it is when the earlier load finishes. A failed load still returns before `Remember`. The recorded build and the recent, open, progress, and render runfiles cover this delta. The screenshot is the same file as round 1 and still matches the chooser.

## Resolved prior

M1 is fixed. The early return that skipped `Remember` when `CurrentLoadRun` was a different run is gone (`repository-explorer.cs:194`). `Remember` inserts `(mappedRoot, loadRun.Generation)` unless a later generation of that same root is already listed, then sorts by generation descending and takes eight. `ReplacedLoad_Should_BeListedBehindTheLaterChoice` expects `[later, earlier]` with `later` first. `ReplacedLoad_Should_NotPromoteARootALaterLoadListed` expects the first load of `held`, released after a later load of `held` has mapped, to leave `[held, other]` in place. The Design region on `RepositoryExplorer` states the same rule. The test change follows the round 1 suggestion; it does not loosen an assertion to hide a failure.

## Issues

No new issues.
