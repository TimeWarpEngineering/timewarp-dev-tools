# Round 2 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

None.

## Resolved prior

Round 1 raised no findings. Nothing to carry forward.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Gates were not re-run. The delta's record in `## Results` / `### How to validate` is `./bin/dev build` green and `repo-explorer-progress.render.cs` 3 passed, eight runs in a row. A read of bUnit 2.15.2 (`RenderedComponentWaitForHelperExtensions.WaitForAssertionAsync` and `WaitForAssertionHelper`) confirmed the new call awaits the same assertion helper the old call blocked on. These two screenshots were opened and judged as product pages. They are unchanged since round 1.

### evidence/repo-explorer-matrix.png

Light theme, route on timewarp-architecture. The shell title is "Repo explorer". The view switch shows **Features × projects** current and **Detail** not. The pane heading is "Features × projects", and the content is that matrix: slice labels down the left, rotated project names across the top, counts in the cells, blank cells where a project has no slice of that label, and a Total column. The bar reads "43 labels · 33 projects · 22 test projects hidden (Hide tests)", the same 22 the sidebar's Hide tests line reports, and the project list says 33 of 55. The tree still highlights Applications (314), and the Applications row total is 314. Identity is the next row at 266. Long project names end in an ellipsis; that is the truncation `## Results` already measured. Placement is the detail pane beside the tree, under the repository bar. The copy matches the view.

### evidence/repo-explorer-labels-identity.png

Light theme, route `/repo-explorer/labels/identity`. The pane title is "Identity". The breadcrumbs are timewarp-architecture › Features × projects › Identity. The facts are Projects 4 and Types 266. The four rows are web-application 78, web-contracts 99, web-server 12, and web-spa 77, each tier product, and 78+99+12+77 is 266, the same total as the Identity row on the matrix. **Detail** is current in the view switch: this pane is the label, not the matrix. The Slice column repeats "Identity" because each of those links is that project's slice. The tree has no highlighted row, which matches a label not being a tree node. Placement and copy match the pane.
