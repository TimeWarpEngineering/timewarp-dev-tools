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

No issues raised.

## Duplicates / conflicts

- Single reviewer; nothing to collapse.

## Evidence

Viewed `evidence/repo-explorer-type-dark-1886.png` and judged it as a product page.

The shell reads TimeWarp DevTools and the page heading is Repo explorer, which is this plugin. The detail column is the type pane for `TimeWarp.Architecture.Features.Admin.Roles.Application.CreateRole.Handler`. Breadcrumbs run timewarp-architecture, web-application, Admin.Roles, CreateRole.Handler (the stylesheet separator is `›`, U+203A). Under them: a one-line summary (name, kind, `path:line`), then Kind `class`, project link `web-application`, slice link `Admin.Roles (product)`, the same `path:line`, and Routes `POST api/admin/roles` with this type as the handler and `CreateRole.Command` linked as the request. The tree is open through web-application and Admin.Roles, and the CreateRole.Handler row is selected. Heading, breadcrumb, summary, facts, and the selected row agree.

Placement is the bounded split from card 019: sidebar on the left, detail on the right, breadcrumbs at the top of the detail. Copy is the pane's own facts; the route line is compact (`handler; request`) and names both roles. At this dark 1886-wide shot the path fits, the links are readable, and there is no error panel and no overlapping chrome.
