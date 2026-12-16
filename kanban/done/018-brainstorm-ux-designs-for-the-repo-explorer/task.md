# Brainstorm UX designs for the Repo Explorer

## Description

The Repo Explorer page (plugin `repo-explorer`, tasks 003, 011, 012) works, but it is not yet a
repository map Steven reaches for. It is one long page: a repository path box with **Browse...**, a
summary line with the load time, optional workspace diagnostics, a flat routes table, and then
every project in an open `<details>` with each slice and a flat list of all its types. Nothing on
the page can be searched, filtered, collapsed by default, or linked to. Task 012 measured this
repository's page at 4796 px tall at 1886 by 1030. A repository with more projects and types is far
worse.

Task 003 built the map to prove the map exists. Task 012 made it scroll and let Steven choose a
repository. Task 015 fixed the Diagrams page layout against a real large repository after the fact.
Do the thinking before the next Repo Explorer slice: what should this page be, and what does its
first working version look like?

This is a design task. It delivers design options, mockups drawn from real map data, and a
recommendation. It does not change product code, bump the version, or cut a release. The
implementation slices come out of the chosen design as proposed follow-up tasks.

## Requirements

### Start from what exists

- Read the plugin (`source/timewarp-dev-tools-repo-explorer`: the page, `RepoExplorerState`, the
  loader, `RepositoryMap` and its projects, slices, types and routes) and open the page in a
  browser (`./bin/dev run`, `/repo-explorer`). Look at this repository, and at one large one on
  this machine (`timewarp-architecture`, `timewarp-ramani`, or `timewarp-ganda`).
- Record in `design/options.md`, in a few lines each: what the page shows today, what each part is
  for, and the handful of things that stop it being useful. The options are the point; keep the
  current-state section short.
- Treat what task 015 settled for the Diagrams page as one proven pattern, not the only one: a
  sidebar with a filter, collapsible groups with counts, a hide-tests toggle, a collapsible list,
  and a split pane that scrolls independently inside the shell.
- Hold the existing constraints: a read-only view of a local repository, no network, no AI, no
  cache on disk, localhost only, no authentication. The shell owns page scrolling (task 012), so a
  design does not invent its own page scroll.

### Questions every option answers

1. **Why open the page.** Find a type by name, see the shape of a repository, follow a route to its
   handler, find where a slice lives, or see what changed since the last look. Name the one the
   design serves first.
2. **Navigation.** One page, a sidebar tree, drill-down project to slice to type, or a canvas. What
   is on screen first, and how many clicks from the repository to one type.
3. **Finding things.** What can be filtered or searched (projects, slices, types, routes, handler
   names), jump-to-type-by-name, breadcrumbs, back and forward, keyboard use.
4. **Route to handler.** Today a route links to an anchor in the project list. Say what the link
   should do instead, and what a handler shows about its request, route, project and slice.
5. **Scale.** Behavior at this repository (7 projects and 165 types when task 012 measured it) and
   at 20+ projects with 500+ types. What is collapsed, virtualized, or paged, and what the page shows while a large map
   loads.
6. **Repository choice.** Where the path box and **Browse...** live, whether recent repositories
   are offered, what survives a browser reload and a host restart, and whether the repository is in
   the URL.
7. **Deep links.** Whether a type, slice or route has a URL, and what it looks like.
8. **Shell fit.** Both themes, the navigation rail, a viewport about 1886 by 1030 and one about
   1280 wide, and the shell's content scroll.
9. **Scope.** What the design deliberately leaves out of its first implementation slice.

### Deliverables under `design/` in this kitchen

- `design/options.md`: three or four distinct options. Each has a name, its intent in one
  paragraph, what it optimizes, what it costs, its answer to all nine questions, and how it behaves
  at the two repository sizes.
- `design/mockups/<option>.html`: one self-contained HTML + CSS mockup per option. No framework,
  no build step, opened straight from the file. Fill it with a real map: real project names, slice
  labels and tiers, type counts and names, route verbs, templates and handler names, diagnostics,
  and load time. Take the numbers from a live page; do not invent rows, and do not draw a mockup
  with an image model.
- `design/evidence/` and its `readme.md`: for every mockup, a screenshot in dark and light at about
  1886 by 1030 and about 1280 wide, taken with Playwright, each shot named and tied to its option.
- `design/recommendation.md`: the preferred option and why the others lost, what it defers, the
  decisions only Steven can make, and the follow-up implementation tasks this repo should get
  (a title and a one-line scope each, small enough for one walk).

### Constraints

- Change nothing outside `kanban/` in this repository. No product code, no tests, no version bump.
- No network calls and no NuGet package added for the mockups.
- The mockups use the real map, so a mockup's counts can be checked against the live page for the
  same repository.
- Steven picks the direction. An unattended pass produces the options, the mockups and a
  recommendation; it does not land a UI change.

## Acceptance criteria

- [x] Today's page and its limits are described, from the code and from a browser, on this
      repository and on a large one.
- [x] Three or four distinct options, each answering all nine questions.
- [x] Every option has a static HTML mockup built from a real map, and its counts match the live
      page for that repository.
- [x] Screenshots of every mockup in both themes at both viewports, listed in
      `design/evidence/readme.md`.
- [x] `design/recommendation.md` names a preferred option, the decisions Steven must make, and the
      follow-up implementation tasks.
- [x] The task's changes are all under `kanban/`.

## Checklist

- [x] Read the page, state, loader and map model; record today's UX and its limits
- [x] Open this repository and a large repository in a browser; record counts and load times
- [x] Draft three or four design options that answer the nine questions
- [x] Build one static HTML mockup per option from real map data
- [x] Take screenshots in both themes at both viewports
- [x] Write the recommendation and the decisions for Steven
- [x] Propose the follow-up implementation tasks

## Session

- Created: ses_d8322d261ffe1uYI44tW99M5wH (2026-12-16)

## Review skip

Design artifacts and prose in the kitchen. No product code, no tests, no ABI. Steven's read of the
options is the review.

## Notes

- Origin: Steven 2026-12-16, "create a kanban task in which we will use to brainstorm UX designs for
  the Repo Explorer".
- Related: 003 built the map, 011 registered it in the standalone host, 012 added scrolling and the
  repository chooser, 015 fixed the Diagrams page layout on a large repository.
- The idea for the Repo Explorer came from [Nodeway](https://nodeway.app/) through the timewarp-intel
  evaluation `2026-11-22-nodeway`. Do not install or run Nodeway; the requirements are the design
  input, and the earlier options can look at it only as published screenshots in that evaluation.
- The plugin stays read-only and domain-free. A design that wants runtime state, a database or an
  index on disk is out of scope here; it belongs in task 017's placement rules.
- `./bin/dev test` takes no file argument; run runfiles with `dotnet run --file`.
