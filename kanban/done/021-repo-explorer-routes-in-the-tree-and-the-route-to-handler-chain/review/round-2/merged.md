# Round 2 — merged findings
**Date:** 2026-12-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor.css:367
- Description: Opportunity, carried from round 1. Route templates used `.node-name` (`white-space: nowrap`, `text-overflow: ellipsis`), so the visible label dropped the end of the template and sibling admin rows could not be chosen by sight. `.route-row .node-name` now wraps (`white-space: normal`, `overflow-wrap: anywhere`, `overflow: visible`, `text-overflow: clip`). The button is `tree-row route-row` and the template is `span.node-name` (`RepoExplorerPage.razor:322`), so the override matches that row only. Trigger: `evidence/repo-explorer-routes-post-api-admin-roles-dark-1886.png`. The PUT feedback rows end in `/severity` and `/status`; the PUT principals rows end in `/agent-scopes` and `/roles`. A break can fall inside a token (`…/ag` / `ent-scopes`, `…/pe` / `rmissions`); the whole template stays on the row.
- Suggestion: The round 1 wrap is the change that landed. Recurrence: the admin-area screenshot.
- Source: general
- Disposition notes: Fixed in `2600567`. Verified on the post-fix CSS and the recaptured dark 1886 screenshot. The fix-pass record in `work.md` covers the change (`./bin/dev build` green, `repo-explorer-layout.browser.cs` 3/3). No gate re-run in this round.

## Evidence

Viewed `evidence/repo-explorer-routes-post-api-admin-roles-dark-1886.png` (PNG 1886×1030, recaptured in `2600567`).

The pane title is POST api/admin/roles. That matches the breadcrumb timewarp-architecture › Routes › admin › POST api/admin/roles, the selected tree row, the chain's route card, and the facts (verb POST, template api/admin/roles, area admin). The chain reads POST api/admin/roles → CreateRole.Command (web-contracts › Admin.Roles, `source/container-apps/web/features/admin/roles/create-role/create-role-contracts.cs:29`) → CreateRole.Handler (web-application › Admin.Roles, `source/container-apps/web/features/admin/roles/create-role/create-role-handler-application.cs:18`). Other verbs on this template shows GET api/admin/roles → GetRoles.Handler. The bar reads 55 projects, 3,879 types, 94 routes, loaded in 33,577 ms.

Placement matches the card. The chain is the first block in the pane, then the facts, then the other verb, then the rest of the admin area. Admin is open and the POST row is selected. The Routes group header sits above the scrolled fold; the filter stays at the top of the sidebar. Chain paths wrap at hyphens and the full path is still there.

Copy in the tree is the M1 check. Sibling templates that round 1 clipped now show their suffixes: the feedback PUT rows end in `/severity` and `/status`, and the principals PUT rows end in `/agent-scopes` and `/roles`. Longer tokens wrap inside the row (`{FeedbackItemId` / `:FeedbackItemId}`, `/ag` / `ent-scopes`, `/pe` / `rmissions`). The second line stays in the sidebar, so each of those rows can be told apart.

## Duplicates / conflicts

- One reviewer. M1 is the round 1 id, status updated. No new ids.
