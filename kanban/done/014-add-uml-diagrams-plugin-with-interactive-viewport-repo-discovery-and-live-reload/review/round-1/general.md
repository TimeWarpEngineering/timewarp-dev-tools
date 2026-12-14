# Round 1 — general
**Date:** 2026-12-14
**Scope reviewed:** branch `task/014-add-uml-diagrams-plugin-with-interactive-viewport` vs `master`, plus the seven screenshots under `evidence/`. Compared `## Goal (implementer restatement)` with the original requirements. Did not re-run build, test, or audit. The implementer's `## Results` record covers `./bin/dev build`, `./bin/dev pack`, and the five Jaribu files named under Gates.

## Summary

The plugin matches the task: it is registered on the standalone host, reuses the Repo Explorer chooser and `MSBuildWorkspace` loader, lists the observed package diagram plus the fixture state machine and class model, and the viewport, theme tokens, exports, source pane, and dimmed last-good drawing are present and covered by the recorded tests for the edits those tests make. Two holes remain. A live re-read that no longer sees a reader marker, or that cannot read the file, drops the diagram instead of keeping the last good SVG. The glossary's `viewer` row now conflicts with how this plugin describes itself.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:163
- Description: A live edit that introduces a syntax error keeps the last good SVG only when the file still contains a reader marker (`Machine.Named` or `ClassModel.Named`). `ReadFile` returns before it parses diagnostics when no marker is present (lines 163–166), and the `IOException` / `UnauthorizedAccessException` catch (lines 156–158) returns the same empty result with `fileSyntaxErrors` left empty. `Reread` keeps previous entries only when `fileSyntaxErrors` is not empty (lines 95–104). Otherwise it removes that file's models. The catalog comment says a chain that no longer parses stays in the catalog, stale, under the file's syntax errors. The acceptance criterion is the same: a syntax or validation error keeps the last good SVG dimmed under the banner. The recorded tests (`BrokenEdit_Should_KeepTheLastGoodDrawingStale`, `InvalidEdit_Should_DimTheLastGoodDrawingUnderTheBanner`) only edit text that still contains `Machine.Named`, so they stay green. An unclosed edit of the `Named` line itself, such as `Machine.Name<DoorState, DoorLog>("door"`, removes `door` instead of dimming it. A read that throws while the editor still holds the file does the same.
- Suggestion: When the file had Ramani entries, keep those entries stale with the new source and the syntax diagnostics whenever the re-read yields no entries and the file does not parse, or the read throws. Parse before deciding the marker is absent. Remove entries only when the file exists, parses, and no longer contains the model.
- Status: open

### Issue 2 — Severity: nit
- File: glossary.md:16
- Description: `viewer` is defined as a plugin that renders published data, and the State inspector is named as that viewer. This change uses `viewer` for something else: the package description, `source/timewarp-dev-tools-diagrams/readme.md`, and the Diagrams page call the plugin a one-way viewer of a repository on disk. It does not render published ingest data. The same word now means two plugins.
- Suggestion: Add a glossary row for the Diagrams viewer (a plugin that draws a local repository and does not take ingest), and keep the State inspector row for published data.
- Status: open
