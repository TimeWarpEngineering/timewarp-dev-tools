# Round 2 — general
**Date:** 2026-12-14
**Scope reviewed:** The delta since round 1, commit `e3306f4` (`source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs`, `glossary.md`, `tests/timewarp-dev-tools-tests/diagram-catalog.reread.cs`, and the move out of `tests/timewarp-dev-tools-tests/diagram-readers.read.cs`), plus the Results record landed with it. The five screenshots named for this round were judged as product pages. `## Goal (implementer restatement)` was compared with the original requirements and acceptance criteria. Build, test, and audit were not re-run.

## Summary

Round 1's M1 and M2 are fixed, and the fix does not add a new defect. `DiagramCatalogBuilder.Reread` parses a file that already had models even when no reader marker remains, and a read that throws is stored as an error diagnostic, so those models stay in the catalog with the last good SVG, marked stale. A model leaves the catalog only when its file is gone, or the file is read, parses, and no longer holds it. `BrokenNamedLine_Should_KeepTheLastGoodDrawingStale` and `UnreadableFile_Should_KeepTheLastGoodDrawingStale` cover the two holes, and the two live-reload tests that moved into `diagram-catalog.reread.cs` still assert the same outcomes. The glossary now has a Diagrams viewer row, and `viewer` stays the ingest plugin. The recorded fix-pass results cover this delta (`./bin/dev build`, `diagram-catalog.reread.cs` 4/4, `diagram-readers.read.cs` 14/14). The pages in the screenshots still match the plugin. No new issues.

One targeted check, not a finding: `UnreadableFile` returns early when the file can still be read (root). A one-off check as uid 1000 created a file, set its mode to `000`, and `open` raised `PermissionError`, so on this machine the test takes the assertion path. The Jaribu file was not run.

## Issues

None.
