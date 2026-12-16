# Task 023 work

## Goal (implementer restatement)

Make the Repo Explorer sidebar usable on a repository the size of `timewarp-architecture`
(55 projects, ~3,900 types, 94 routes):

- The sidebar tree (Routes group and Projects group together) becomes one flat list of visible rows.
  Past a threshold of a few hundred rows it renders through `<Virtualize>`, so expanding the largest
  project and scrolling stays smooth. Below the threshold it renders every row as today.
- Keyboard: `/` (outside a text field) focuses the filter; `Escape` in the filter clears it and
  puts focus back on the tree; Up/Down move between visible rows; Right unfolds a closed row or
  steps to its first child, Left folds an open row or steps to its parent; Home/End jump to the
  first/last row; Enter opens the focused node (the existing click). One row is the tab stop
  (roving tabindex). Focus is visible in the light and dark themes.
- Filter, Hide tests and selection keep working with virtualization on.
- When a URL selects a node (cold load, Back/Forward, a pane link) the sidebar scrolls so that row
  is visible, for project, slice, type and route rows, also when a filter is set (the row's folded
  ancestors open). A tree click does not move the sidebar.
- The type list inside a pane keeps its own scroll and keyboard reach (unchanged).
- No version bump, no release.

Acceptance: a measurement of expanding/scrolling the largest project on `timewarp-architecture`
recorded in Results; the keys above work with visible focus; filter, hide tests and
scroll-to-selected work virtualized; cold links to a deep type, slice and route on
`timewarp-architecture` show the row without manual scrolling; a bUnit test for keyboard movement
and fold state and a Playwright test for the large list and focus visibility; screenshots of a
scrolled, focused row in both themes; `./bin/dev build` green and the touched runfiles pass.

## Results

The Repo Explorer sidebar is now one flat, keyboard-driven tree. `SidebarTree` (map/sidebar-tree.cs) turns the Routes group and the Projects group into a single list of visible rows, and the new `RepoExplorerTree` component renders it. Up to 300 rows (`SidebarTree.VirtualizeThreshold`) it renders every row as before. Past that it renders through `<Virtualize>` (ItemSize 23 px, overscan 12), so the largest project on timewarp-architecture, fully open (860 rows), keeps about 67 rows in the DOM. The tree follows the WAI-ARIA tree pattern: one tab stop (roving tabindex), Up/Down between visible rows, Right unfolds or steps to the first child, Left folds or steps to the parent, Home/End, and Enter/Space as the existing click. `/` outside a text field focuses the filter, and Escape in the filter clears it and puts focus back on the tree. A keyboard fold dispatches the new `FoldNode` action, which does not select a node or move the URL, and also works under a filter. Focus shows as a 2 px `--devtools-ink` outline in both themes. When a URL selects a node (cold load, Back/Forward, a pane link), the small JS module `repo-explorer-tree.js` scrolls that row to the middle of the sidebar, including a row Virtualize has not drawn yet. Under a filter, `FollowRoute` also opens the route's area and the node's folded project or slice. A click in the tree does not scroll the sidebar. The pane's type list is unchanged. No version bump.

### Measurement (timewarp-architecture master, Release host, 1886 x 1030 viewport)

Map: 55 projects, 3,882 types, 94 routes, 16 areas (load 32-43 s). Hide tests was on (22 test projects hidden). The largest project is web-spa: 786 types in 23 slices.

| What | Result |
|---|---|
| Threshold | 300 rows (`SidebarTree.VirtualizeThreshold`); row height 23 px |
| Open web-spa (Right on the project row) | 12-17 ms |
| Open each of its 23 slices from the keyboard (Right) | median 30-33 ms, max 37-100 ms; all 23: 0.6-0.8 s |
| Fully open web-spa | 860 rows, virtualized, 67 rows / ~385 elements in the tree DOM, sidebar scrollHeight ~19,850 px |
| Scroll the whole sidebar in 600 px steps (31 steps) | row under the middle drawn in median 1-2 ms, max 46-61 ms; 82 frames, median 17 ms, 0 frames over 50 ms |
| End (top to row 859) | focus lands in 13-17 ms; row visible and `data-revealed` set in ~170 ms (4 of 4 runs) |
| Home | 62-177 ms |
| ArrowDown x 20 | median 4 ms, max 4-8 ms |

Cold links (fresh load, the row is revealed without manual scrolling):

- `/repo-explorer/types/timewarp-architecture-web-spa-statejsoncontext`: row 168 of 179, scrollTop 3306, visible.
- `/repo-explorer/projects/timewarp-modules/slices/outside-slices`: row 51 of 52, scrollTop 385, visible.
- `/repo-explorer/routes/get/api-weather-forecasts`: row 17, visible with no scroll needed.

Also checked by hand: a tree click at scrollTop 19,006 leaves the sidebar at 19,006. Back to a deep type with 860 rows open and the sidebar at the top reveals row 849. With the filter `json` set and web-spa folded, Back reopens web-spa under the filter and the row is visible. With real key presses, `/` focuses the filter, Escape clears it and focuses the tab-stop row, End reaches row 859 with `:focus-visible` and a solid 2 px outline (rgb(240,240,243) dark, rgb(27,27,31) light), and exactly one row has tabindex 0.

