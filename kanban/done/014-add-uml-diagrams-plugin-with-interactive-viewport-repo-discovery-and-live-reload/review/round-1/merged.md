# Round 1 — merged findings
**Date:** 2026-12-14
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:163
- Description: A live edit that introduces a syntax error keeps the last good SVG only when the file still contains a reader marker (`Machine.Named` or `ClassModel.Named`). `ReadFile` returns before it parses diagnostics when no marker is present (lines 163–166), and the `IOException` / `UnauthorizedAccessException` catch (lines 156–158) returns the same empty result with `fileSyntaxErrors` left empty. `Reread` keeps previous entries only when `fileSyntaxErrors` is not empty (lines 95–104). Otherwise it removes that file's models. The catalog comment says a chain that no longer parses stays in the catalog, stale, under the file's syntax errors. The acceptance criterion is the same: a syntax or validation error keeps the last good SVG dimmed under the banner. The recorded tests (`BrokenEdit_Should_KeepTheLastGoodDrawingStale`, `InvalidEdit_Should_DimTheLastGoodDrawingUnderTheBanner`) only edit text that still contains `Machine.Named`, so they stay green. An unclosed edit of the `Named` line itself, such as `Machine.Name<DoorState, DoorLog>("door"`, removes `door` instead of dimming it. A read that throws while the editor still holds the file does the same.
- Suggestion: When the file had Ramani entries, keep those entries stale with the new source and the syntax diagnostics whenever the re-read yields no entries and the file does not parse, or the read throws. Parse before deciding the marker is absent. Remove entries only when the file exists, parses, and no longer contains the model.
- Source: general
- Disposition notes:

### M2 — Severity: nit — Status: open
- File: glossary.md:16
- Description: `viewer` is defined as a plugin that renders published data, and the State inspector is named as that viewer. This change uses `viewer` for something else: the package description, `source/timewarp-dev-tools-diagrams/readme.md`, and the Diagrams page call the plugin a one-way viewer of a repository on disk. It does not render published ingest data. The same word now means two plugins.
- Suggestion: Add a glossary row for the Diagrams viewer (a plugin that draws a local repository and does not take ingest), and keep the State inspector row for published data.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Viewed the five screenshots named for this review, plus the two other files in `evidence/`. Gates were not re-run. Two targeted checks, both outside the product tree: a headless Chromium load of a copy of the source-pane CSS (`file:///tmp/source-pane-check.html`) to see whether long lines scroll, and a headless Chromium load of a MutationObserver reproduction (`file:///tmp/viewport-observer-check.html`) because a live-reload export bug was suspected in `diagrams-viewport.js`. `Node.contains` includes the node itself, so a child-list swap of the SVG is seen and `normalize` runs. That suspicion is not a finding.

### evidence/diagram-source-pane.png

The page title is Diagrams, and the content is the door state machine with the source pane open. The title matches. Copy is right for this pane: Hide source, Copy source, path `source/door-model/door-machine.cs`, and line 14 highlighted as the model line. Theme reads System, on a light page. Placement is tight. The viewport toolbar wraps, so Download .png and Copy Mermaid sit on a second row. The visible source is cut mid-token (`Machine.Named<DoorState, Doo`, `A Ramani state machine the Di`). The pane's CSS is `overflow: auto` and `white-space: pre`. The Chromium check at 320px reported scrollWidth 831 against clientWidth 320, so the rest of the line is on a horizontal scroll rather than discarded. The highlighted model line is not readable until that scroll. That is acceptable for a preformatted source pane, and it is not a finding.

### evidence/diagram-viewport.png

This shot is the viewport only, so the shell title is not in frame. The toolbar copy matches the contract: 220%, Fit, 100%, Copy SVG, Download .svg, Download .png, and Copy Mermaid, on one row. The drawing is a zoomed, panned piece of the door machine (Locked, LockDoor [log.CanLock], UnlockDoor). Title is not on this crop; the toolbar labels match what the control does.

### evidence/imports.png

The page title is Diagrams. The content is the Observed packages diagram, not a source listing. The header reads Theme: Dark, and the drawing uses the dark palette. Copy Mermaid is absent, which is correct for this kind. The sidebar groups match (Observed Package Diagram, State Machines, Class Models). The status line reads `sample-repository.slnx: 3 diagrams, read in 2,767 ms.` The drawing shows a `source` folder and the projects door-model and door-contracts. The folder tab sits on the outer package border; that is the Pele layout of the graph, not a chrome error. The page title matches the page.

### evidence/diagrams-page.png

The page title is Diagrams, and the selected diagram is the door state machine. The title matches. Sidebar headings are Observed Package Diagram, State Machines, and Class Models, with door selected and door-parts listed. Copy is clear: Live, Reload, Show source, and the reference `source/door-model/door-machine.cs:14 — door`. Theme reads System, on a light page. Zoom reads 104%. The repository field shows the start of the worktree path and clips the end; the header wraps and the next line carries the rest of the path, broken mid-segment because the root uses `overflow-wrap: anywhere`. The state machine is the main content. The long absolute path is the loudest text in the header, and the folder name is still on the page.

### evidence/diagrams-viewport.png

The page title is Diagrams. The header reads Theme: Dark, and the door-parts class model is drawn in the dark palette. Copy Mermaid is hidden. Zoom reads 110%, with the diagram inside the stage and margin around it. The compartments match the fixture: Finish (Oak, Steel), Door (Name, Finish), Lock (Code), SmartLock (Firmware), the composition ends, and the SmartLock to Lock generalization. `Door : Lock [1]` on Door and `Lock : Door [0..1]` on Lock are what `Ramani.Classes.Pele` `RoleLine` draws for `.Composition("Door", "Door", "1", "Lock", "Lock", "0..1")`, which is the call the replay passes through. The title matches the class model.

### evidence/diagrams.png

Also viewed. Light page, Theme: System, source pane open, door machine fully inside the stage at 104%, read in 1,766 ms. Same source-pane clipping as `diagram-source-pane.png`. Title Diagrams matches the state machine plus source.

### evidence/diagrams-dark.png

Also viewed. The header reads Theme: System, not Theme: Dark, while the chrome and the door-parts diagram use the dark palette (system theme on a dark desktop). Source is hidden. Copy Mermaid is absent. Zoom reads 123%. The title Diagrams matches the class model. The control label and the dark colours agree with a system theme, not with an explicit Dark setting.
