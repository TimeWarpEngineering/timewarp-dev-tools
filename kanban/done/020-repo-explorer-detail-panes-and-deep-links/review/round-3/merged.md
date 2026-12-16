# Round 3 — merged findings
**Date:** 2026-12-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Resolved prior

Round 1 and round 2 raised no findings. No `M#` ids to carry.

## Issues

No issues raised.

## Duplicates / conflicts

- Single reviewer; nothing to collapse.

## Evidence

Viewed `evidence/repo-explorer-type-dark-1886.png` (dark, wide) and judged it as a product page.

The shell title is TimeWarp DevTools. Repo explorer is the selected nav item, and the page heading is Repo explorer, with the repository path and the map counts beside it. The detail column is the type pane for `TimeWarp.Architecture.Features.Admin.Roles.Application.CreateRole.Handler`, so the heading names the tool and the pane names the node on screen. Breadcrumbs run timewarp-architecture, web-application, Admin.Roles, CreateRole.Handler. Under them a one-line summary (name, kind, `path:line`) repeats that same type, then Kind `class`, project link `web-application`, slice link `Admin.Roles (product)`, the same location, and Routes `POST api/admin/roles` with this type as the handler and `CreateRole.Command` linked as the request. The tree is open through web-application and Admin.Roles, and the CreateRole.Handler row is selected. Heading, breadcrumb, summary, facts, and the selected row agree.

Placement is the bounded split: sidebar on the left, detail on the right, breadcrumbs at the top of the detail. Copy is the pane's own facts; the route line is compact (`handler; request`) and names both roles. At this dark wide shot the path fits, the links are readable, and there is no error panel and no overlapping chrome. The harness-only fix does not change this page, and the shot still matches the type pane the task asks for.
