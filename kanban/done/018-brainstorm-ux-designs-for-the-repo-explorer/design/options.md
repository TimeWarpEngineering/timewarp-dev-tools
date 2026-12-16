# Repo Explorer: design options

Task 018. Four options for what the Repo Explorer page should become, each with a static mockup
built from a real map. The recommendation is in [recommendation.md](recommendation.md).

## Today's page

### What it shows, and what each part is for

Read from `RepoExplorerPage.razor`, `RepoExplorerState`, `RepositoryExplorer`,
`SolutionRepositoryLoader`, `RepositoryMapBuilder` and the `Map` records. Then opened on 2026-12-16
in this worktree's Release host against two repositories (the screenshots are
`evidence/current-*.png`).

| Part | What it is for |
|------|----------------|
| Header: title, repository root, **Reload** | Says which repository the host maps. Reload discards the in-memory map and maps the folder again. |
| Chooser: path box, **Open**, **Browse...** with a server-side folder list | Picks another repository for the life of the host (task 012). Folders that have a `.slnx` get an **Open** button. |
| Summary line | Solution file, project / type / route counts, load time. |
| Workspace diagnostics (`<details>`, closed) | MSBuildWorkspace failures, so one bad project does not hide the rest. |
| Routes table | Every `[ApiRoute]` contract: verb, template, request short name, and handler full name as a link to `#type-…` further down the page. |
| Projects | Every project in an **open** `<details>`, then each slice (label and tier), then a flat list of every type (kind, name, `path:line`). |

### Measured on the live page

| Repository | Projects | Types | Routes | Diagnostics | Load | Content height at 1886 x 1030 |
|------------|---------:|------:|-------:|------------:|-----:|------------------------------:|
| `timewarp-dev-tools` (this worktree) | 10 | 277 | 0 | 0 | 13,696 ms | 7,530 px |
| `timewarp-architecture` (master) | 55 | 3,843 | 92 | 2 | 63,097 ms | 100,033 px (169,093 px at 1280 x 800) |

Task 012 measured this repository at 7 projects, 165 types and 4,796 px. It has grown to 10
projects and 277 types since then. `timewarp-architecture` is the large case. Its 55 projects and
3,843 types are well past the task's "20+ projects, 500+ types".

Other facts from the two maps (`data/*.json`). The options use them:

- **Most types sit outside any slice.** In `timewarp-architecture`, 43 of 55 projects have only
  the "Outside slices" group: 2,276 of 3,843 types. Their slice root falls back to
  `{RootNamespace}.Features`, and `RootNamespace` defaults to the hyphenated project name, so no
  namespace ever matches. This repository has the same shape: 6 of 10 projects and 150 of 277
  types. A design that leads with slices shows a mostly grey map until projects set
  `TimeWarpSliceRoot`.
- **Contract and handler live in different projects.** All 88 resolved routes have their request
  in one project (`web-contracts`, `api-contracts`, `grpc-contracts`) and their handler in another
  (`web-application`, `api-application`). The handler link today jumps to an anchor in the middle
  of a 100,000 px page.
- **A feature slice spans projects.** In `timewarp-architecture`, 42 distinct slice labels exist
  and 20 of them appear in more than one project. Examples: `Identity` is in `web-spa` (77),
  `web-contracts` (99), `web-application` (78) and `web-server` (12); `Admin.Roles` is in six
  projects.
- **Routes group naturally.** The first template segment after `api/` (with `admin/x` split out)
  gives 19 areas for 92 routes. 4 routes have no handler (`api/todo-items` x3, `api/users/current`).
- **Tests are a large share.** 22 of the 55 projects are tests (path under `tests/`, or a name
  ending `-tests`). They hold 1,445 types.

### What stops it being useful

1. **Nothing can be found.** There is no search or filter. The only way to find a type is the
   browser's Ctrl+F over a page that is 100,000 px tall.
2. **Everything is open at once.** Every project is an open `<details>` listing every type, so the
   page grows with the repository and the shape of the repository is never visible.
3. **The route link loses the route.** Clicking a handler scrolls to a list row with a yellow
   `:target` background, tens of thousands of pixels away. The row says nothing about the route
   that led there, and going back means the browser's Back button.
