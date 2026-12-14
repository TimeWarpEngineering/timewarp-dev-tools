# Round 1 — general
**Date:** 2026-12-14
**Scope reviewed:** branch `task/017-rfc-where-dev-tools-viewers-and-cross-repo` vs `master`, checked against `## Goal (implementer restatement)` and the original task, plus `evidence/diagrams.png` as a product page.

## Summary

The fold-in matches the resolved RFC. The written rule is one-way layering (foundations, then this platform, then domains) in `documentation/writing-a-plugin.md`, `readme.md`, and `glossary.md`, including the no-move decisions 3A, 4A, and 6A. `TimeWarp.DevTools.Diagrams` keeps the catalog, sidebar, viewport, source pane, and live reload behind `IDiagramModelReader` and `ISolutionDiagramReader`. `DiagramKind` is an open record. The Ramani readers, the Muundo observed-package reader, and the Ramani, Muundo, and Pele package references and pins are gone. The standalone host no longer calls `AddDiagrams`. The readme and the host Design region name timewarp-ganda's DevTools host and task 837 as the one-command diagrams host. The provider tasks exist on the other repos' to-do columns: timewarp-ramani 049 (and it lists the deleted reader tests to port), timewarp-muundo 014, and timewarp-ganda 837.

The implementer restatement matches the original task. The ballot stays in `rfc/rfc.md`. The code change is the fold-in the task asked for. Recorded gates cover the build and the diagrams and standalone-host runfiles that this change touches. The screenshot is the Diagrams test host, and the page matches that claim.

No issues.
