# Round 1 — merged findings
**Date:** 2026-12-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Viewed as product pages (title against the content, placement, and copy), not as a diff.

- `evidence/repo-explorer.png`. Title "Repo explorer" matches a map load in progress. The status line sits under the repository chooser, across the content column, where the old loading sentence was. Copy is "Mapping projects: 10 of 55 done...", then "16 s", then the `timewarp-architecture/master` path. That is the stage, the advancing count, the elapsed time, and the repository being loaded. The header still shows the previous dev-tools root, truncated; the load line names the repository this Open is mapping, and the two paths are not the same claim. Open is disabled while the load runs. The empty body is the tree, which is not built yet.
- `evidence/repo-explorer-design-time-build.png`. Same title and the same placement. Copy is "Running the design-time build..." with "7 s" and the architecture path, and no project count. That matches a stage that has a start and no count.
- `evidence/repo-explorer-loaded.png`. Title "Repo explorer" matches a finished map. The progress line is gone. The bar reads "55 projects · 3,879 types · 94 routes · loaded in 30,928 ms", and the detail pane repeats those four figures (55 projects, 3,879 types, 94 routes, load time 30,928 ms). The tree's "33 of 55" is the Hide tests filter, and the page says 22 projects are hidden. Long names wrap inside the existing detail columns; the finished-load claim (summary, total time, no progress line) holds.