4. **No deep links beyond that anchor.** A type, slice, project or route has no URL of its own.
   The repository is not in the URL either, so a link sent to someone opens whatever the host
   last mapped.
5. **It overflows at 1280.** The routes table needs 1,775 px, because full handler names do not
   wrap. It scrolls sideways at both widths (scroll width 1,815 px against a client width of
   1,666 px at 1886).
6. **A large load is a blank wait.** "Loading the repository..." shows for the whole 63 s with no
   sign of progress. Nothing is lost on a reload, but nothing is reused either: the choice
   survives only until the host restarts.

## Constraints every option holds

The view is read-only over a local repository: no network, no AI, no cache on disk, localhost
only, no authentication. The shell owns the page scroll (task 012). Each option bounds itself to
the plugin host's height (`.plugin-host { height: 100% }`) and scrolls its own panes, as the
Diagrams page does since task 015. None of them adds a page scroll of its own. None of them needs
more than `RepositoryMap` already carries, except where an option says so.

## Pieces every option shares

The mockups share a few pieces, so the options differ only where they really differ:

- **Repository bar.** One line: title, repository name, root (`~`-shortened), counts, load time, a
  red **N diagnostics** badge that opens the list, **Reload**, and **Change repository…**. That
  button opens a popover with the path box, **Open**, **Browse...**, and a list of the
  repositories mapped since the host started. The chooser no longer takes a row of the page.
- **Deep-link scheme.** The shell's route is `/{PluginId}/{*SubPath:nonfile}`. A last segment with
  a dot reads as a file and does not match, so ids are slugs (the form `TypeMap.Anchor` already
  has), never dotted type names:
  - `/repo-explorer/projects/web-application`
  - `/repo-explorer/projects/web-application/slices/admin-roles`
  - `/repo-explorer/types/timewarp-architecture-features-admin-roles-application-createrole-handler`
  - `/repo-explorer/routes/post/api/admin/roles`
  - `?repo=~/worktrees/github.com/TimeWarpEngineering/timewarp-architecture/master` on any of these
    (decision D2 in the recommendation).

  The mockups put the same sub-path in the hash (`outline.html#/types/…`), because a static file
  cannot change its path. Each mockup shows the full link it would have beside the selection, with
  a **Copy** button.
- **Detail panes.** Repository overview (counts by tier, kind and verb; largest projects), project
  (slices table, routes), slice (types table, routes), type (full name, location, project, slice,
  the routes it handles or is the request of, sibling types), and the **route chain**
  (route → request → handler). Each step of the chain names its project, slice and file.
- **Hide tests.** A toggle, on by default, that hides the 22 test projects. The mockup's rule is
  "path under `tests/` or name ending `-tests`". The real rule is decision D4.

## Option A: Outline

Mockup: [`mockups/outline.html`](mockups/outline.html). Evidence: `evidence/outline-*.png`.

**Intent.** Take the pattern task 015 proved on the Diagrams page and apply it here. A sidebar
holds one collapsible tree, **Routes** (by area), then **Projects → slices → types**, with counts
and a filter. The right pane shows the selected node. Nothing is open by default except the project
list, so the first screen is the repository's outline and an overview, not 100,000 px of types.

**Optimizes:** the shape of the repository and finding where something lives. You always see where
you are in the tree, and the tree and the URL always agree.
**Costs:** a type is three clicks deep without the filter. A wide tree eats horizontal room at
1280. The tree needs virtualization past a few hundred open rows.

1. **Why open the page.** First: *find where a slice or type lives*, which also gives the shape of
   the repository. Second: follow a route to its handler.
2. **Navigation.** A sidebar tree plus a detail pane. First on screen: the repository bar, the
   collapsed tree (Routes 92, Projects 33 of 55 with tests hidden), and the overview pane. From the
   repository to one type takes 3 clicks (project, slice, type), or a filter and 1 click.
3. **Finding things.** One filter over project names, slice labels, type names, route templates,
   request names and handler short names. Matches are highlighted, and their ancestors open. The
   group headers show "1 of 92" and "3 · 9 types". The pane has breadcrumbs. Back and Forward come
   from the URL. Keyboard: `/` filter, `Esc` clear, `↑ ↓` move, `← →` fold, `Enter` open.
