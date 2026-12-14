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

- [x] On a 30+ diagram repository, `.diagram-list` scrolls independently on the left and `.diagram-main` stays fixed in view on the right; clicking the bottom-most diagram requires zero page scroll-back.
- [x] **Show source** renders stacked full-width below the diagram viewport (not in a narrow right column), and a toggle collapses/expands the sidebar list.
- [x] The sidebar has a working name/path filter, collapsible kind groups with counts, a toggle for `tests/` models, and compact single-line path truncation with full path on hover.
- [x] A Playwright test with a long diagram list verifies `.diagram-list` independent scrolling and that selecting the bottom item keeps the SVG viewport visible in the browser viewport.
- [x] `./bin/dev build` and the `Diagrams`, `RepoExplorer`, `State`, and standalone host Jaribu runfile tests pass.

## Goal (implementer restatement)

Make `/diagrams` usable on a repository with dozens of models. The page must fit the shell's content
height: the sidebar list scrolls on its own and the selected diagram (heading, toolbar, SVG stage)
stays on screen whichever item is clicked, with no page scroll-back. Show source stacks the source
pane under the diagram at full width instead of a thin right column, and a Hide list / Show list
button collapses the sidebar. The sidebar gets a name/path filter with a match count, collapsible
kind groups with item counts, a Hide test models toggle (with a count of what it hides), and compact
one-line names and ellipsised paths with the full path on hover. Every interaction is a
`DiagramsState` action.

Done when: bUnit tests cover the filter (name and path), group counts and collapse, and the test-model
toggle; a Playwright test against the standalone host on a 40+ model fixture asserts the list scrolls
while `.devtools-content` does not, the last item's diagram stays inside the browser viewport, the
source pane sits below the diagram at full width, and hiding the list widens `.diagram-main`; dark
and light evidence screenshots exist; `./bin/dev build` and the Diagrams test files pass. No version
bump, no release.

## Checklist

- [x] Lock `.diagrams` / `.diagrams-body` to shell viewport height with independent `.diagram-list` and `.diagram-main` scrolling
- [x] Stack **Show source** full-width below the diagram viewport and add a sidebar collapse/expand toggle
- [x] Add sidebar search filter, collapsible kind groups with counts, `tests/` models toggle, and compact single-line path truncation
- [x] Add bUnit tests for filtering, counts, and test-model toggle
- [x] Add Playwright test + dark/light evidence screenshots with a 30+ diagram list confirming no scroll-back bug

## Session

- Created: 264285 (2026-12-14)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 07b0797f-2e77-437f-8ac9-5519a5e92912, max-turns 500, Done — 2026-12-14T02:50:49Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 970d8ca7-3ab3-4ada-919f-8d5f6d504c1a, max-turns 500, Done — 2026-12-14T02:52:38Z
- Review oracle: grok, session 01a27277-6d58-72b2-92c5-abd0851684fc, effort 3, roster general, round 1 (2026-12-14)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27277-6d58-72b2-92c5-abd0851684fc, max-turns 200, artifacts general.md, merged.md — 2026-12-14T03:02:41Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7a599c13-f140-4b01-bbeb-b93881f02e34, max-turns 500, Done — 2026-12-14T03:07:34Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session b3c8718e-60d4-40e0-a918-97c84be585ff, max-turns 500, Done — 2026-12-14T03:08:45Z
- Review oracle: grok, session 01a27286-2b01-7cb0-921e-9813a7eae4d9, effort 2, roster general, round 2 (2026-12-14)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27286-2b01-7cb0-921e-9813a7eae4d9, max-turns 120, artifacts review/round-2/general.md, review/round-2/merged.md, review/disposition.md — 2026-12-14T03:15:47Z

## Results

The Diagrams page now fits the shell's content height and never grows the page: the sidebar list
scrolls on its own, and the selected diagram (heading, toolbar, SVG stage) stays in view whichever
item is clicked, so a click at the bottom of a 40-model list needs no scroll-back. **Show source**
stacks the source pane under the diagram at the column's full width, with the two sharing the height
and each scrolling on its own. A **Hide list / Show list** button collapses the sidebar. The sidebar
has a sticky name/path filter with an "N of M" count and a Clear button, collapsible kind groups with
item counts (`<details>` whose summary click dispatches a state action), a **Hide test models** toggle
(on by default, printing "N test models hidden"), and compact rows: the name and path are one line
each, the path is cut with an ellipsis, and the button's title holds the full path. The selected
diagram's heading stays on one line too (the reference gives way with an ellipsis). Every interaction
is a `DiagramsState` action (`SetFilter`, `ToggleTestModels`, `ToggleKindGroup`, `ToggleList`), and the
sidebar contents come from a pure `DiagramListView`. The first selection now prefers a model outside
`tests/`. One shell change was needed: `PluginHost.razor.css` gives `.plugin-host` the content area's
height, so a page can bound itself with `height: 100%`. Pages taller than that (Repo Explorer, State)
still overflow into `.devtools-content` and scroll as before; their tests pass. A new fixture,
`tests/fixtures/diagrams/many-repository`, has 26 state machines and 10 class models under `source/` plus
8 models under `tests/`. No version bump and no release.

