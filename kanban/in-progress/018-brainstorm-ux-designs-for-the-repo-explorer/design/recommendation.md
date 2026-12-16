# Repo Explorer: recommendation

Options, the nine answers and the measurements are in [options.md](options.md). Mockups are in
[mockups/](mockups/) and screenshots in [evidence/](evidence/readme.md).

## Preferred: Option A, Outline, borrowing B's search and C's route chain later

Build the page as a bounded split pane. The sidebar holds a collapsible tree: **Routes** by area,
then **Projects → slices → types**, with counts, one filter and a hide-tests toggle. The detail
pane shows the selected node, and every node has a URL. The route detail is the route → request →
handler chain, which is the one idea all four options share. Option B's ranked search can come
later as the filter's upgrade, and Option C's Features × projects matrix as an overview view.

Why A:

- **It fixes every limit of today's page with the least new design.** It is the pattern task 015
  proved on the Diagrams page in this shell, so the layout, scrolling and theme work is known. The
  first screen drops from 100,033 px of open lists to one screen with an outline and an overview.
- **It works for every repository.** This repository has 0 routes, 10 projects and 277 types.
  `timewarp-architecture` has 92 routes, 55 projects and 3,843 types. A is the only option whose
  first screen is useful for both without a fallback.
- **The tree is the map.** Projects, slices and types are what `RepositoryMap` already holds, in
  the same order. A needs no new data and no heuristics. The first slice changes only the page
  and its state.
- **It keeps "where am I".** The tree, the breadcrumbs and the URL always agree, which B (no
  structure) and D (one level at a time) do not.

Why the others lost:

- **B, Jump.** It is the fastest way to find a type by name, but it is the only option with no
  structure on screen, and it does nothing for "show me the shape". Its value fits inside A: the
  filter box becomes the Jump box (T7) with the same ranking, and the tree stays. That keeps one
  page instead of two models.
- **C, Endpoint atlas.** It is the best route-to-handler view, and the matrix is the only view
  that shows a feature crossing projects (20 of 42 slice labels do in `timewarp-architecture`).
  But it is lopsided: this repository would open on an empty Routes tab, and a type is reachable
  only through a route or a cell. A takes its chain card now (T3) and can add the matrix as a view
  later (T9). The request family relies on a name-prefix rule the map does not record, so it waits.
- **D, Slice board.** It is the clearest picture of a large repository's shape, but it is the
  costliest to build and keep accessible, and it shows the least text per screen. Its key insight,
  each project's tier mix, is already a one-line bar in A's overview table. Today it would mostly
  draw grey: 43 of 55 projects have no slice-root match.

## What A defers

- **What changed since the last look.** That needs a previous map to compare against. Keeping one
  on disk is out of scope (no cache on disk, task 017's placement rules). An in-memory diff between
  two loads in one host lifetime is possible but not asked for yet.
- Ranked search with capital-initials matching and `?q=` links (B, follow-up T7).
- The Features × projects matrix (C, T9) and the request family across projects (C).
- The tile board and treemap (D).
- Source text, opening a file in an editor, and type members. The map has `path:line` only.
  Reading files is read-only and local, but it is a new capability.
- Progress while a large map loads (T6). Before it lands, the page keeps today's message, moved
  into the bounded layout.

## The lab alternatives

A second session produced five unusual prototypes: Metro, Herbarium, Call River, Pinboard and Repo
Shell. They are in [alternatives/](alternatives/) with a [readme](alternatives/readme.md) that says
what each one bets on. They do not change the order above. Two ideas are already inside A: the
route chain drawn as a ribbon or a thread (T3), and the filter box doubling as an address bar
(T7). The rest make the cost of a non-list model concrete: Metro and Herbarium need edges between
slices that the map does not hold, and the Pinboard needs persistence the plugin is not allowed.

## Decisions for Steven

1. **D1, direction.** A as the frame, with B and C folded in as above? Or one of B, C or D as the
   frame?
2. **D2, repository in the URL.** Put the repository in every link as `?repo=<path>`, so a link
   opens the repository it was copied from, and a reload or host restart keeps it? Or keep today's
   rule, where the host holds the choice and a link opens whatever it last mapped? A pasted
   `?repo=` link starts a design-time build of that local path (63 s for `timewarp-architecture`).
   That is a local read on localhost, but it is a side effect of opening a link.
3. **D3, recent repositories.** Keep a list of repositories mapped since the host started, in
   memory only (gone on restart)? Keep one in the browser's localStorage, which survives restarts
   but is storage, even if client-side? Or offer no list?
4. **D4, what is a test project.** The mockups use "path under `tests/` or name ending `-tests`",
   which finds 22 of 55 in `timewarp-architecture` and 3 of 10 here. The alternative is a rule the
   loader reads from the project, such as a reference to `Microsoft.NET.Test.Sdk` or
   `TimeWarp.Jaribu`, or `IsTestProject`. `IsTestProject` would need a CompilerVisibleProperty in
   the mapped repository, which this plugin cannot add.
5. **D5, unsliced projects.** Show the 43 of 55 projects whose slice root matches no namespace
   quietly as "Outside slices", as today? Or flag them with a hint to set `TimeWarpSliceRoot`
   (T8)? The hint is a map fact. It is not a rule this plugin enforces.
6. **D6, the old flat list.** Drop it, or keep a "show everything" link for people who Ctrl+F the
   page today?

## Follow-up implementation tasks

Each one is sized for one walk, in order. T1 to T3 are the first usable version. T4 onwards are
independent once T2 has landed.

| Id | Title | Scope (one line) |
|----|-------|------------------|
| T1 | Repo Explorer: bounded split pane with a project / slice / type tree | Bound the page to the plugin host (task 015 pattern). Move the chooser into a repository-bar popover. Add a sidebar tree, collapsed by default, with counts, a filter, and hide tests (rule per D4). The right pane shows the repository overview. |
| T2 | Repo Explorer: detail panes and deep links | Project, slice and type panes with breadcrumbs. Plugin sub-path routes `projects/{name}`, `projects/{name}/slices/{slug}` and `types/{slug}` (slugs, because `{*SubPath:nonfile}` rejects a dotted last segment). The tree follows the URL, and Back / Forward work. |
| T3 | Repo Explorer: routes in the tree and the route → request → handler chain | A Routes group by area with no-handler markers. A route pane with the chain card, and `routes/{verb}/{template}` links. Retire the anchor-based handler link and the flat routes table. |
| T4 | Repo Explorer: repository in the URL and recent repositories | Per D2 and D3: `?repo=` on every link, and a recent list in `RepositoryExplorer` memory shown in the chooser popover. |
| T5 | Repo Explorer: virtualize long lists and keyboard tree navigation | Render tree rows past a few hundred with `<Virtualize>`. Add `/` to filter, arrows to move and fold, and Enter to open. |
| T6 | Repo Explorer: show load progress for a large map | The loader reports stages (opening the solution, design-time build, mapping project n of N) and the page shows them. Check on `timewarp-architecture` (63 s today). |
| T7 | Repo Explorer: Ctrl+K jump box | Ranked search (exact, prefix, substring, capital initials) over types, routes, slices and projects, with scope chips, preview, and a `?q=` link (option B). |
| T8 | Repo Explorer: flag projects whose slice root matches nothing | Per D5: a map note on each project whose `SliceRoot` matches no namespace, with a hint to set `TimeWarpSliceRoot`. |
| T9 | Repo Explorer: Features × projects view | A matrix of slice labels against projects with type counts. Each cell links to the slice (option C). |