4. **Route to handler.** A route is a node in the tree. Selecting it shows the chain card:
   route → request (`web-contracts › Admin.Roles`, `create-role-contracts.cs:29`) → handler
   (`web-application › Admin.Roles`, `…-handler-application.cs:18`), with links to each type's own
   page. A route with no handler shows a red card. A handler's own page lists the routes it handles
   as the same chain.
5. **Scale.** At 10 projects and 277 types it fits on one screen with everything closed. At 55
   projects and 3,843 types: projects are collapsed, a slice opens on demand, and type rows past 200
   render as the tree scrolls (`<Virtualize>` in Blazor). The filter keeps the whole map in memory,
   which is what the page holds today. While a large map loads, the tree area shows the load stage
   (see follow-up T6). The repository bar shows the requested path at once.
6. **Repository choice.** The **Change repository…** popover in the repository bar. Recent
   repositories are held in memory for the host's lifetime. The current one is in the URL as
   `?repo=`, so a browser reload keeps it, and so does a host restart when the link is used again.
7. **Deep links.** The shared scheme. Every tree node and every pane has a URL, and selecting a node
   pushes a history entry.
8. **Shell fit.** The split pane is bounded to the plugin host and both panes scroll on their own.
   Both themes use only the shell tokens plus four tier colours and four verb colours. At 1280 the
   sidebar keeps 360 px and the detail pane gets about 660. The route chain stacks vertically under
   760 px (container query), as `evidence/outline-architecture-dark-1280.png` shows.
9. **Left out of the first slice.** Routes in the tree (slice 3), recent repositories, keyboard
   folding, and virtualization (slice 5). The first slice is the bounded split pane, the project /
   slice / type tree with filter and hide-tests, and the detail panes.

## Option B: Jump

Mockup: [`mockups/jump.html`](mockups/jump.html). Evidence: `evidence/jump-*.png`.

**Intent.** Treat the page as a quick-open for the repository. One large search box (Ctrl+K)
searches types, routes, slices and projects at once and ranks the results: exact, prefix, substring,
then capital initials, so `CRH` finds `CreateRole.Handler`. Results are grouped, with scope chips
that carry counts. The highlighted result previews on the right, and Enter opens it.

**Optimizes:** *find a type by name.* From typing to the type takes 0 clicks, which no structure can
beat.
**Costs:** no structure on screen. You have to know a name, and the shape of the repository is only
in the empty-state overview. It is the least like the shell's other pages.

1. **Why open the page.** First: *find a type by name*. Routes and slices are findable the same way.
2. **Navigation.** One page with two columns: results and preview. First on screen: the search box,
   the scope chips with full counts (Types 3,843, Routes 92, Slices 147, Projects 55), and a start
   panel. The start panel offers suggestions taken from the map: the commonest name endings
   (`Handler`, `Command`, …) and the largest product slices. From the repository to one type: type
   3 to 6 characters, then Enter.
3. **Finding things.** Everything is search. A dot in the query also matches full names. Scope
   chips (All, Types, Routes, Slices, Projects) filter by kind. Hide test projects is a toggle. The
   preview has breadcrumbs. Keyboard: `Ctrl K` / `/`, `↑ ↓` preview, `Enter` open (adds a history
   entry), `Alt ←` back.
4. **Route to handler.** A route result shows `Request → project › Handler` in its second line.
   Previewing it shows the shared chain card.
5. **Scale.** The "All" scope shows 8 results per kind and a "Show all N" link. A single scope
   renders up to 300 and virtualizes the rest. The search is an in-memory scan of 3,843 names per
   keystroke, which is instant in the mockup. The map is already in server memory, so a Blazor
   circuit scans it on the server without a round trip per row. While a map loads, the box is
   usable and says "searching when the map is ready".
6. **Repository choice.** The shared repository bar and popover. The search box keeps its query
   across a repository switch, which is useful when comparing two repositories.
7. **Deep links.** The shared scheme for the opened result, plus `?q=` for a search, so a link can
   say "everything matching CreateRole".
