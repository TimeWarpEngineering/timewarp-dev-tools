# Work: 021 Repo Explorer routes in the tree and the route to handler chain

## Goal (implementer restatement)

Today a route is a row in a flat table on the overview, and its handler cell links to the handler's
type pane with a `#type-…` anchor that targets an element id on the tree's type row. This card makes
the route a node of its own: it sits in the sidebar tree, it has a pane, and it has a URL. The flat
table, the element ids and the anchor link go away.

Acceptance, in my words:

- **Tree.** Above Projects, a **Routes** group whose children are areas. An area is the first
  template segment after the `api/` prefix the route rule reads; a template with one segment (or
  only the prefix) is its own area. Each area row shows its route count and opens to list its
  routes (verb and template). A route with no handler carries a visible marker. A repository with no
  routes has no Routes group at all, and the overview still says 0 routes.
- **Route pane.** Verb, template, area, the request type (a link to its type pane), the handler type
  (a link to its type pane) and the handler's `path:line`, the other verbs declared on the same
  template, and the rest of the route's area, each a link to its route pane. Breadcrumbs read
  `repository › routes › area › VERB template`.
- **Chain card.** One compact card: VERB template → request → handler, each type linking to its
  pane; a missing handler shows as a marked card, not a link.
- **Links.** `routes/{verb}/{template-slug}` under `/repo-explorer`, the slug in the same family
  as card 020's (lowercase, fold, collapse). A cold load of that URL waits for the map, selects the
  route and opens its area in the tree. A tree click on a route puts its URL in the address bar with
  no reload, and Back and Forward follow.
- **Retire the old.** No routes table on the overview, no `id="type-…"` on tree rows, no `#type-…`
  link anywhere, no `:target` style; nothing else on the page leans on them. `TypeMap.Anchor` stays
  as the map's unique type id (the tree key reads it); the map records do not change.
- **Scale.** On `timewarp-architecture` (92 routes) the Routes group scrolls with the sidebar and a
  route pane opens fast; the time is measured and recorded below.
- Every interaction is a `RepoExplorerState` action. No loader, map record or route rule change. No
  version bump, no release.
- **Tests and evidence.** bUnit tests for area grouping, the missing-handler marker and route link
  matching; a Playwright test for the route pane and a cold route link; screenshots in both themes
  at 1886 and 1280, one of them a route chain on `timewarp-architecture`; `./bin/dev build` green
  and the existing Repo Explorer runfiles pass.

## Review

- Round 1: Blocked — open M1
- Fix pass 1 (implement-fix-2): M1 fixed. `.route-row .node-name` wraps (`white-space: normal`,
  `overflow-wrap: anywhere`, no ellipsis); project, slice and type names keep the ellipsis.
- Round 2: Done
## Notes

- Map layer, no record change: `RoutePath` (`map/route-path.cs`) wraps a `RouteMap` with its area,
  tree key (`route:{verb} {template}|{request anchor}`, unique because the request's anchor is),
  sub-path, `Find`, `Ordered` (template, then verb), `OtherVerbsOf` and `RestOfAreaOf`.
  `RouteTreeView` (`map/route-tree-view.cs`) is the Routes group: areas in route order, each with
  its routes, `MissingHandlerCount` and the filter's `AutoOpen`. `NodeRoute` gains
  `RoutesSegment`, `TemplateSlug`, `VerbSegment`, `RouteSubPath` and a route branch in `Match`;
  `NodeRouteMatch` gains an optional `RoutePath` and a `Key`.
- State: `FollowRoute` selects a route key and adds its area to `ExpandedNodes`. New action
  `ToggleArea` opens or closes an area without selecting (an area has no pane or URL, so selecting
  it would leave the URL on one node and the pane on the overview). Route rows use `SelectNode`.
- The Routes header is a static group header like Projects (not a toggle); its areas start closed,
  so on `timewarp-architecture` the first screen shows 16 area rows above Projects.
- The filter now covers routes too (verb and template, request or handler short name, area name),
  with "n of 94" on the group header and matching areas opened; the placeholder says so. Without it
  the filter would ignore a whole tree group. Hide tests does not apply to routes.
- Retired: the overview's routes table, `HandlerHref` and its `#type-…` link, the tree's
  `id="@typeNode.TypeMap.Anchor"` on type rows and the `.type-node:target` style. `TypeMap.Anchor`
  stays as the map's unique type id (tree keys read it); its design note says so. The overview
  instead shows Routes, Route areas and Without a handler. The type pane's route entries now link to
  their route panes. A grep for `#type-`, `HandlerHref`, `handler-link` and `:target` in `source/`
  finds only the two Design comments that record their removal.
- The chain card stacks under 760 px of pane width (`.detail` is an inline-size container), as the
  018 mockup did; at 1280 it stacks.
- Verb colours are fixed hues in both stylesheets (green GET, blue POST, amber PUT/PATCH, red
  DELETE), with lighter dark-theme values in the pane; the shell has no verb tokens.

## Spec corrections

- Original (Tree group): "grouped by area (the first template segment after the configured prefix,
  or the whole template when there is only one)". Change: the prefix is the constant `api` (matched
  without case), the prefix of the route rule task 003 shipped (`[ApiRoute("api/…")]`); nothing
  configures it. A template with one segment, or nothing after the prefix, is its own area; an empty
  template is the area `/`. Reason: there is no prefix setting, and the card forbids a loader or map
  change; the goal (areas from the template) is unchanged. The 018 data split `admin/x` into its own
  areas; the card does not ask for that, so `admin` is one area (21 routes).
