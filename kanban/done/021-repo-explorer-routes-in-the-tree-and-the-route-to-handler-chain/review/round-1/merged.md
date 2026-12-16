# Round 1 — merged findings
**Date:** 2026-12-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor.css:308
- Description: Opportunity. Route templates use `.node-name` (`white-space: nowrap`, `text-overflow: ellipsis`), so the visible label drops the end of the template. Trigger: the admin area in `evidence/repo-explorer-routes-post-api-admin-roles-dark-1886.png`. Two POST rows and two PUT rows all read `api/admin/feedback/{FeedbackItemI…`, and two PUT rows under principals all read `api/admin/principals/{PrincipalId…`. The verb does not separate those pairs. Impact: those rows cannot be chosen by sight. The button title and the DOM text still hold the full template, and the pane list shows it in full, so the link target is not wrong. The ellipsis was meant for short project and type names.
- Suggestion: Let `.route-row .node-name` wrap so the suffix stays visible. The sidebar already scrolls. Do not set `direction: rtl`; that reverses the path. Recurrence: the admin-area screenshot. A render test cannot see the clip.
- Source: general
- Disposition notes:

## Evidence

Viewed `evidence/repo-explorer-routes-post-api-admin-roles-dark-1886.png` as a product page (the file itself, plus zoomed crops of that same file to read the tree and the chain).

The pane title is POST api/admin/roles. That matches the breadcrumb timewarp-architecture › Routes › admin › POST api/admin/roles, the selected tree row, the chain's route card, and the facts (verb POST, template api/admin/roles, area admin). The chain reads POST api/admin/roles → CreateRole.Command (web-contracts › Admin.Roles, `source/container-apps/web/features/admin/roles/create-role/create-role-contracts.cs:29`) → CreateRole.Handler (web-application › Admin.Roles, `source/container-apps/web/features/admin/roles/create-role/create-role-handler-application.cs:18`). Other verbs on this template shows GET api/admin/roles → GetRoles.Handler. The bar reads 55 projects, 3,879 types, 94 routes, loaded in 33,109 ms, which matches the recorded map time.

Placement is the one the card describes. The chain is the first block in the pane, then the facts. Admin is open and the POST row is selected. Later areas stay closed, with counts, and todo-items carries the red "3 no handler" mark beside 3. The Routes group header sits above the scrolled fold; the evidence note says the sidebar was scrolled to the selected row, and the filter stays stuck to the top. Chain paths wrap at hyphens (`container-` / `apps`, `create-` / `role-…`), and the full path is still there. That wrap is not a finding.

The copy failure is M1: sibling route rows in admin share one clipped template.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.
