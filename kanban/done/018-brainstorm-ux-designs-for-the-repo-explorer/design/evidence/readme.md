# Evidence for task 018

Taken on 2026-12-16 with `playwright-cli` (headless Chromium). The viewports are 1886 x 1030 and
1280 x 800.

- **Mockups.** `tools/take-screenshots.sh` took these from `mockups/*.html`, served on loopback
  (`python3 -I -m http.server 5393 --bind 127.0.0.1 -d design/mockups`), because `playwright-cli`
  refuses `file:` URLs. The route column gives the mockup file, its query, and its hash. The hash
  is the deep link the real page would carry as a plugin sub-path.
- **Today's page.** The `current-*` shots are the live page. This worktree's Release host ran on
  port 5391 (this repository) and port 5392 (`timewarp-architecture/master`).

The mockups are static files and the host has no sign-in, so every shot is anonymous.

Every option has four shots on `timewarp-architecture` (dark and light, 1886 and 1280), plus one on
this repository (`timewarp-dev-tools`). Compare that one's counts with the live page: 10 projects,
277 types, 0 routes, 13,696 ms.

## Today's page

- evidence/current-timewarp-dev-tools-light-1886.png route /repo-explorer (live host, this repository) principal anonymous (no auth) look at today's page on this repository: path box, summary line, and every project open; the content is 7,530 px tall
- evidence/current-timewarp-architecture-dark-1886.png route /repo-explorer (live host, timewarp-architecture) principal anonymous (no auth) look at the summary (55 projects, 3,843 types, 92 routes, 63,097 ms, 2 diagnostics) and the routes table whose full handler names run off the right edge; the content is 100,033 px tall
- evidence/current-timewarp-architecture-dark-1280.png route /repo-explorer (live host, timewarp-architecture) principal anonymous (no auth) look at the same page at 1280: the routes table needs 1,775 px and scrolls sideways; the content is 169,093 px tall

## Option A: Outline

- evidence/outline-architecture-dark-1886.png route outline.html?repo=timewarp-architecture#/types/timewarp-architecture-features-admin-roles-application-createrole-handler principal anonymous (static mockup) look at the tree opened to web-application › Admin.Roles › CreateRole.Handler and the type pane with its Handles chain (route → request → handler), dark
- evidence/outline-architecture-light-1886.png route outline.html?repo=timewarp-architecture#/types/timewarp-architecture-features-admin-roles-application-createrole-handler principal anonymous (static mockup) look at the same selection in the light theme, with the breadcrumbs and the deep link above the pane
- evidence/outline-architecture-dark-1280.png route outline.html?repo=timewarp-architecture#/types/timewarp-architecture-features-admin-roles-application-createrole-handler principal anonymous (static mockup) look at 1280: a 360 px sidebar, the repository bar wrapped onto two lines, and the chain stacked vertically under 760 px, dark
- evidence/outline-architecture-light-1280.png route outline.html?repo=timewarp-architecture#/types/timewarp-architecture-features-admin-roles-application-createrole-handler principal anonymous (static mockup) look at the same 1280 layout in the light theme
- evidence/outline-dev-tools-light-1886.png route outline.html?repo=timewarp-dev-tools principal anonymous (static mockup) look at the overview on this repository (10 projects, 277 types, 0 routes, 13,696 ms, matching the live page), the Routes group absent, and 7 of 10 projects with tests hidden
- evidence/outline-architecture-route-dark-1280.png route outline.html?repo=timewarp-architecture#/routes/post/api/admin/roles principal anonymous (static mockup) look at the Routes group open at admin/roles, and the route pane with the chain, the other verb on the same template, and the rest of the area, at 1280, dark

## Option B: Jump

