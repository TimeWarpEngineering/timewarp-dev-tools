# Round 1 — general
**Date:** 2026-12-11
**Scope reviewed:** branch `task/012-scroll-the-shell-content-and-choose-the-repository` vs merge-base `0c97eed`, plus the five listed evidence screenshots. Goal restatement checked against the original task.

## Summary

The shell now takes the viewport (`height: 100dvh`, `minmax(0, 1fr)` tracks) and `.devtools-content` is the scroll container, which matches the recorded cause: FluentUI's `body { height: 100dvh; overflow: hidden }` clipped a shell that only had `min-height: 100vh`. `color-scheme` and `scrollbar-color` follow the theme. The Repo Explorer page adds a path box and a server-side folder list (directories only, `.slnx` marked), and `RepositoryExplorer` keeps the choice in memory. The plugin readme states that the browse control lists local directories to anyone who can reach the host. The recorded `## Results` and `### How to validate` cover `./bin/dev build` and the new and edited runfiles, including the browser scroll test and the old-layout failure notes. Those gates were not re-run.

The five screenshots match their captions: fixed header and navigation, a theme-colored content scroll bar, the browse list on the fixture folder, and the sample-repository map after a pick. Two defects are in the chooser while a load is in flight. The path box and Enter stay live, a finishing load overwrites the draft, and a second open can leave the page on an older map than the one a reload will show.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor:28
- Description: While `Loading` is true the Open button is disabled, and the path box is still editable. Enter calls `OpenTypedPathAsync` with no loading check (`OnPathKeyDownAsync`). `OnInitializedAsync` and `OpenAsync` then assign `PathDraft` from the finished result, so text typed during the load is replaced. A second Enter starts another `OpenRepository`. `RepositoryExplorer.OpenAsync` points the singleton at the latest path as soon as it is called, and each handler writes `RepositoryExplorerResult` when its own task finishes (`repo-explorer-state.open-repository.cs`). TimeWarp.State 12.0.0-beta.23 does not queue action handlers. Checked with `ilspycmd -t TimeWarp.State.Store` on `~/.nuget/packages/timewarp.state/12.0.0-beta.23/lib/net11.0/TimeWarp.State.dll`, because overlapping opens would be harmless if the store serialized them. `StateTransactionBehavior` is off in this repo and its own log line treats concurrent actions as possible. A slower earlier load can paint the old repository after a later choice, and a browser reload follows the singleton. The evidence timings (fixture about 1.2 s, this repository about 7.7 s) are long enough to type and press Enter again.
- Suggestion: While a load is running, ignore Enter. When a load finishes, write `RepositoryExplorerResult` and `PathDraft` only if that load is still the singleton's current one. Leave `PathDraft` alone when the user has changed it since that load started.
- Status: open

### Issue 2 — Severity: nit
- File: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor:104
- Description: The folder-name button walks into the folder (`BrowseIntoAsync`). Its title is "Open the folder {name} in the browser". The control that maps a repository is the separate Open button. "Open" and "browser" read as that action, or as the web browser.
- Suggestion: Title the walk-in button "List the folders inside {name}". Keep "Open" for the action that loads a repository.
- Status: open
