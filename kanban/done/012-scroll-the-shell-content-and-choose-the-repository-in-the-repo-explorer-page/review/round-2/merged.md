# Round 2 — merged findings
**Date:** 2026-12-11
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-dev-tools-repo-explorer/repository-explorer.cs:77
- Description: While a load was running the path box still accepted Enter, a finished load replaced text typed during that load, and a slower earlier Open could paint its repository after a later choice because each handler wrote its own result.
- Suggestion: Ignore Enter while a load runs. Write `RepositoryExplorerResult` and the path box only for the load that is still current, and leave the path box alone when the user has changed it.
- Source: general
- Disposition notes: Fixed in `16a6084`. `RepoExplorerPage` returns from Enter, Open, and Reload while `IsLoading` is true, and `SetPathDraftFromResult` writes the path box only when it still equals the text captured at the start of that load. `LatestAsync` follows `Current`, and the Load, Open, and Reload handlers assign `RepositoryExplorerResult` from it. `OverlappingOpens_Should_SettleOnTheLaterChoice` releases the later load first and expects both callers, `GetAsync`, and `RepositoryRoot` to settle on that later root. The recorded Playwright check and `evidence/repo-explorer-typed-during-load.png` show the ignored Enter: the map is this repository and the path box still reads `/tmp/typed-during-load`.

### M2 — Severity: nit — Status: fixed
- File: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor:127
- Description: The folder-name button walks into a folder, and its title was "Open the folder {name} in the browser", which reads as the repository Open action or as the web browser.
- Suggestion: Title the walk-in button "List the folders inside {name}".
- Source: general
- Disposition notes: Fixed in `16a6084`. The button title is now "List the folders inside {name}". The repository actions stay "Open" and "Open this folder".

## Duplicates / conflicts

- One reviewer. Nothing to collapse. M1 and M2 are the round 1 ids, carried forward as fixed. No new findings.

## Evidence

Judged each screenshot as a product page: title against the content, placement, and copy.

- `evidence/imports.png` — Light theme. Shell title "TimeWarp DevTools", page title "Repo explorer", and the header path is the fixture `sample-repository`. The path box shows that same path. The summary is `sample-repository.slnx`, 2 projects, 21 types, 4 routes, loaded in 1,164 ms, and the two project cards add up (5 types and 16 types). The chooser sits under the title, Reload stays at the right of the header row, and the routes table matches the summary (four rows, "No handler" on the DELETE route). The scroll bar is on the content edge. Header and navigation stay in place.
- `evidence/repo-explorer-page.png` — Theme control reads System. The page title is "Repo explorer" and the header path is the fixture `sample-repository`. The summary is `sample-repository.slnx`, 2 projects, 21 types, 4 routes, which matches that path and the project cards. The path box and the open browse panel are the parent folder `tests/fixtures/repo-explorer`. The list is folders only (`browse/`, `sample-repository/`), and `sample-repository` is marked `.slnx` with its own Open. Up, the current path, Open this folder, and Close sit on one row. Order on the page is title, chooser, browser, then the map. The folder-name tooltip is not drawn; the source title is the M2 string.
- `evidence/dev-tools-shell.png` — Dark theme. The shell title "TimeWarp DevTools" and "Theme: Dark" stay at the top. Navigation (Repo explorer, About) keeps the column. The content is scrolled to the tail of the map (test types), and the scroll bar sits on the content's right edge. The page heading has scrolled away with the content, which is the shell content scroll.
- `evidence/plugin-nav.png` — Dark theme, content scrolled to the middle of the map (`timewarp-dev-tools-shell`, then `timewarp-dev-tools-state`). The navigation column keeps both items, the right border, and its full height. The scroll bar stays on the content edge.
- `evidence/devtools-tokens.png` — Light theme ("Theme: Light"), scrolled into the middle of the map (inspector types). The scroll bar is light and on the content edge. Header and navigation stay in place.
- `evidence/repo-explorer-typed-during-load.png` — Theme control reads System. The header path is this worktree and the summary is `timewarp-dev-tools.slnx`, 7 projects, 195 types, 0 routes, with "No [ApiRoute] routes found." The path box reads `/tmp/typed-during-load`, Open and Browse stay usable, and the browse panel is closed. That is the M1 outcome: the second Enter did not replace the map, and the text typed during the load stayed in the box. Header and navigation stay in place.