- evidence/jump-architecture-dark-1886.png route jump.html?repo=timewarp-architecture&q=CreateRole principal anonymous (static mockup) look at the ranked results for CreateRole (9 types, 1 route) with scope chip counts and the first result previewed, dark
- evidence/jump-architecture-light-1886.png route jump.html?repo=timewarp-architecture&q=CreateRole principal anonymous (static mockup) look at the same search in the light theme: kind, highlighted name, project › slice and location on each row
- evidence/jump-architecture-dark-1280.png route jump.html?repo=timewarp-architecture&q=CreateRole principal anonymous (static mockup) look at 1280: the results column truncates locations and the preview stays legible, dark
- evidence/jump-architecture-light-1280.png route jump.html?repo=timewarp-architecture&q=CreateRole principal anonymous (static mockup) look at the same 1280 layout in the light theme
- evidence/jump-dev-tools-light-1886.png route jump.html?repo=timewarp-dev-tools principal anonymous (static mockup) look at the start panel on this repository: suggestions taken from the map (common name endings, the largest product slices) and the overview as the preview
- evidence/jump-architecture-start-dark-1886.png route jump.html?repo=timewarp-architecture principal anonymous (static mockup) look at the start panel on the large map: scope chips with full counts (3,843 types, 92 routes, 147 slices, 55 projects), and suggestion chips with real counts, dark

## Option C: Endpoint atlas

- evidence/endpoint-atlas-architecture-dark-1886.png route endpoint-atlas.html?repo=timewarp-architecture#/routes/post/api/admin/roles principal anonymous (static mockup) look at the route index grouped by area with verb chips and No handler (4), and the trace: the chain plus the CreateRole family (9 types in 3 projects), dark
- evidence/endpoint-atlas-architecture-light-1886.png route endpoint-atlas.html?repo=timewarp-architecture#/routes/post/api/admin/roles principal anonymous (static mockup) look at the same trace in the light theme
- evidence/endpoint-atlas-architecture-dark-1280.png route endpoint-atlas.html?repo=timewarp-architecture#/routes/post/api/admin/roles principal anonymous (static mockup) look at 1280: the chain stacks and the family cards wrap, dark
- evidence/endpoint-atlas-architecture-light-1280.png route endpoint-atlas.html?repo=timewarp-architecture#/routes/post/api/admin/roles principal anonymous (static mockup) look at the same 1280 layout in the light theme
- evidence/endpoint-atlas-dev-tools-light-1886.png route endpoint-atlas.html?repo=timewarp-dev-tools principal anonymous (static mockup) look at the fallback for a repository with 0 routes: the Features × projects matrix opens instead (4 slices in 4 projects; 150 types outside slices)
- evidence/endpoint-atlas-architecture-features-dark-1886.png route endpoint-atlas.html?repo=timewarp-architecture&tab=features principal anonymous (static mockup) look at the Features × projects matrix: 42 slice labels against 12 projects, with Identity across web-spa, web-contracts, web-application and web-server, dark

## Option D: Slice board

- evidence/slice-board-architecture-dark-1886.png route slice-board.html?repo=timewarp-architecture principal anonymous (static mockup) look at the project tiles sized by type count in folder lanes, each with a tier-coloured slice strip; the many grey strips are the 43 projects with no slice-root match, dark
- evidence/slice-board-architecture-light-1886.png route slice-board.html?repo=timewarp-architecture principal anonymous (static mockup) look at the same board in the light theme with the tier legend
- evidence/slice-board-architecture-dark-1280.png route slice-board.html?repo=timewarp-architecture principal anonymous (static mockup) look at 1280: the tiles wrap to more rows in each lane, dark
- evidence/slice-board-architecture-light-1280.png route slice-board.html?repo=timewarp-architecture principal anonymous (static mockup) look at the same 1280 layout in the light theme
- evidence/slice-board-dev-tools-light-1886.png route slice-board.html?repo=timewarp-dev-tools principal anonymous (static mockup) look at this repository's 7 non-test projects in the source lane: only four have slice colour (state, diagrams, repo-explorer, shell)
- evidence/slice-board-architecture-project-dark-1886.png route slice-board.html?repo=timewarp-architecture#/projects/web-application principal anonymous (static mockup) look at web-application's 17 slices as a treemap sized by type count, with tier edge, route count and the first type names, dark
- evidence/slice-board-architecture-type-light-1280.png route slice-board.html?repo=timewarp-architecture#/types/timewarp-architecture-features-admin-roles-application-createrole-handler principal anonymous (static mockup) look at the Admin.Roles slice (routes, then types by kind) with CreateRole.Handler selected and open in the drawer, at 1280, light
