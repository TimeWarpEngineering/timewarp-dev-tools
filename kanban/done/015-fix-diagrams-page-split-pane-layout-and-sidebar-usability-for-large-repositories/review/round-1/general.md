# Round 1 — general
**Date:** 2026-12-14
**Scope reviewed:** branch `task/015-fix-diagrams-page-split-pane-layout-and-sidebar` vs `master`, the Diagrams page, viewport, source pane, and PluginHost height change, the new sidebar state and tests, and the evidence screenshots named in merged.md

## Summary

The page now fills the shell content height, the sidebar scrolls on its own, and Show source sits under the diagram at the column width. The sidebar filter, kind counts, test-model toggle, and Hide list control match the task and are covered by the new bUnit tests. The recorded build and test list covers the Diagrams files and the Repo Explorer, State, ingest CORS, and standalone host runs the acceptance criteria name. Two layout bugs show up on the evidence pages: long source lines are clipped with no way to scroll them, and opening Show source leaves the diagram at the previous fit scale so the lower states are cut off.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-dev-tools-diagrams/components/DiagramSourcePane.razor.css:69
- Description: Long source lines are cut off at the right edge of the source pane and cannot be scrolled. `.source-pane` is a column flex container with `overflow: hidden` (line 7) and `min-width: 0`. `.source-lines` is the scrolling child (`flex: 1 1 auto`, `overflow: auto`, `white-space: pre`) but it has no `min-width: 0`. Its automatic minimum width is the longest line, so the list grows to that width, its own overflow never starts, and the pane clips the glyphs. The fixture comment `// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.` is cut mid-phrase in `evidence/diagram-source-pane.png`, `evidence/diagrams-show-source-dark.png`, and `evidence/diagrams-show-source-light.png`. That is the unreadability this task set out to fix. `diagrams-layout.browser.cs` only asserts that `overflow-y` computes to `auto` and that the pane box is inside the viewport, which stays true while the text is clipped. Vertical scrolling is in better shape because `.source-lines` does set `min-height: 0`. A targeted read of those PNGs (Python stdlib PNG decode, then an ASCII brightness crop of the source pane) was used to confirm the glyphs meet the pane border. Reason: the stills might have been hiding an overlay scrollbar.
- Suggestion: Set `min-width: 0` on `.source-lines` so the list takes the pane width and `overflow: auto` scrolls horizontally. Assert in the browser test that a long line's scroll width is greater than the list's client width, or that scrolling the list reveals the end of that line.
- Status: open

### Issue 2 — Severity: bug
- File: source/timewarp-dev-tools-diagrams/wwwroot/diagrams-viewport.js:43
- Description: Show source shrinks the diagram stage and the drawing stays at the scale fitted to the taller stage, so the lower states are clipped. `fit` runs on attach (line 43) and when `data-diagram-id` changes (`onMutations`). Nothing observes the stage size. This change sizes the stage with flex (`DiagramsPage.razor.css` `.diagram-panes.with-source ::deep .diagram-viewport` is `flex: 3 1 0`, and `.viewport-stage` is `overflow: hidden` instead of a fixed `60vh`). Opening Show source does not change the diagram id, so the 117% fit is left in place. `evidence/diagram-viewport.png` shows delivery-confirmation whole (Pending, Active, Finished) in the tall stage. `evidence/diagram-source-pane.png` and both `evidence/diagrams-show-source-*.png` shots cut that kind of machine off at the stage's bottom border. The same PNG crop confirmed the stage border cuts the drawing. The browser test checks that the stage element is inside the window, not that the drawing fits the stage after the source pane opens.
- Suggestion: Refit when the stage size changes and the user has not panned or zoomed away from the last automatic fit. A ResizeObserver on the stage is enough. Keep a manual pan if that is the current contract; the bug is the automatic fit going stale when Show source (or any later flex resize) changes the stage.
- Status: open
