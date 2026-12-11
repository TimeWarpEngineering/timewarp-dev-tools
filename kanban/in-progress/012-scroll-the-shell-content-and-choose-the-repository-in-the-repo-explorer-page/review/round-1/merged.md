# Round 1 — merged findings
**Date:** 2026-12-11
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor:28
- Description: While `Loading` is true the Open button is disabled, and the path box is still editable. Enter calls `OpenTypedPathAsync` with no loading check (`OnPathKeyDownAsync`). `OnInitializedAsync` and `OpenAsync` then assign `PathDraft` from the finished result, so text typed during the load is replaced. A second Enter starts another `OpenRepository`. `RepositoryExplorer.OpenAsync` points the singleton at the latest path as soon as it is called, and each handler writes `RepositoryExplorerResult` when its own task finishes (`repo-explorer-state.open-repository.cs`). TimeWarp.State 12.0.0-beta.23 does not queue action handlers. Checked with `ilspycmd -t TimeWarp.State.Store` on `~/.nuget/packages/timewarp.state/12.0.0-beta.23/lib/net11.0/TimeWarp.State.dll`, because overlapping opens would be harmless if the store serialized them. `StateTransactionBehavior` is off in this repo and its own log line treats concurrent actions as possible. A slower earlier load can paint the old repository after a later choice, and a browser reload follows the singleton. The evidence timings (fixture about 1.2 s, this repository about 7.7 s) are long enough to type and press Enter again.
- Suggestion: While a load is running, ignore Enter. When a load finishes, write `RepositoryExplorerResult` and `PathDraft` only if that load is still the singleton's current one. Leave `PathDraft` alone when the user has changed it since that load started.
- Source: general
- Disposition notes:

### M2 — Severity: nit — Status: open
- File: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor:104
- Description: The folder-name button walks into the folder (`BrowseIntoAsync`). Its title is "Open the folder {name} in the browser". The control that maps a repository is the separate Open button. "Open" and "browser" read as that action, or as the web browser.
- Suggestion: Title the walk-in button "List the folders inside {name}". Keep "Open" for the action that loads a repository.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Judged each listed screenshot as a product page: title against the content, placement, and copy.

- `evidence/imports.png` — Light theme. The title "Repo explorer" and the path are the fixture `sample-repository`. The summary is `sample-repository.slnx`, 2 projects, 21 types, 4 routes, and the two project cards add up (5 types and 16 types). The chooser (Repository, Open, Browse...) sits under the title, and Reload stays at the right of the header row. "No handler" on the DELETE route is the existing missing-handler copy. The scroll bar is on the content edge. Header and navigation stay in place. This is the loaded fixture map the caption describes.
- `evidence/repo-explorer-page.png` — Light theme. The title path and the map are this worktree (`timewarp-dev-tools.slnx`, 7 projects, 194 types, 0 routes, "No [ApiRoute] routes found."). The Repository box and the open browse panel are on `tests/fixtures/repo-explorer`. The list is folders only (`browse/`, `sample-repository/`), and `sample-repository` is marked `.slnx` with its own Open. Up, the current path, Open this folder, and Close sit on one row. The title matches the loaded map. The browse panel is the folder being walked, which is a different path until Open. Order on the page is title, chooser, browser, then the map.
- `evidence/dev-tools-shell.png` — Dark theme. The shell title is "TimeWarp DevTools" with "Theme: Dark". Navigation (Repo explorer, About) keeps the full column. The content is scrolled to the tail of the map (test types), and a dark scroll bar sits on the content's right edge. The header stays at the top of the window. This is the shell content scroll to the last project.
- `evidence/plugin-nav.png` — Dark theme, content scrolled to the middle of the map (`timewarp-dev-tools-shell`, then `timewarp-dev-tools-state`). The navigation column keeps both items, the right border, and its full height. The scroll bar stays on the content edge.
- `evidence/devtools-tokens.png` — Light theme ("Theme: Light"), scrolled into the middle of the map (inspector types). The scroll bar is light and on the content edge. Header and navigation stay in place. This matches the light-theme scroll bar.

The five pages agree with their captions. The folder-name tooltip in M2 is source copy. It is not drawn in these shots.
