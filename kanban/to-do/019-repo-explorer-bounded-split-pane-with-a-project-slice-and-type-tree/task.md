# Repo Explorer: bounded split pane with a project, slice and type tree

T1 of task 018's follow-up table (card `019`).

## Description

The Repo Explorer page (plugin `repo-explorer`, tasks 003, 011, 012) is one long page. Its
2026-12-16 measurement: 7,530 px tall for this repository (10 projects, 277 types), and
**100,033 px** for `timewarp-architecture` at 1886 x 1030 (55 projects, 3,843 types, 92 routes,
63 s to load). Project `<details>` are open, slices and types are flat lists, and nothing is
filtered, collapsed or searchable.

Task 018 (`kanban/done/018-…/design/recommendation.md`) chose **A Outline** as the frame (D1): a
bounded split pane with a sidebar tree and a detail pane, borrowing task 015's proven pattern from
the Diagrams page. This card builds the first usable screen. Panes and deep links are card `020`,
routes in the tree and the chain are `021`.

## Requirements

### Bounded layout

- The page fits the plugin host exactly: the root takes the content height (`height: 100%`,
  `min-height: 0`, `overflow: hidden`), the sidebar and the detail pane scroll independently, and
  the shell's content area keeps the page scroll (task 012). No page-level scroll rule is added.
- At 1886 x 1030 and at 1280 x 800, on `timewarp-architecture`, the document does not grow past the
  viewport and both panes scroll inside it.

### Sidebar tree

- One collapsible tree: **Projects → slices → types**, in `RepositoryMap` order, each node with its
  count (types in a project, types in a slice, projects in the repository).
- It opens collapsed to the project level. A project expands to its slices; a slice to its types.
- One filter box filters the tree case-insensitively over project name, slice label and type name.
  Counts follow the filter, and a cleared filter restores the tree.
- A **Hide tests** toggle hides test projects and states how many are hidden.
- The tree is reachable by Tab and toggled by Enter or Space. Arrow-key navigation and
  virtualization are card `023`.

### The test-project rule (D4)

A project is a test project when its evaluated project references `Microsoft.NET.Test.Sdk`,
`TimeWarp.Jaribu`, xunit, NUnit or MSTest. When it references none of those, the path/name rule
decides: path under `tests/`, or a project name ending `-tests`.

Record in `## Results`, for this repository and for `timewarp-architecture`: how many projects each
half of the rule classifies, and the projects where the two halves disagree. D4 is the least certain
decision in task 018, so this measurement is how it gets settled. If a project is clearly a test
project and the rule misses it, say so and name it; do not quietly widen the rule.

### Repository bar and chooser

- The header keeps the plugin title, the repository root, and **Reload**.
- The repository counts and load time move into the bar or the overview.
- The path box and **Browse...** move into a **Change repository…** popover. Inside it, behavior is
  what task 012 shipped: type a path and press Enter or **Open**, browse folders on the host, a
  missing path or a folder with no `.slnx` shows the existing message, and the chooser stays usable.
  With no configured path the chooser shows. The popover works at 1280 wide.

### Detail pane

- The pane shows the repository overview on the page's base URL: solution or repository, project,
  type and route counts, load time, the workspace diagnostics as a `<details>`, and a projects table
  (project, relative path, slice root, type count).
- Selecting a node marks it in the tree and shows a one-line summary (name, kind, `path:line`) above
  the overview. Card `020` replaces that with the real panes.
- A repository with no routes reads as complete: the overview is the first screen, not an empty
  table.

### Scope

- Interactions stay `TimeWarp.State` actions on `RepoExplorerState`.
- Do not change the loader, `RepositoryMap`, or the route-to-handler anchor link (`021` retires it).
- No version bump and no release.

## Acceptance criteria

- [ ] The page is viewport-bounded on `timewarp-architecture`: the shell content does not scroll and the sidebar and detail pane scroll independently, at 1886 x 1030 and 1280 x 800 in dark and light.
- [ ] The tree shows projects, slices and types with counts, opens collapsed, filters case-insensitively, and hides test projects with a stated count.
- [ ] The D4 rule is implemented and measured on this repository and `timewarp-architecture`; the counts and disagreements are in `## Results`.
- [ ] The **Change repository…** popover reproduces task 012's typed-path and browse behavior, including the missing-path and no-`.slnx` messages, and works at 1280.
- [ ] The overview shows projects, types, routes, load time, diagnostics and the projects table, and a no-route repository still reads as complete.
- [ ] Selecting a tree node shows its one-line summary; no dead controls.
- [ ] A bUnit test covers the tree's counts, filter, hide-tests toggle and collapse; a Playwright test asserts the bounded layout and fails on the old page.
- [ ] Evidence screenshots exist in both themes at both widths.
- [ ] `./bin/dev build` is green with 0 warnings and the repo explorer, state, diagrams and standalone host runfiles pass.
- [ ] No version bump, no release, no change to the loader or the map model.

## Checklist

- [ ] Bound the page and split it into sidebar and detail pane
- [ ] Sidebar tree with counts, filter, hide tests and collapsed start
- [ ] D4 test-project rule and its measurement on both repositories
- [ ] Repository bar and the **Change repository…** popover
- [ ] Overview pane with diagnostics and projects table
- [ ] bUnit and Playwright tests, evidence in both themes
- [ ] Existing runfiles green

## Session

- Created: ses_d8322d261ffe1uYI44tW99M5wH (2026-12-16)

## Notes

- Design input: `kanban/done/018-brainstorm-ux-designs-for-the-repo-explorer/design/options.md`
  (Option A), `recommendation.md` (D1, D4, D6), and the mockup
  `design/mockups/outline.html?repo=timewarp-architecture` — open it from disk to see the target.
- Task 015 is the pattern to copy for the split pane: `.diagram-list` scrolls on its own, the stage
  stays put, the sidebar collapses. Do not invent a new layout.
- The flat routes table and the flat project list go away here for D6. The routes group in the tree
  arrives in `021`; until then the overview keeps the route count.
- Evidence belongs in this kitchen's `evidence/` and is listed in `evidence/readme.md`.
