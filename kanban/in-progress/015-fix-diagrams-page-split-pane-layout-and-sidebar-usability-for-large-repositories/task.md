# Fix Diagrams page split-pane layout and sidebar usability for large repositories

## Description

When Steven opened `/diagrams` against large repositories (`timewarp-ramani` and `timewarp-architecture`), the page layout broke down:

1. **Sidebar pushes the diagram off-screen:** `.diagrams` and `.diagrams-body` have no viewport-height bound and `.diagram-list` has no `overflow-y: auto`. With dozens of diagrams in the left sidebar, the entire page stretches thousands of pixels tall while `.diagram-main` stays pinned at the top (`align-items: start`). Clicking a diagram near the bottom forces scrolling all the way back up to view it.
2. **Sidebar overwhelmed by ungrouped/verbose rows:** every diagram renders its full multi-line `RelativePath` beneath the name, all kind groups are flat and permanently expanded, there is no filter/search box, and models under `tests/` flood production models in repos like `timewarp-ramani`.
3. **Show Source column is way too narrow:** `.diagram-panes.with-source` places the source viewer in a side-by-side right column (`3fr 2fr`). In a browser with vertical tabs plus the DevTools nav rail plus the Diagrams sidebar, adding a fourth/fifth vertical column leaves the C# source unreadable.
4. **Why task 014 missed it:** task `014`'s Playwright test and evidence screenshots only exercised the 3-diagram fixture (`tests/fixtures/diagrams/sample-repository`) at wide viewport dimensions, never a long diagram list or realistic browser width with vertical tabs.

Fix the layout so the diagram list and diagram stage scroll independently inside the shell's viewport height, make the sidebar scannable and filterable for large repositories, and verify against a many-diagram list in Playwright.

## Requirements

### Independent Split-Pane Layout

- Lock `.diagrams` to the shell content viewport height (`height: 100%; min-height: 0; overflow: hidden;` with `box-sizing: border-box`) so `.diagrams-body` fills the remaining height below the header/chooser without growing the page.
- Give `.diagram-list` its own independent vertical scroll (`min-height: 0; overflow-y: auto;`) so scrolling down to pick a diagram at the bottom of a 40+ item list never moves `.diagram-main` out of view.
- Give `.diagram-main` and `.diagram-panes` proper flex/grid height (`min-height: 0;`) so the selected diagram's heading, toolbar, and SVG viewport remain immediately visible in the viewport regardless of which item is clicked in the sidebar.
- **Stack the source viewer below the diagram (full width):** when **Show source** is enabled, `.diagram-panes.with-source` lays out vertically (diagram viewport on top, source pane underneath across the full width of `.diagram-main`, each with bounded height and independent scrolling) instead of squeezing a side-by-side right column.
- Add a **Hide list / Show list** toggle button to collapse `.diagram-list` so the user can reclaim horizontal width for wide diagrams or source code (especially alongside vertical browser tabs and the DevTools nav rail).
- Keep `RepoExplorer` and `State` scrolling/layout untouched.
- Verify the layout works cleanly in both dark and light themes (including themed scrollbars).

### Sidebar Usability for Large Repositories

- Add a **filter input** at the top of `.diagram-list` (client/state-filtered by diagram name or relative path, case-insensitive, instant update, with a clear action or count of matches).
- Make each diagram kind a **collapsible group** (`<details open>` by default) displaying its item count in the summary (e.g., `State machines (18)`, `Class models (24)`).
- Add a **Hide test models** toggle (defaulting to hiding or easily toggling models whose relative path starts with `tests/` or contains `/tests/` — show how many test models are hidden when enabled so nothing disappears silently).
- Make sidebar items **compact**: keep the name on one line and truncate the path with `text-overflow: ellipsis; white-space: nowrap; overflow: hidden;` (showing the full `RelativePath` in `title`), instead of wrapping long paths across 3–4 lines.
- All interactions stay `TimeWarp.State` actions on `DiagramsState` (consistent with task `014`).

### Verification and Tests

- Add/update bUnit tests in `tests/timewarp-dev-tools-tests/` covering:
  - Filtering by name and path.
  - Collapsible kind group counts.
  - Hiding/showing `tests/` models toggle.
- Add a Playwright browser test against the standalone host with a **many-diagram list** (at least 30–40 models, e.g., fixture or `timewarp-ramani` / multi-model fixture) that explicitly asserts:
  - `.diagram-list` scrolls independently (`scrollHeight > clientHeight`), while `.devtools-content` does not scroll vertically (`scrollHeight <= clientHeight`).
  - Scrolling `.diagram-list` to the last diagram and clicking it keeps `.diagram-main` and the rendered SVG viewport **within the visible browser viewport** (bounding box top/bottom inside viewport without scrolling the page back up).
  - Enabling **Show source** places the source pane **below** the diagram viewport at full `.diagram-main` width (not beside it in a thin right column), and collapsing the sidebar widens `.diagram-main`.
- Capture fresh Playwright evidence screenshots in both dark and light themes showing a long list scrolled near the bottom with the selected diagram visible beside it, plus **Show source** stacked below the diagram.
- Keep all existing `Diagrams`, `RepoExplorer`, `State`, and ingest CORS tests green.
- Do not bump the repo version and do not cut a release.

## Acceptance criteria

- [ ] On a 30+ diagram repository, `.diagram-list` scrolls independently on the left and `.diagram-main` stays fixed in view on the right; clicking the bottom-most diagram requires zero page scroll-back.
- [ ] **Show source** renders stacked full-width below the diagram viewport (not in a narrow right column), and a toggle collapses/expands the sidebar list.
- [ ] The sidebar has a working name/path filter, collapsible kind groups with counts, a toggle for `tests/` models, and compact single-line path truncation with full path on hover.
- [ ] A Playwright test with a long diagram list verifies `.diagram-list` independent scrolling and that selecting the bottom item keeps the SVG viewport visible in the browser viewport.
- [ ] `./bin/dev build` and the `Diagrams`, `RepoExplorer`, `State`, and standalone host Jaribu runfile tests pass.

## Checklist

- [ ] Lock `.diagrams` / `.diagrams-body` to shell viewport height with independent `.diagram-list` and `.diagram-main` scrolling
- [ ] Stack **Show source** full-width below the diagram viewport and add a sidebar collapse/expand toggle
- [ ] Add sidebar search filter, collapsible kind groups with counts, `tests/` models toggle, and compact single-line path truncation
- [ ] Add bUnit tests for filtering, counts, and test-model toggle
- [ ] Add Playwright test + dark/light evidence screenshots with a 30+ diagram list confirming no scroll-back bug

## Session

- Created: 264285 (2026-12-14)

## Notes

- Origin: Steven 2026-12-14, testing `/diagrams` from task `014` against `timewarp-ramani` and `timewarp-architecture`: "you get overwhelmed on the left with the diagrams up at the top, so you have to click down, then scroll back up, and so forth." Also flagged that Show Source in a right-hand column is way too narrow when using vertical browser tabs + DevTools nav + Diagrams sidebar.
- Check `DiagramViewport.razor.css` too so the SVG canvas uses the available vertical height cleanly inside the bounded `.diagram-main` pane instead of leaving dead space or clipping the toolbar.