8. **Shell fit.** A bounded two-column grid, and each column scrolls. At 1280 the results column
   keeps the kind, name and second line, with the location truncated, and the preview stays legible
   (`evidence/jump-architecture-light-1280.png`).
9. **Left out of the first slice.** Initials matching, `?q=`, and the recent-jumps list
   (sessionStorage). The first slice is the box, the four scopes, and the preview.

## Option C: Endpoint atlas

Mockup: [`mockups/endpoint-atlas.html`](mockups/endpoint-atlas.html). Evidence:
`evidence/endpoint-atlas-*.png`.

**Intent.** Make the page about the web API. A route index sits on the left: grouped by area, with
verb chips that carry counts and a **No handler (4)** filter. The right side traces the selected
route: the chain, then the request's **family across projects**. Picking `POST api/admin/roles`
shows all 9 `CreateRole` types in 3 projects (the handler and its parent in `web-application`;
the command, response and validator in `web-contracts`; the action set in `web-spa`). Two more
tabs cover the rest of the map. **Features × projects** is a matrix of the 42 slice labels against
the 12 projects that have slices. **Projects** is a table.

**Optimizes:** *follow a route to its handler*, and see one feature as a vertical slice through the
layers. The matrix is the only view in the four options that shows a feature spanning projects at a
glance.
**Costs:** it is lopsided. A repository with no `[ApiRoute]` contracts (this one) gets an empty
Routes tab and falls back to the matrix. The type itself is the least reachable of the four: it is
only reachable through a route, a matrix cell, or the projects table. The family uses a name-prefix
rule, a heuristic the map does not record today.

1. **Why open the page.** First: *follow a route to its handler*. Second: see which projects a
   feature lives in.
2. **Navigation.** Three tabs (Routes, Features × projects, Projects). Under Routes there is a split
   pane: index and trace. First on screen: the route index with the first route traced, or the
   matrix when the repository has no routes. From the repository to one type: a route, then a chain
   link (2 clicks). A matrix cell, then a type row, is also 2 clicks.
3. **Finding things.** A route filter over templates, request names and handler names. Verb
   toggles, and a no-handler toggle. The matrix has sticky row and column headers. There is no type
   search in this option: that is its weak spot. Keyboard: `/` filter, and `↑ ↓` steps through
   routes, updating the URL.
4. **Route to handler.** The core of the option: the chain card plus the family. The family answers
   "what else do I touch to change this endpoint". "Other verbs on this template" lists the
   endpoint's siblings.
5. **Scale.** 92 routes in 19 areas is one scrolling list with sticky area headers. 500+ routes
   would need the areas collapsed by default. The matrix grows as slice labels by projects (42 x 12
   here), with sticky headers in a bounded box. A repository with 200 labels would want the matrix
   filtered by the same box. Loading is the same as A.
6. **Repository choice.** The shared repository bar. The selected tab is in the URL (`?tab=`).
7. **Deep links.** The shared scheme. A route link is the natural thing to paste into a PR or an
   issue: `/repo-explorer/routes/post/api/admin/roles`.
8. **Shell fit.** The Routes tab is a bounded split pane. The matrix sits in its own scrolling box
   with sticky headers. At 1280 the chain stacks and the family cards wrap to one or two columns.
9. **Left out of the first slice.** The family (heuristic), and the matrix. The first slice is the
   route index with filters and the chain.

## Option D: Slice board

Mockup: [`mockups/slice-board.html`](mockups/slice-board.html). Evidence:
`evidence/slice-board-*.png`.

**Intent.** Show the shape of the repository before any detail. Every project is a tile, sized by
the square root of its type count and placed in a lane by folder (`source/container-apps/web/projects`,
`source/foundation`, …). Each tile has a strip of its slices coloured by tier. Clicking drills down
to the project's slices as a treemap, which shows the first type names. The next click shows a
slice's types as chips grouped by kind. A type or route opens in a drawer on the right. The filter
dims non-matching tiles instead of hiding them, so the shape stays.

