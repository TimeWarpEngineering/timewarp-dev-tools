# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch `task/027-repo-explorer-features-by-projects-matrix-view` vs `master`: `FeatureMatrix`, `NodeRoute` matrix and label routes, `RepoExplorerState` (`MatrixShown`, `SelectedLabel`, `SetMatrixFilter`), `RepoExplorerMatrix`, the page view switch, the label pane, the two new runfiles, the readme, and the five evidence screenshots. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The matrix is labels against projects, sorted by total with the Outside slices row pinned last, empty cells where a project has no slice of that label, and a Total column. Cells, project headers, and label headers are plain links. Hide tests drops test-project columns, the matrix filter narrows rows, and `/repo-explorer/matrix` keeps the tree selection so Detail and Back return to it. The recorded build and runfiles cover this delta. The screenshots match that page: titles, counts, the pinned headers, the filter, and the Identity label pane. No findings.

## Issues

None.
