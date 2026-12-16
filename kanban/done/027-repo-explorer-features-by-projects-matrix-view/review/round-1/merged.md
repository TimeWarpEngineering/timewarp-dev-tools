# Round 1 — merged findings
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

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Viewed the five screenshots below. Gates were not re-run. The implementer's `## Results` and `### How to validate` record `./bin/dev build` green and the named runfiles (matrix render 5, matrix browser 2, node-route match 20, tree render 9, routes render 7, route-tree render 5).

A crop of `evidence/repo-explorer-matrix-dark.png` (top of the matrix, and the bottom rows) was used to check one claim: with the view scrolled to the Outside slices row, the project headers are still on screen. They are. That crop is not a separate screenshot.

### evidence/repo-explorer-matrix.png

Light theme, 1886×1030, route `/repo-explorer/matrix` on timewarp-architecture. The shell title and the page heading are "Repo explorer". The view switch shows **Features × projects** current and **Detail** not. The matrix heading is "Features × projects", and the content is that matrix: slice labels down the left, rotated project names across the top, counts in the cells, blank cells where a project has no slice of that label, and a Total column. The bar reads "43 labels · 33 projects · 22 test projects hidden (Hide tests)", the same 22 the sidebar's Hide tests line reports. The tree still highlights Applications (314), and the Applications row total is 314. Identity is the next row at 266. Long project names end in an ellipsis; short names read in full. Placement is the detail pane beside the tree, under the repository bar. The copy matches the view.

### evidence/repo-explorer-matrix-dark.png

Same route and the same bar counts, dark surface, scrolled so the last row is Outside slices. That row is set off in italics under a heavier rule, and its Total is 834, the figure in `## Results`. The project headers and the Total header stay pinned at the top of the matrix while that row is in view. Link blue stays readable on the dark background. Theme in the shell still reads System.

### evidence/repo-explorer-matrix-1280.png

Same route, light theme, 1280×1030. The repository path wraps onto its own line; the counts, the view switch, and the bar actions sit on the next line, with **Features × projects** still current. The matrix shows the label column, about fourteen project columns, and the Total column together, so the Total stays in view while the rest of the projects sit off to the side. Applications 314 and Identity 266 match the wide shot. The tree still highlights Applications. The page is readable at this width; the long project names that do not fit the header are the ones `## Results` already lists as cut.

### evidence/repo-explorer-matrix-filtered-dark.png

Same route, dark theme, filter text `role`, Clear shown. The bar reads "3 of 43 labels · 33 projects · 22 test projects hidden (Hide tests)". The three rows are Admin.Roles (70), Admin.Roles.Infrastructure (4), and Admin.Roles.Domain (3). The heading is still "Features × projects". The filter copy matches the rows on screen.

### evidence/repo-explorer-labels-identity.png

Light theme, 1886×1030, route `/repo-explorer/labels/identity`. The pane title is "Identity". The breadcrumbs are timewarp-architecture › Features × projects › Identity. The facts are Projects 4 and Types 266. The four rows are web-application 78, web-contracts 99, web-server 12, and web-spa 77, each tier product, and 78+99+12+77 is 266, the same total as the Identity row on the matrix. **Detail** is current in the view switch, which is this pane: a label is not the matrix URL and not a tree node. The Slice column repeats "Identity" because each of those links is that project's slice. Placement and copy match the pane.
