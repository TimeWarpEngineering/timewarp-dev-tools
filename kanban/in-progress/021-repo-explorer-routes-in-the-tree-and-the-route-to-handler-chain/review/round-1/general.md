# Round 1 — general
**Date:** 2026-12-16
**Scope reviewed:** branch `task/021-repo-explorer-routes-in-the-tree-and-the-route-to` vs merge-base `239198a`, the repo-explorer route tree, route pane, and links, the recorded `## Results` and `### How to validate`, and `evidence/repo-explorer-routes-post-api-admin-roles-dark-1886.png` as a product page. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The change does what the card asks. A Routes group sits above Projects, areas come from the template, a route has a pane and a `routes/{verb}/{template-slug}` link, and the flat table, `#type-…` ids, and anchor handler link are gone. State stays on `RepoExplorerState` (`ToggleArea` opens an area without selecting it). The recorded build and the edited runfiles cover that behavior. The route pane in the dark 1886 screenshot matches the selected POST api/admin/roles chain. The risk is in the tree: route templates reuse the one-line ellipsis, so sibling routes that differ only in the suffix look the same.

## Issues

### Issue 1 — Severity: suggestion
- File: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor.css:308
- Description: Opportunity. A route row's template uses `.node-name`, which is `white-space: nowrap` and `text-overflow: ellipsis`, so the visible label loses the end of the template. Trigger: open the admin area on timewarp-architecture (the dark 1886 evidence). Two POST rows and two PUT rows all read `api/admin/feedback/{FeedbackItemI…`, and two PUT rows under principals all read `api/admin/principals/{PrincipalId…`. The verb chip does not separate those pairs. Impact: the tree is how a route is chosen, and those rows cannot be told apart by looking. The button `title` still has the full template, the DOM text is complete, and the pane's "Rest of the admin area" list shows the full templates, so the link itself is not wrong. The ellipsis rule comes from the project and type rows, whose names are short; route templates put the only difference at the end.
- Suggestion: Let `.route-row .node-name` wrap (drop nowrap and the ellipsis) so the suffix stays on the row. The sidebar already scrolls. Do not flip `direction` to rtl; that reverses the path. Recurrence: the admin-area screenshot. A bUnit assertion cannot see the clip, because the DOM text stays whole.
- Status: open
