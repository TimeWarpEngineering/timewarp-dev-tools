# Round 1 — merged findings
**Date:** 2026-12-14
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-dev-tools-diagrams/components/DiagramSourcePane.razor.css:69
- Description: Long source lines are cut off at the right edge of the source pane and cannot be scrolled. `.source-pane` is a column flex container with `overflow: hidden` (line 7) and `min-width: 0`. `.source-lines` is the scrolling child (`flex: 1 1 auto`, `overflow: auto`, `white-space: pre`) but it has no `min-width: 0`. Its automatic minimum width is the longest line, so the list grows to that width, its own overflow never starts, and the pane clips the glyphs. The fixture comment `// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.` is cut mid-phrase in `evidence/diagram-source-pane.png`, `evidence/diagrams-show-source-dark.png`, and `evidence/diagrams-show-source-light.png`. That is the unreadability this task set out to fix. `diagrams-layout.browser.cs` only asserts that `overflow-y` computes to `auto` and that the pane box is inside the viewport, which stays true while the text is clipped. Vertical scrolling is in better shape because `.source-lines` does set `min-height: 0`. A targeted read of those PNGs (Python stdlib PNG decode, then an ASCII brightness crop of the source pane) was used to confirm the glyphs meet the pane border. Reason: the stills might have been hiding an overlay scrollbar.
- Suggestion: Set `min-width: 0` on `.source-lines` so the list takes the pane width and `overflow: auto` scrolls horizontally. Assert in the browser test that a long line's scroll width is greater than the list's client width, or that scrolling the list reveals the end of that line.
- Source: general
- Disposition notes: fixed. `.source-lines` sets `min-width: 0`, so the list takes the pane width and scrolls sideways; each `.source-line` is `width: max-content; min-width: 100%` so a highlight spans the scrolled width. `diagrams-layout.browser.cs` now asserts the list's right edge is inside the pane, its scroll width exceeds its client width, and `scrollLeft` moves. Evidence: `evidence/diagram-source-pane-scrolled.png`, `evidence/diagrams-show-source-*.png`.

### M2 — Severity: bug — Status: fixed
- File: source/timewarp-dev-tools-diagrams/wwwroot/diagrams-viewport.js:43
- Description: Show source shrinks the diagram stage and the drawing stays at the scale fitted to the taller stage, so the lower states are clipped. `fit` runs on attach (line 43) and when `data-diagram-id` changes (`onMutations`). Nothing observes the stage size. This change sizes the stage with flex (`DiagramsPage.razor.css` `.diagram-panes.with-source ::deep .diagram-viewport` is `flex: 3 1 0`, and `.viewport-stage` is `overflow: hidden` instead of a fixed `60vh`). Opening Show source does not change the diagram id, so the 117% fit is left in place. `evidence/diagram-viewport.png` shows delivery-confirmation whole (Pending, Active, Finished) in the tall stage. `evidence/diagram-source-pane.png` and both `evidence/diagrams-show-source-*.png` shots cut that kind of machine off at the stage's bottom border. The same PNG crop confirmed the stage border cuts the drawing. The browser test checks that the stage element is inside the window, not that the drawing fits the stage after the source pane opens.
- Suggestion: Refit when the stage size changes and the user has not panned or zoomed away from the last automatic fit. A ResizeObserver on the stage is enough. Keep a manual pan if that is the current contract; the bug is the automatic fit going stale when Show source (or any later flex resize) changes the stage.
- Source: general
- Disposition notes: fixed. `diagrams-viewport.js` keeps an `autoFit` flag (set by Fit and the first fit, cleared by zoom, wheel, drag and Reset) and a ResizeObserver on the stage refits when the stage size changes and the view is still automatic. A saved per-diagram view restores only when it was manual; an automatic one refits. `diagrams-layout.browser.cs` waits for the drawing to sit inside the stage after Show source and after Hide list. `diagrams-host.browser.cs` invalid-edit test zooms once first, so its kept-view assertion tests a manual view (the error banner shrinks the stage). Evidence: `evidence/diagram-source-pane.png` (59% fit, all three states inside the stage).

## Duplicates / conflicts

- One reviewer. M1 is general issue 1. M2 is general issue 2.

## Evidence

Viewed each file as a product page (title against the content, placement, and copy). All eight are 1280×800 stills of the anonymous standalone host on the many-repository fixture.

- `evidence/diagrams-page.png` — Title "Diagrams" matches the sidebar and the selected drawing. The list is scrolled to vehicle-registry, which is highlighted, with "37 of 45", Hide test models checked, and "8 test models hidden". Paths are one truncated line. The class diagram sits in the stage beside the list, so the old page-scroll-back failure is gone. The right class is close to the stage edge and still inside it. Zoom reads 117%. Copy ("Filter by name or path", "Hide list", "Show source") matches the controls.
- `evidence/diagram-viewport.png` — Same Diagrams title, list hidden, button reads "Show list". delivery-confirmation is fully in the stage: Pending, Active, and Finished, with the toolbar above it. Placement matches Hide list. Copy matches.
- `evidence/diagram-source-pane.png` — Title still "Diagrams". Show source stacks the source pane under the diagram at the column width, and the button reads "Hide source". The delivery-confirmation drawing is cut on the stage's bottom border (see M2). Source lines run into the pane's right border (see M1). "Copy source" is in the source header. The sidebar copy matches diagrams-page.png.
- `evidence/plugin-host.png` — Route and title are "Repo explorer", and the body is the project list for many-repository ("3 projects, 204 types, 0 routes", "No [ApiRoute] routes found."). The fleet-workflows card continues past the bottom of the viewport, which is the tall-page case the shell is supposed to scroll. The repeated word in "Outside slices Outside" is not part of this diff.
- `evidence/diagrams-long-list-dark.png` — Same page as diagrams-page.png in the dark theme, list at vehicle-registry, drawing beside it. Title, placement, and copy agree. Chrome and the stage follow the dark tokens.
- `evidence/diagrams-long-list-light.png` — Same composition as the dark long-list shot, light theme. Title, placement, and copy agree.
- `evidence/diagrams-show-source-dark.png` — Dark theme, credit-hold selected, source stacked under the diagram. The machine is cut at the bottom of the stage and the source comment is cut at the right edge, same failures as diagram-source-pane.png. Title and the Hide source / Hide list labels are right.
- `evidence/diagrams-show-source-light.png` — Light theme of the same show-source composition. Same title, placement, copy, and the same two clips.
