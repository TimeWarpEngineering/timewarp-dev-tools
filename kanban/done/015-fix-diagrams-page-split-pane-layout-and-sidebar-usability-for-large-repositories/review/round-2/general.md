# Round 2 — general
**Date:** 2026-12-14
**Scope reviewed:** delta since round 1 (`dc47aa4..HEAD`): source-line horizontal scroll, stage ResizeObserver refit, the two browser tests, and the evidence screenshots named in merged.md

## Summary

The fix pass does what round 1 asked. `.source-lines` has `min-width: 0`, and each `.source-line` is `width: max-content; min-width: 100%`, so a long line scrolls inside the pane. `diagrams-viewport.js` keeps an `autoFit` flag and refits from a ResizeObserver on the stage while that flag is set; zoom, wheel, drag and Reset clear it, and Fit sets it again. A saved per-diagram view is restored only when it was manual. The layout browser test waits until the drawing sits inside the stage after Show source and after Hide list, and it asserts the source list's box is inside the pane, its scroll width exceeds its client width, and `scrollLeft` moves. The invalid-edit host test zooms once before the banner, and the commit states why: an automatic fit now refits when the banner shrinks the stage, and the kept-view check is for a manual view. The fix-pass `## Results` record a passing build and those two browser files (3/3 and 7/7). No new defect on this delta.

The Goal restatement is narrower than the task (it names the Diagrams test files and omits themed scrollbars). That misread is already under `## Learnings`. The recorded Results still list the Repo Explorer, State, standalone host, and ingest CORS runs, and the list and source panes set `scrollbar-color`.

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-dev-tools-diagrams/components/DiagramSourcePane.razor.css:72
- Re-check: the scrolled stills show the fixture comments ending inside the pane (`many-repository fixture.` and `only name things.`). The unscrolled stills still show the start of those lines at the pane edge, which is scroll position 0. `diagrams-layout.browser.cs` asserts `scrollWidth > clientWidth` and a non-zero `scrollLeft`.

### M2 — Severity: bug — Status: fixed
- File: source/timewarp-dev-tools-diagrams/wwwroot/diagrams-viewport.js:124
- Re-check: with Show source open, delivery-confirmation and credit-hold sit at 59% or 60% and Pending, Active and Finished are inside the stage, with space under Finished. `onStageResize` calls `fit` only when `autoFit` is set and no drag is in progress.

## Issues

<!-- No new issues. -->