- Original (Links): "`routes/{verb}/{template-slug}` in the same slug family as `020`". Change: the
  template slug is stricter than 020's `Slug`: lowercase, every character that is not an ASCII
  letter, digit, `-` or `_` becomes `-`, runs collapse, and `-` is trimmed at both ends. Reason: a
  template carries `{ } ? : * =`, and `?` would start the query string; 020's rule keeps those. The
  family (lowercase, fold, collapse, idempotent, matched by slugging the link) is the same.

## Checklist additions

- [x] `ToggleArea` action (area rows open without selecting or navigating).
- [x] The filter covers routes and areas.
- [x] Overview facts: route areas and routes without a handler.
- [x] Type pane's routes link to their route panes.
- [x] Plugin readme: Routes group, route pane, route URL and slug rule.

## Refactor proposal

- The tree still does not scroll the selected row into view on a cold link (020's proposal). With
  16 areas above Projects on `timewarp-architecture`, a cold type link's row is further down than
  before; the evidence scrolled the sidebar. Worth folding into `023` (keyboard tree navigation).
- The verb colours live in both component stylesheets. A small shared token set (four verb colours
  per theme) in the plugin, or the shell, would keep them in one place.
- `RoutePath.Find` and `NodePath.Find` both scan the map on each render; fine at 94 routes and
  3,879 types (measured below), but a per-map index would be the first step if `023` virtualizes.

## Results

The Repo Explorer's routes are now nodes of the tree with their own pane and URL. A **Routes**
group sits above Projects when the repository has routes, grouped by area (the first template
segment after `api/`, or the whole template when it has one segment) with a count per area; an area
says how many of its routes have no handler, and each handler-less route row is marked `no handler`.
A route opens a pane with a chain card (VERB template → request → handler, each type linking to its
pane with its project, slice and `path:line`, a missing handler shown as a red card), its verb,
template, area, request, handler and handler location, the other verbs on its template, and the rest
of its area, under breadcrumbs `repository › Routes › area › VERB template`. Each route has a link
`/repo-explorer/routes/{verb}/{template-slug}` that resolves from a cold load, selects the route and
opens its area; a tree click puts it in the address bar without a reload. The overview's flat routes
table, the `#type-…` element ids and the anchor-based handler link are gone; the overview reports
routes, route areas and routes without a handler, and a repository with no routes shows no Routes
group and "0 routes". The filter also matches routes. Interactions are `RepoExplorerState` actions
(`ToggleArea` is new; `FollowRoute` and `SelectNode` handle routes). No loader, map record or route
rule change, no version bump, no release.

### Scale on timewarp-architecture

Measured 2026-12-16 with playwright-cli on the Release host (port 5394), `timewarp-architecture`
master: 55 projects, 3,879 types, 94 routes (the card's 92 has grown) in 16 areas, 4 without a
handler. The map load itself is unchanged by this card (33.1 s).

| Step | Time |
|------|------|
| Open the `admin` area (21 routes) | 46 ms |
| Tree click on `POST api/admin/roles` until its route pane shows | 70 ms |
| Ten more route clicks in `admin` | 46–101 ms (median 50 ms) |
| New document load of a route link until the route pane shows (map held by the host) | 58–84 ms (5 loads) |

With `admin`, `identity`, `users`, `settings` and `feedback` open (69 route rows) the sidebar's
content is 2,822 px in an 871 px box and scrolls on its own; the document does not scroll (0 px).

### Evidence

- [evidence/readme.md](evidence/readme.md)
- [evidence/repo-explorer-routes-post-api-admin-roles-dark-1886.png](evidence/repo-explorer-routes-post-api-admin-roles-dark-1886.png)
- [evidence/repo-explorer-routes-post-api-admin-roles-light-1886.png](evidence/repo-explorer-routes-post-api-admin-roles-light-1886.png)
- [evidence/repo-explorer-routes-post-api-admin-roles-dark-1280.png](evidence/repo-explorer-routes-post-api-admin-roles-dark-1280.png)
- [evidence/repo-explorer-routes-post-api-admin-roles-light-1280.png](evidence/repo-explorer-routes-post-api-admin-roles-light-1280.png)
- [evidence/repo-explorer-routes-post-api-todo-items-light-1886.png](evidence/repo-explorer-routes-post-api-todo-items-light-1886.png)
- [evidence/repo-explorer-routes-post-api-todo-items-dark-1280.png](evidence/repo-explorer-routes-post-api-todo-items-dark-1280.png)
- [evidence/repo-explorer-dark-1886.png](evidence/repo-explorer-dark-1886.png)
- [evidence/repo-explorer-types-createrole-handler-dark-1886.png](evidence/repo-explorer-types-createrole-handler-dark-1886.png)
- [evidence/repo-explorer-light-1280.png](evidence/repo-explorer-light-1280.png)

### Review round 1 fix (M1)

Route templates in the tree no longer end in an ellipsis: `.route-row .node-name` in
`RepoExplorerPage.razor.css` wraps (`white-space: normal`, `overflow-wrap: anywhere`), so sibling
routes that share a long prefix (`api/admin/feedback/{FeedbackItemId:FeedbackItemId}/severity` and
`…/status`, `api/admin/principals/{PrincipalId:PrincipalId}/agent-scopes` and `…/roles`) can be told
apart by sight. Project, slice and type names keep the one-line ellipsis. The break can fall inside a
word (`…/ag` / `ent-scopes`) because a template has no spaces; the whole template is visible. On
`timewarp-architecture` with `admin` open, no route row is clipped (scrollWidth equals clientWidth on
all 21) and the document does not scroll, at 1886 x 1030 and 1280 x 800 in both themes. The four
admin-roles screenshots below were captured again on this tree.

Fix-pass gates (this tree):

- `./bin/dev build`: green, 0 warnings, 0 errors.
- CSS-only change, no test file edited; the covering browser test (the only one that applies the
  stylesheet) ran: `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-layout.browser.cs`: 3/3 passed.

### Gates


- `./bin/dev build`: green, 0 warnings, 0 errors (final tree).
- `./bin/dev test <files>` is not available (`test` lists no `files` parameter), so each file ran
  with `dotnet run --file`, one after another:
- `dotnet run --file tests/timewarp-dev-tools-tests/node-route.match.cs`: 10/10 passed (edited; 6 new route tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-route-tree.render.cs`: 5/5 passed (new, bUnit: area grouping, missing-handler marks, cold route link, tree click, filter, unknown route).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs`: 7/7 passed (edited).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs`: 7/7 passed (edited).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs`: 14/14 passed (edited).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-deep-links.browser.cs`: 5/5 passed (edited, Playwright: cold route link, route pane, reload, other verb, Back, area toggle).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-layout.browser.cs`: 3/3 passed (edited, Playwright: route in the tree to the handler's type).
- `./bin/dev deps check`: not run (no package reference changed; the dev CLI has no such command).

### How to validate

Smoke:

1. `./bin/dev run ../timewarp-architecture` and wait for the map on http://localhost:5290/repo-explorer.
2. Look at the tree: **Routes 94** above **Projects**, 16 areas with counts; `todo-items` says
   "3 no handler" and `users` "1 no handler". Open `admin`, click `POST api/admin/roles`.
3. In the chain card click `CreateRole.Command`, press Back, click `CreateRole.Handler`, press Back.
   Click `GET` under "Other verbs on this template" and a route under "Rest of the admin area".
4. Open `todo-items` and click `POST api/todo-items`.
5. Open a new tab at `http://localhost:5290/repo-explorer/routes/put/api-admin-roles-roleid-roleid-permissions`
   and reload it; then `…/routes/get/api-nope`.
6. With `admin` open, read the feedback and principals PUT rows. Type `createrole` in the filter, then clear it. Resize the window to 1280 wide.
7. Run once on this repository (`./bin/dev run`, no routes) and open `/repo-explorer`.

Expect:

- Opening an area changes neither the URL nor the pane; a route click changes the URL to
  `/repo-explorer/routes/post/api-admin-roles` with no reload and shows the route pane with
  breadcrumbs `timewarp-architecture › Routes › admin › POST api/admin/roles`.
- The chain reads POST api/admin/roles → CreateRole.Command (web-contracts › Admin.Roles) →
  CreateRole.Handler (web-application › Admin.Roles) with `path:line` under each; the type links
  open the type panes and Back returns to the route.
- `POST api/todo-items` shows a red Handler card "No handler" and "No handler" in the facts.
- The cold link shows "Loading the repository..." then the PUT …/permissions route with `admin`
  open and the row selected; the reload restores it; `api-nope` shows "No GET route “api-nope” in
  this repository." in the pane with the tree still working.
- Every route row shows its whole template, wrapped when it is long: the PUT feedback rows end in
  `/severity` and `/status`, the PUT principals rows in `/agent-scopes` and `/roles`; no ellipsis.
- The filter shows "n of 94" on Routes and opens the matching areas; clearing restores the tree.
  At 1280 the chain stacks vertically.
- The overview has no routes table; it lists Routes, Route areas and Without a handler. This
  repository shows no Routes group and "0 (no [ApiRoute] routes in this repository)".

### Review

Round 1, general only, effort 3. One suggestion (M1), the route-row ellipsis. Round 2, general only, effort 1, re-checked the fix delta (`2600567`, `24e4484`) and `evidence/repo-explorer-routes-post-api-admin-roles-dark-1886.png`. Final counts: suggestion 1 fixed (M1), 0 open, 0 wontfix; no bugs, no nits. Disposition: clean. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`. Build, test, and audit were not re-run this round; the implementer's `## Results` and the fix-pass record cover the change.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session b86f0fe9-3557-4f1d-a22e-52afecaad818, max-turns 500, Done — 2026-12-16T13:49:19Z
- Review oracle round 1: general, effort 3, Grok, 2026-12-16. M1 open. No disposition yet.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27f1d-f99f-76c2-9727-1331cb8d1d66, max-turns 200, artifacts general.md, merged.md — 2026-12-16T14:03:27Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a29545dc-f1ea-43f8-a4e1-46a0bc2fe69e, max-turns 500, Done — 2026-12-16T14:07:27Z
- Review oracle round 2: general, effort 1, Grok, 2026-12-16. M1 fixed. Disposition clean.

## Learnings

- Misread check against `## Goal (implementer restatement)` and `task.md`. Two wording gaps, both already under Spec corrections, and both match the code. The restatement takes the area prefix as the constant `api` instead of the task's "configured prefix": the route rule has no prefix setting (`[ApiRoute("api/…")]`, task 003). The template slug folds a wider set of characters than 020's `Slug`, because a template can contain `?` and that would start the query string; the family (lowercase, fold, collapse, idempotent, matched by slugging the link) is the one the task asked for. Neither gap leaves the tree, the pane, or the link short of the acceptance criteria. Not an open defect.
- Round 2 re-checked the same restatement against `task.md`. The same two gaps stand, both already under Spec corrections, and the fix delta does not add another. Not an open defect.