### Evidence

- [evidence/repo-explorer-dark.png](evidence/repo-explorer-dark.png): web-spa fully open, scrolled to row 820, focus ring on a type row, dark theme.
- [evidence/repo-explorer-light.png](evidence/repo-explorer-light.png): the same row, light theme.
- [evidence/repo-explorer-types-timewarp-architecture-web-spa-statejsoncontext.png](evidence/repo-explorer-types-timewarp-architecture-web-spa-statejsoncontext.png): a cold link to a deep type, row revealed.
- [evidence/readme.md](evidence/readme.md)

### Gates (final tree)

- `./bin/dev build`: green, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-keyboard.render.cs`: 3/3 passed (new).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs`: 9/9 passed (edited).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-route-tree.render.cs`: 5/5 passed (edited).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-large-tree.browser.cs`: 2/2 passed (new).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-deep-links.browser.cs`: 5/5 passed on the final tree (last 3 runs in a row). Pre-existing flake, not from this change: `TreeClicks_Should_ChangeTheUrlWithoutAReloadAndBackForwardShouldMovePanes` sometimes times out in `GoBackAsync` ("waiting for navigation until Load"). It failed 3 times in 16 runs on this branch, and the same way 1 time in 8 runs on an untouched origin/master checkout.
- Also run because they render the page: `repo-explorer-routes.render.cs` 7/7, `repo-explorer-plugin.render.cs` 14/14.
- `./bin/dev deps check`: not run (no package reference changed). The full `./bin/dev test` is left to CI.

### How to validate

Smoke:

1. Run the host on a large repository, for example `RepoExplorer__RepositoryRoot=<timewarp-architecture checkout> dotnet run -c Release --project source/timewarp-dev-tools-host`, and open `/repo-explorer`.
2. Tab into the tree. Press Right on the web-spa project, then Down to each slice and Right to open it. Scroll the sidebar to the bottom.
3. Press `/`, type `json`, press Escape. Then press End, Up, Left, Home.
4. Open a cold link: `/repo-explorer/types/timewarp-architecture-web-spa-statejsoncontext`. Click any row in the scrolled sidebar.
5. Run the gates listed above, one file at a time.

Expect:

- With more than 300 visible rows, `[data-qa=repo-explorer-tree]` has `data-virtualized="true"` and only about 60-70 `[data-row-index]` rows are in the DOM. Scrolling stays smooth.
- Folding from the keyboard does not change the URL or the pane. The focused row keeps its focus ring (visible in both themes).
- `/` focuses the filter. Escape clears it and focuses a row. End and Home jump to the last and first row and keep them in view.
- A cold link, Back, or Forward scrolls the selected row into the middle of the sidebar. A click in the tree does not move the sidebar.
- The type list in the pane scrolls on its own as before.

### Review

Round 1, effort 3, roster general. Counts: bug 0, suggestion 0, nit 0 (all open 0). Disposition: clean. No misread between `## Goal (implementer restatement)` and `task.md`. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. Build, test, and audit were not re-run; the implementer's `## Results` and `### How to validate` cover the change.

## Review

- Round 1: Done

## Notes

- `<Virtualize>` is keyed by the row count. When a fold landed right after a scroll, Virtualize used a spacer size measured before the fold. It then drew a range shifted by the inserted rows and did not measure again, so the focused row disappeared (reproduced at 1280 x 720, slice 57 of web-spa). A new Virtualize for each count change measures from scratch. The tree's min-height (rows x 23 px) keeps the sidebar from clamping to the top during the swap. Cost: a slice fold went from a median of about 10 ms to about 30 ms.
- A key moves from the row that last took focus (`OnRowFocus`), not from the row the keydown came from. A second key pressed before the first move's focus lands is then not lost. Focus intent is set before an action is dispatched, because the state change can render before the dispatch returns.
- The refocus after a fold is restore-only. If focus has already moved to another row (a click, or Playwright's `locator.press`), it stays there.

## Refactor proposal

- `RepoExplorerTree` calls JS interop directly for focus and scroll. That is allowed here as presentational UI state (tw-blazor exempts focus and scroll-into-view). If dev-tools adopts the TWA0026 analyzer, mark the component `[DirectComponentSideEffect("focus and scroll")]`.
- The deep-links Back/Forward flake (see Gates) deserves its own task. `GoBackAsync` with `WaitUntil = Commit`, or a wait on the URL instead of the navigation, would likely remove it.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 0bd28f74-aadc-4d26-aaa8-bd87dfb94215, max-turns 500, Done — 2026-12-16T18:29:32Z
- Review oracle: general reviewer (Grok), effort 3, turn cap 200, round 1, disposition clean — 2026-12-17
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2801e-5b49-7da3-a2f6-214ea4017337, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-16T18:40:08Z
