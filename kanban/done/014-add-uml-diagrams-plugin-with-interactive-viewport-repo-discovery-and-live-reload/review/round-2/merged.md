# Round 2 — merged findings
**Date:** 2026-12-14
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:84
- Description: Round 1: a live edit that dropped the reader marker, or a read that threw, removed the file's models instead of keeping the last good SVG dimmed. The fix parses when the file already had models (`parseWithoutMarker`), and an `IOException` or `UnauthorizedAccessException` becomes an error diagnostic at line 0 (the whole file). `Reread` then keeps each missing previous model, stale when it has an SVG, with those diagnostics and the new source, or the previous source when the read threw. A parsed file with no syntax errors and no model is removed, which `BrokenNamedLine` checks by replacing the machine with an empty class. `UnreadableFile` checks the throw path when the process cannot read the file.
- Suggestion: Done in `e3306f4`.
- Source: general
- Disposition notes: Fixed. Read the builder, `diagram-catalog.reread.cs`, and the moved assertions in the diff. The implementer's record says `diagram-catalog.reread.cs` passed 4/4 and `diagram-readers.read.cs` passed 14/14. Those files were not re-run here.

### M2 — Severity: nit — Status: fixed
- File: glossary.md:16
- Description: Round 1: `viewer` meant the State inspector (published ingest) and was also used for the Diagrams plugin (a repository on disk). The glossary now defines `viewer` as the ingest renderer and adds a `Diagrams viewer` row for `/diagrams`, which takes no ingest.
- Suggestion: Done in `e3306f4`.
- Source: general
- Disposition notes: Fixed. The two rows no longer give one word both meanings.

## Duplicates / conflicts

- One reviewer. Nothing to collapse. No new findings.

## Evidence

The fix did not change UI, and the implementer recorded no new screenshot. These five files were opened and judged as the product page. Gates were not re-run. The toolbar's second row in the source-pane shot is `flex-wrap` on `.viewport-toolbar`, which sits above `.viewport-stage`, so the buttons stay in the chrome.

### evidence/diagram-source-pane.png

The page title is Diagrams, and the content is the door state machine with the source pane open. The title matches. Theme reads System, on a light page. The sidebar groups are Observed Package Diagram, State Machines, and Class Models, with door selected. The status line reads `sample-repository.slnx: 3 diagrams, read in 2,767 ms.` The heading is `door` and `source/door-model/door-machine.cs:14 — door`, and the toggle reads Hide source. Zoom reads 104%. The toolbar wraps: Download .png and Copy Mermaid sit on a second row inside the toolbar. The drawing matches `door-machine.cs`: initial state, Closed with `CloseDoor / refuse`, Opened with `entry / log.Add("opened")`, Locked, and the OpenDoor, CloseDoor, and LockDoor `[log.CanLock]` transitions. The source pane shows `source/door-model/door-machine.cs`, Copy source, line numbers, and line 14 highlighted on `Machine.Named`. Long lines are cut at the pane edge; the highlighted model line is the one the contract points at. Copy and placement match this pane.

### evidence/diagram-viewport.png

This shot is the viewport only, so the shell title is not in frame. The toolbar is one row: 220%, Fit, 100%, Copy SVG, Download .svg, Download .png, and Copy Mermaid. The drawing is a zoomed, panned piece of the door machine (Locked, LockDoor `[log.CanLock]`, UnlockDoor, and a state cut off at the left edge). The toolbar labels match the control, and the labels match the machine.

### evidence/imports.png

The page title is Diagrams. The content is the Observed packages diagram. Theme reads Dark, and the drawing uses the dark palette. Copy Mermaid is absent, which is correct for this kind. Zoom reads 157%. The sidebar groups match, and the status line reads `sample-repository.slnx: 3 diagrams, read in 2,767 ms.` The drawing shows a `«folder»` source on the outer package border and the projects door-model and door-contracts. That border placement is the Pele package layout. The absolute repository path wraps in the header and is clipped in the field; the summary still names `sample-repository.slnx`. The title matches the page.

### evidence/diagrams-page.png

The page title is Diagrams, and the selected diagram is the door state machine with the source pane closed (Show source). The title matches. Theme reads System, on a light page. Zoom reads 104%, and the toolbar fits on one row, including Copy Mermaid. Sidebar headings are Observed Package Diagram, State Machines, and Class Models. Live and Reload are in the header. The machine sits in the stage with the same states and transitions as `door-machine.cs`. The repository path wraps in the header. The state machine is the main content.

### evidence/diagrams-viewport.png

The page title is Diagrams. Theme reads Dark, and the door-parts class model uses the dark palette. Copy Mermaid is hidden. Zoom reads 110%, with margin around the drawing. The compartments match `door-class-model.cs`: Finish (Oak, Steel), Door (Name, Finish), Lock (Code `[0..1]`), SmartLock (Firmware), the composition between Door and Lock, and the SmartLock to Lock generalization. The title matches the class model.
