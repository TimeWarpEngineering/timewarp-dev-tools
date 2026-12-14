# Round 2 — merged findings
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
- File: source/timewarp-dev-tools-diagrams/components/DiagramSourcePane.razor.css:72
- Description: Round 1: long source lines were clipped because `.source-lines` had no `min-width: 0`, so the list grew to the longest line and its own overflow never started. Re-checked on the fix delta. `.source-lines` now sets `min-width: 0`, and each `.source-line` is `width: max-content; min-width: 100%`. The layout browser test asserts the list's right edge is inside the pane, `scrollWidth` is greater than `clientWidth`, and setting `scrollLeft` to `scrollWidth` returns a value greater than 0.
- Suggestion: carried from round 1; the fix matches it.
- Source: general
- Disposition notes: fixed, re-verified in round 2. `evidence/diagram-source-pane-scrolled.png` and both `evidence/diagrams-show-source-*.png` show the fixture comments ending inside the pane. The unscrolled shots (`evidence/diagram-source-pane.png`, `evidence/diagrams-viewport.png`) are scroll position 0, so the start of a long line still meets the right edge.

### M2 — Severity: bug — Status: fixed
- File: source/timewarp-dev-tools-diagrams/wwwroot/diagrams-viewport.js:124
- Description: Round 1: Show source shrank the stage and left the drawing at the scale fitted to the taller stage, so the lower states were clipped. Re-checked on the fix delta. A ResizeObserver on the stage calls `fit` when the size changes, `autoFit` is set, and no drag is active. Zoom, wheel, drag and Reset clear `autoFit`. Fit sets it. Switching diagrams restores a saved view only when that view was manual; an automatic view refits. The layout test waits until the SVG box is inside the stage after Show source and after Hide list. The invalid-edit test zooms first, and the commit says why that zoom is there.
- Suggestion: carried from round 1; the fix matches it.
- Source: general
- Disposition notes: fixed, re-verified in round 2. `evidence/diagrams-viewport.png` and `evidence/diagram-source-pane.png` show delivery-confirmation at 59% with Pending, Active and Finished inside the stage. The themed show-source shots show credit-hold at 60% the same way.

## Duplicates / conflicts

- One reviewer. M1 and M2 are the round 1 ids, carried forward. No new findings.

## Evidence

Viewed each file as a product page (title against the content, placement, and copy). All are 1280×800 stills of the anonymous standalone host.

- `evidence/diagram-source-pane.png` — Title "Diagrams" matches the selected drawing, delivery-confirmation. Show source stacks the source pane under the diagram at the column width, and the button reads "Hide source". The drawing is at 59% with Pending, Active and Finished inside the stage. The source header shows the path and "Copy source". The list is at the start of the lines, so the long comments meet the right edge of the pane ("in t", "machine frc"). Sidebar copy matches the page: "37 of 45", "Hide test models" checked, "8 test models hidden".
- `evidence/diagram-viewport.png` — Title "Diagrams". The list is hidden and the button reads "Show list". delivery-confirmation fills the tall stage at 116%: Pending, Active, Finished, and the three signal labels, with the toolbar above. The button reads "Show source". Copy Mermaid is present because this diagram has Mermaid text. The "100%" control is actual size (its title is "Actual size"); the zoom readout is the separate "116%".
- `evidence/diagrams-page.png` — Title "Diagrams" matches the sidebar and the selected vehicle-registry class diagram. The list is at the bottom item, "37 of 45", "Hide test models" checked, "8 test models hidden", button "Show source", zoom 117%. The drawing sits beside the list. Both class names and their members are readable. The composition label is partly covered by the VehicleRegistry box; the visible fragment reads "dRegistry 1". That still is unchanged from round 1 and is the fixture SVG's own label placement.
- `evidence/diagrams-viewport.png` — Title "Diagrams". Same show-source composition as the source-pane shot: delivery-confirmation refitted to 59% right after Show source, Pending, Active and Finished inside the stage with space under Finished. Toolbar copy is "Fit", "100%", "Copy SVG", "Download .svg", "Download .png", "Copy Mermaid". The source list is at the start of the lines.
- `evidence/plugin-host.png` — Route and title are "Repo explorer", and the nav item is selected. The body is the project list for many-repository ("3 projects, 204 types, 0 routes", "No [ApiRoute] routes found."). The fleet-domain card is complete. The fleet-workflows card continues past the bottom of the viewport, which is the tall page the shell content scrolls. "Outside slices" is the slice name and "Outside" is the tier label. This page is outside the fix delta.
- `evidence/diagram-source-pane-scrolled.png` — Same Diagrams page as the source-pane shot, source list scrolled to its right end. The comments end inside the pane: "many-repository fixture." and "only name things." The path `delivery-confirmation-machine.cs` is fully visible, and "Copy source" stays in the header. The line-number gutter scrolls with the line.
- `evidence/diagrams-show-source-dark.png` — Dark theme. Title "Diagrams", credit-hold selected, "Hide source", zoom 60%. Pending, Active and Finished sit inside the stage. The source list is scrolled to the ends of the long comments. "Copy source" is in the source header. The repository path is the test's temp copy under `/tmp/diagrams-layout-…`.
- `evidence/diagrams-show-source-light.png` — Light theme of that same show-source composition. Title, placement, and copy agree, including the refitted drawing and the scrolled comment endings.
- `evidence/diagrams-long-list-dark.png` — Dark theme, list scrolled to vehicle-registry, drawing beside it at 117%, "Show source", "37 of 45". Title, placement, and copy agree with diagrams-page.png.
- `evidence/diagrams-long-list-light.png` — Light theme of that long-list composition. Title, placement, and copy agree.
