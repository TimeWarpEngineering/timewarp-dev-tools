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

<!-- None raised. -->

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Viewed `evidence/repo-explorer.png` (dark theme, `timewarp-architecture`, the principal local-developer look named in `evidence/readme.md`).

- **Title.** The nav item and the page heading both say "Repo explorer". The page is that tool: the repository root, project / type / route counts, a Projects tree, and the repository overview. The title matches the content.
- **Placement.** The bar stays across the top (root, counts, load time, Reload, Change repository…). The tree is the left pane and the overview is the right pane. CreateRole.Handler is marked in the tree, and its one-line summary (name, kind, `path:line`) sits above the overview. The projects table and the open type list both run past the bottom of the window and stop at the pane edge, so each pane is scrolling inside the window. The shell header and the nav stay in place.
- **Copy.** The bar reads "55 projects · 3,843 types · 92 routes · loaded in 37,360 ms", and the overview facts repeat those numbers. "Hide tests (22 projects hidden)" and the tree header "33 of 55" add up to 55. The header row is styled in capitals, so the count is drawn "33 OF 55"; the words are still the shown-of-total count. Project and slice rows show type counts (web-application 368, Admin.Roles 22). Type rows are labeled class, interface, or record, and the summary says "class" for the selected handler. The visible controls (Reload, Change repository…, the filter, Hide tests, the tree rows) match actions the page implements.