Evidence (see `evidence/readme.md`):
[long list, dark](evidence/diagrams-long-list-dark.png),
[long list, light](evidence/diagrams-long-list-light.png),
[show source, dark](evidence/diagrams-show-source-dark.png),
[show source, light](evidence/diagrams-show-source-light.png).
Per touched page or component, captured with `playwright-cli` from `./bin/dev run` on the
many-repository fixture:
[DiagramsPage](evidence/diagrams-page.png),
[DiagramViewport](evidence/diagram-viewport.png),
[DiagramSourcePane](evidence/diagram-source-pane.png),
[PluginHost on /repo-explorer](evidence/plugin-host.png).

Gates (each run once on the final tree; `./bin/dev test` has no file parameter, so each file ran with
`dotnet run --file`, one after another):

- `./bin/dev build`: pass (0 warnings, 0 errors; includes the multi-file test project)
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs`: pass 5/5 (new; bUnit filter, counts, collapse, test-model toggle, list toggle)
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-layout.browser.cs`: pass 3/3 (new; Playwright, many-repository, dark and light)
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs`: pass 12/12 (covers DiagramsPage)
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-host.browser.cs`: pass 7/7 (covers DiagramsPage, viewport)
- `dotnet run --file tests/timewarp-dev-tools-tests/plugin-host.error-boundary.cs`: pass 3/3 (covers PluginHost)
- `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs`: pass 6/6 (shell, Repo Explorer, State in the browser)
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs`: pass 12/12
- `dotnet run --file tests/timewarp-dev-tools-tests/state-plugin.render.cs`: pass 4/4
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-ingest-cors.cs`: pass 8/8
- `./bin/dev deps check`: not run (no package reference changed; the dev CLI has no such command)

Review round 1 (effort 3, roster general) is `review/round-1/merged.md`; framework `review/review-framework.md`. Both bugs are fixed in the fix pass:
M1 (long source lines clipped): `.source-lines` gets `min-width: 0`, so the list keeps the pane's width and scrolls sideways.
M2 (Show source left the drawing at the fit for the taller stage): the viewport script refits on a stage ResizeObserver while the view is still the automatic fit; a zoom, pan or Reset makes it manual and a resize leaves it alone.
Fix-pass evidence: [diagrams-viewport.js refit after Show source](evidence/diagrams-viewport.png), [DiagramSourcePane](evidence/diagram-source-pane.png), [DiagramSourcePane scrolled to the line end](evidence/diagram-source-pane-scrolled.png), and the retaken [show source, dark](evidence/diagrams-show-source-dark.png) / [light](evidence/diagrams-show-source-light.png).

Fix-pass gates (review round 1; `./bin/dev test` has no file parameter):

- `./bin/dev build`: pass (0 warnings, 0 errors)
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-layout.browser.cs`: pass 3/3 (edited; drawing inside the stage after Show source and Hide list, source lines scroll sideways; run with `DIAGRAMS_EVIDENCE_DIRECTORY` to retake the four themed shots)
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-host.browser.cs`: pass 7/7 (edited; invalid-edit test zooms first so its kept-view check is a manual view)

Review disposition (round 2, effort 2, roster general): clean. Final counts are bug 0 open / 2 fixed, suggestion 0, nit 0. M1 and M2 stay fixed; round 2 found nothing new. Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

Smoke:

1. `./bin/dev run tests/fixtures/diagrams/many-repository` (restore the fixture first with
   `dotnet restore tests/fixtures/diagrams/many-repository/many-repository.slnx`), then open
   `http://localhost:5290/diagrams` in a window about 1280 x 800.
2. Scroll the sidebar to the bottom and click **vehicle-registry**.
3. Type `routing` in the filter, then click **Clear**. Uncheck **Hide test models**. Click the
   **State machines** group heading twice.
4. Click **Show source**, then **Hide list**, then **Show list**. Switch the theme to dark and light.

Expect:

- Step 2: only the list scrolls; the page does not, and the vehicle-registry drawing is fully on
  screen beside the list.
- Step 3: the filter shows 4 routing machines and "4 of 45", and Clear restores "37 of 45". With test
  models shown the count is "45 of 45" and the "8 test models hidden" line goes away. The group
  collapses and expands, and its "(26)" count stays.
- Step 4: the source pane sits under the diagram at the same width, and each scrolls on its own.
  The drawing refits to the shorter stage when Show source opens (nothing cut at its bottom edge),
  and a long source line scrolls sideways to its end instead of being clipped. After a zoom or pan,
  Show source keeps that view.
  Hide list removes the sidebar and widens the diagram. Both themes colour the list scrollbar.
- Automated: `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-layout.browser.cs` and
  `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs` pass.

## Review

- Round 1: M1, M2 fixed in the fix pass
- Round 2: Done
## Notes

- Origin: Steven 2026-12-14, testing `/diagrams` from task `014` against `timewarp-ramani` and `timewarp-architecture`: "you get overwhelmed on the left with the diagrams up at the top, so you have to click down, then scroll back up, and so forth." Also flagged that Show Source in a right-hand column is way too narrow when using vertical browser tabs + DevTools nav + Diagrams sidebar.
- Check `DiagramViewport.razor.css` too so the SVG canvas uses the available vertical height cleanly inside the bounded `.diagram-main` pane instead of leaving dead space or clipping the toolbar.

## Learnings

- Misread: the Goal restatement's done-when sentence requires `./bin/dev build` and the Diagrams test files. The task's acceptance criteria also require the Repo Explorer, State, and standalone host Jaribu tests, and the requirements keep the ingest CORS tests green. The restatement also skips themed scrollbars, which the task asks for. The recorded Results still list those runs, and the list and source panes set `scrollbar-color`, so the narrower sentence did not drop the work.