**Optimizes:** *see the shape of a repository*, and spot where it is lopsided (`web-spa` holds 780
types, 314 of them in the Platform slice) or unsliced (the grey strips). It is the most visual
option and the one that reads best on a large screen.
**Costs:** more pixels per item than any other option, so it shows the least text. Finding a
specific type needs the filter and then drilling. It renders only from code against real counts,
but it is still the most custom layout to build and keep accessible. At this repository it shows
10 tiles, which is not much shape.

1. **Why open the page.** First: *see the shape of a repository*. Second: find where a slice lives.
2. **Navigation.** A drill-down: repository → project → slice, with breadcrumbs and a drawer for the
   leaf (type or route). First on screen: all non-test project tiles in folder lanes, with the tier
   legend. From the repository to one type: project tile, slice tile, type chip (3 clicks).
3. **Finding things.** The filter dims tiles and shows "N matching types" on the tiles that match,
   at every level. Breadcrumbs, browser Back, and `Backspace` go up a level. `Esc` closes the drawer.
4. **Route to handler.** A slice view lists its routes. Opening a route shows the chain in the
   drawer, with the board on the handler's slice and the handler chip selected.
5. **Scale.** With tests hidden, 33 tiles in 8 lanes fill about one 1886 x 1030 screen. The
   last two lanes, aspire and yarp, sit below the fold. With tests shown it is 55 tiles. The
   treemap of the largest project (`web-spa`, 23 slices) fits on one screen too. A slice with 398
   types (`web-spa-integration-tests`, Outside) is a long chip list that wants virtualization. While
   loading, the lanes could fill in project by project if the loader reported progress (T6).
6. **Repository choice.** The shared repository bar.
7. **Deep links.** The shared scheme. The level comes from the node kind (a project link opens the
   treemap, a type link opens its slice with the drawer).
8. **Shell fit.** The board scrolls inside the plugin host, and the drawer takes 42% when open. At
   1280 the tiles wrap to more rows, and the drawer leaves about 580 px for the chips
   (`evidence/slice-board-architecture-type-light-1280.png`). Tier colours are checked on both
   surfaces.
9. **Left out of the first slice.** The treemap and the drawer. The first slice is the project tiles
   with slice strips and a project page.

## Side by side

| | A Outline | B Jump | C Endpoint atlas | D Slice board |
|---|---|---|---|---|
| Serves first | where a thing lives, shape | find a type by name | route → handler | shape |
| First screen | tree + overview | search box + suggestions | route index + trace | project tiles |
| Clicks to a type | 3, or filter + 1 | type + Enter | 2 via a route or matrix cell | 3, or filter + drill |
| Route → handler | chain card in the pane | chain card in the preview | chain + family + siblings | chain in a drawer |
| Shows tests hidden | yes | yes | n/a (routes) | yes |
| Works with no routes | yes | yes | falls back to the matrix | yes |
| 3,843 types | collapsed tree, virtualized rows | ranked, capped results | not type-centred | tiles, then drill |
| Build cost (this repo) | low: 015's pattern, existing map | low | medium: family rule, matrix | high: custom layout |
| Closest existing page | Diagrams (015) | none | none | none |

## How to open the mockups

Each mockup is one HTML file with the real maps inlined, with no network and no build step. Open
it straight from disk. Append `?repo=timewarp-architecture` for the large map (the default is
`timewarp-dev-tools`), and `&theme=dark` for the dark theme. The header's **Theme** button toggles
the theme, and **Change repository…** switches between the two maps.

`tools/build-mockups.py` rebuilds `mockups/*.html` from `tools/mockup-source/` and `data/`.
`tools/extract-map.py` turned the live page's HTML into `data/*.json`, and asserts that its counts
match the page's own summary line. `tools/take-screenshots.sh` takes the screenshots in `evidence/`.

## Alternative ideas: the Repo Lab

A second session produced five deliberately unusual prototypes — a transit map, a radial taxonomy,
a call-flow river, a pinboard, and a terminal — as idea generators, not as options. They are in
[alternatives/](alternatives/) with their own [readme](alternatives/readme.md), and their data is a
hand-written sample of this repository rather than the live map. They do not change the side-by-side
table. They sharpen two pieces that are already inside A: the route chain drawn as a ribbon or a
thread (T3), and the filter box doubling as an address bar (T7).
