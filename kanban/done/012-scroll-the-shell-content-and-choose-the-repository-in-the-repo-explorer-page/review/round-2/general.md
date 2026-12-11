# Round 2 — general
**Date:** 2026-12-11
**Scope reviewed:** product delta `7c1c88e..16a6084` (M1 and M2 fix pass), the recorded `## Results` and `### How to validate` for that pass, and the listed evidence screenshots plus `evidence/repo-explorer-typed-during-load.png`. Goal restatement checked against the original task.

## Summary

The fix pass closes both round 1 findings. On one page, Enter, Open, and Reload return immediately while a load is running, and a finished load writes the path box only when the box still holds the text from when that load started. `RepositoryExplorer.LatestAsync` waits out the load it was given and then follows `Current` until that load is still the singleton's current one, and the Load, Open, and Reload handlers publish `RepositoryExplorerResult` only through it. The new runfile holds the earlier load open until the later one has finished, and both callers get the later result. The folder-name button title is now "List the folders inside {name}".

The goal restatement matches the original task (shell scroll with a named cause, theme-matched bar, path box plus server-side folder browse, in-memory choice, readme note, Jaribu fixtures, no version bump). No misread.

The fix-pass record covers the delta: `./bin/dev build` green, `repository-explorer.open.cs` 6/6 including `OverlappingOpens_Should_SettleOnTheLaterChoice`, the page render runfile 12/12, the browser runfile 6/6, and a Playwright check that Enter during a 5.9 s load was ignored, the map stayed this repository, and the path box kept `/tmp/typed-during-load`. Those gates were not re-run.

## Issues

<!-- No new issues. Prior M1 and M2 are fixed; see merged.md. -->
