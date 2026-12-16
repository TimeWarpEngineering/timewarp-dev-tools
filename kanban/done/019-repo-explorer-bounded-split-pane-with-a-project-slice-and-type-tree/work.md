# Work: 019 Repo Explorer bounded split pane with a project, slice and type tree

## Goal (implementer restatement)

Turn the Repo Explorer page from one tall list (100,033 px on `timewarp-architecture`) into one
screen that fits the shell: the Diagrams page's split pane (task 015), a sidebar tree on the left
and a detail pane on the right, each scrolling on its own.

Acceptance, in my words:

- **Bounded.** The page root takes the plugin host's height (`height: 100%`, `min-height: 0`,
  `overflow: hidden`). The shell's `.devtools-content` does not scroll for this page and the
  document never grows past the window. The sidebar and the detail pane are the two scroll
  containers. Checked at 1886 x 1030 and 1280 x 800, dark and light, on `timewarp-architecture`.
  The shell CSS is not touched.
- **Tree.** Projects → slices → types in `RepositoryMap` order. Each project shows its type count,
  each slice its type count, and the root shows the project count. It starts with every project
  collapsed. One filter box matches project name, slice label or type name ignoring case; counts
  follow the filter; clearing the filter brings back the expand state from before the filter. A
  **Hide tests** toggle hides test projects and says how many it hides. Rows are buttons, so Tab
  reaches them and Enter or Space toggles them.
- **D4 rule.** Test project = its evaluated references include `Microsoft.NET.Test.Sdk`,
  `TimeWarp.Jaribu`, xunit, NUnit or MSTest; otherwise path under `tests/` or a name ending
  `-tests`. Measure both halves on this repository and on `timewarp-architecture` and list where
  they disagree in `## Results`. Do not widen the rule; name a missed project if there is one.
- **Bar and chooser.** The header keeps the title, the root and Reload, and gains the counts and
  load time. Path box and Browse... move into a **Change repository…** popover that behaves as
  task 012 shipped (Enter or Open, browse, missing-path and no-`.slnx` messages). With no
  repository mapped, the chooser shows without a click. Works at 1280 wide.
- **Detail pane.** The repository overview: source, project/type/route counts, load time,
  workspace diagnostics in a `<details>`, and a projects table (project, relative path, slice root,
  type count). Selecting a tree node marks it and shows one summary line (name, kind, `path:line`)
  above the overview. A repository with no routes still reads as complete.
- **Scope.** Every interaction is a `TimeWarp.State` action on `RepoExplorerState`. No change to the
  loader (`IRepositoryLoader`, `SolutionRepositoryLoader`), to the map records (`RepositoryMap`,
  `ProjectMap`, `SliceMap`, `TypeMap`, `RouteMap`), or to the route-to-handler anchor link. No
  version bump, no release.
- **Tests and evidence.** A bUnit test for the tree's counts, filter, hide-tests toggle and
  collapse; a Playwright test that asserts the bounded layout and fails on the old page; evidence
  screenshots in both themes at both widths; build green with 0 warnings; the repo explorer, state,
  diagrams and standalone host runfiles pass.

## Review

- Round 1: Done

## Notes

- `RepositoryExplorerResult` gains `TestFrameworks` (relative project path → test framework
  packages its evaluated references include). `TestProjectRule.ReadFrameworks` fills it in
  `RepositoryExplorer.LoadAsync` while the Solution is open. The loader (`IRepositoryLoader`,
  `SolutionRepositoryLoader`), the map builder and the map records are unchanged.
- Roslyn's `Project` has no package references, only the metadata references the design-time build
  resolved. A package reference resolves into the NuGet packages folder
  (`{id}/{version}/lib|ref/{tfm}/{file}`), so the rule reads the package id from that path.
  `Microsoft.NET.Test.Sdk` ships no assembly; its `Microsoft.TestPlatform.TestHost` dependency
  stands for it.
- `RepositoryTreeView` and `NodeSummary` live in `map/` (namespace `…RepoExplorer.Map`): in
  `Features.Explorer` the global using of `Microsoft.CodeAnalysis.MSBuild` makes `ProjectMap`
  ambiguous.
- The old `ShellContent_Should_ScrollWithHeaderAndNavigationInPlace` test asserted the opposite of
  this card (the shell content scrolls on this repository). It is gone; the bounded checks are in
  the new `repo-explorer-layout.browser.cs` (moved out of `standalone-host.browser.cs`, which would
  have passed the 500-line limit, TWA0038).
- Port 5290 was held by a host running from the master checkout (another session), so evidence used
  this branch's Release host on 5391. That process was left alone.

## Spec corrections

- Original (Notes): "The flat routes table and the flat project list go away here for D6. The routes
  group in the tree arrives in `021`; until then the overview keeps the route count."
  Change: the flat project list goes; the **routes table stays** in the overview (below the projects
  table, only when the repository has routes) until `021`. Reason: the Scope line of this card says
  "Do not change … the route-to-handler anchor link (`021` retires it)", and card `021` lists
  "Remove the flat routes table, the `#type-…` anchors and the anchor-based handler link" as its own
  work. Removing the table here would drop the anchor link this card must not change, and leave no
  route-to-handler view between `019` and `021`. The goal (one bounded screen, the overview first,
  a no-route repository reads as complete) is unchanged: with 0 routes no table renders and the
  overview says "0 (no [ApiRoute] routes in this repository)". Since the tree opens collapsed, the
  handler link also selects its type and opens its project and slice, so the link is not dead.

## Checklist additions

- [x] `TestProjectRule` unit tests (`test-project-rule.classify.cs`).
- [x] Readme of the plugin describes the new page.

## Results

The Repo Explorer page is now one bounded screen, the Diagrams page's split pane (task 015): a
repository bar (root, project/type/route counts, load time, **Reload**, **Change repository…**),
a sidebar tree of **Projects → slices → types** with counts that opens collapsed, a
case-insensitive filter whose counts follow it and which restores the tree when cleared, and a
**Hide tests** toggle that states how many test projects it hides. The detail pane shows the
selected node's one-line summary (name, kind, `path:line`) above the repository overview: solution,
counts, load time, workspace diagnostics in a `<details>`, the projects table, and the routes table
only when there are routes. The path box and **Browse...** moved into a **Change repository…**
popover; with no repository mapped they show on the page as before. Every interaction is a
`RepoExplorerState` action (`SetFilter`, `ToggleHideTests`, `ToggleNode`, `SelectNode`,
`SetChooserOpen`). Test projects follow decision D4 (`TestProjectRule`). On `timewarp-architecture`
the document stays at the window height at 1886 x 1030 and 1280 x 800 in both themes while the
sidebar and the detail pane scroll on their own. No loader, map-model or version change.

### D4 measurement

| Repository | Projects | Reference half | Path/name half | Both | Test projects (either) | Disagree |
|---|---|---|---|---|---|---|
| timewarp-dev-tools (this branch) | 10 | 1 | 3 | 1 | 3 | 2 |
| timewarp-architecture `960ee245c`, restored copy | 55 | 21 (all TimeWarp.Jaribu) | 22 | 21 | 22 | 1 |
| timewarp-architecture `master` checkout as found (test projects not restored) | 55 | 0 | 22 | 0 | 22 | 22 |

Disagreements, all "path half yes, reference half no":

- timewarp-dev-tools: `timewarp-dev-tools-diagrams-test-host` and
  `timewarp-dev-tools-diagrams-test-providers` (under `tests/`). They are test support (a host and
  fake providers the tests run), not test runners.
- timewarp-architecture: `timewarp-testing` (`tests/common/timewarp-testing`), a shared test helper
  library.
- No project references a test framework outside `tests/` or without a `-tests` name, in either
  repository. No project that is clearly a test project is missed by the rule.

Finding: the reference half reads the design-time build's resolved references, so it is empty for a
project that was never restored. The `timewarp-architecture` master checkout had restored only its
33 source projects, so there the path half alone classified all 22 test projects. The restored copy
(`git archive HEAD` into `/tmp`, `dotnet restore`) is where the reference half was measured. The
explorer does not restore (task 003's loader rule), so on an unrestored repository D4 is the
path/name rule in practice.

### Bounded layout on timewarp-architecture (playwright-cli, this branch's host)

| Size, theme | `.devtools-content` scroll / client | document / window | sidebar scroll / client | detail scroll / client |
|---|---|---|---|---|
| 1886 x 1030 dark | 982 / 982 | 1030 / 1030 | 1732 / 871 | 6431 / 871 |
| 1886 x 1030 light | 982 / 982 | 1030 / 1030 | 1732 / 871 | 6431 / 871 |
| 1280 x 800 dark | 752 / 752 | 800 / 800 | 1732 / 618 | 10591 / 618 |
| 1280 x 800 light | 752 / 752 | 800 / 800 | 1732 / 618 | 10591 / 618 |

The Change repository popover at 1280 x 800 with the folder list open: x 556, y 151, 704 x 471,
inside the window.

### Evidence

- [evidence/readme.md](evidence/readme.md)
- [evidence/repo-explorer.png](evidence/repo-explorer.png)
- [evidence/repo-explorer-light-1886.png](evidence/repo-explorer-light-1886.png)
- [evidence/repo-explorer-dark-1280.png](evidence/repo-explorer-dark-1280.png)
- [evidence/repo-explorer-light-1280.png](evidence/repo-explorer-light-1280.png)
- [evidence/repo-explorer-change-repository-1280.png](evidence/repo-explorer-change-repository-1280.png)
- [evidence/repo-explorer-no-routes-filtered-light-1886.png](evidence/repo-explorer-no-routes-filtered-light-1886.png)

### Gates

- `./bin/dev build`: green, 0 warnings, 0 errors (final tree).
- `dotnet run --file tests/timewarp-dev-tools-tests/test-project-rule.classify.cs`: 5/5 passed (new).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs`: 7/7 passed (new, bUnit; final tree).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs`: 14/14 passed (edited; final tree).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-layout.browser.cs`: 3/3 passed (new, Playwright; final tree).
- `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs`: 5/5 passed (edited).
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.open.cs`: 6/6 passed (covers `RepositoryExplorer`).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer.references.cs`: 2/2 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/folder-browser.list.cs`: 5/5 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/slice-rule.assign.cs`: 7/7 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/state-plugin.render.cs`: 4/4 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs`: 13/13 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs`: 5/5 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-layout.browser.cs`: 3/3 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-host.browser.cs`: 7/7 passed.
- `./bin/dev deps check`: not run (no package reference changed; the dev CLI has no such command).
- The Playwright layout test fails on the old page: the old `standalone-host.browser.cs` test
  asserted `.devtools-content` scrollHeight > clientHeight on this repository at 1886 x 1030 and
  passed on master; the new test asserts scrollHeight <= clientHeight on the same page and size, and
  also requires `[data-qa=repo-explorer-sidebar]`, which the old page does not have.

### How to validate

Smoke:

1. `./bin/dev run ../timewarp-architecture` (or any repository with a `.slnx`) and open
   http://localhost:5290/repo-explorer. Wait for the map (about 30 to 60 s on timewarp-architecture).
2. Resize the window to 1886 x 1030 and to 1280 x 800, and switch the theme (dark and light).
3. In the tree, click a project, then one of its slices, then a type. Type `order` in the filter,
   then press **Clear**. Uncheck and check **Hide tests**.
4. Press **Change repository…**, press **Browse...**, press Escape. Open the popover again, type a
   missing path and press Enter; then browse to a folder with no `.slnx` and press
   **Open this folder**; then open a real repository.
5. On a repository with routes, click a handler link in the overview's routes table.

Expect:

- The window never scrolls: the bar stays in place, and the sidebar and the detail pane each scroll
  on their own (mouse wheel over one does not move the other).
- The tree opens with every project collapsed; each project and slice shows its type count, the
  root shows "N of M" while tests are hidden, and "(K projects hidden)" next to **Hide tests**.
- The filter narrows the tree ignoring case, opens the nodes that hold matches, updates the counts,
  and **Clear** restores the tree as it was.
- A clicked node is highlighted and its one-line summary (name, kind, `path:line`) sits above the
  overview.
- The popover lists folders inside the window at 1280; a missing path shows "… does not exist." and
  a folder with no `.slnx` shows "No .slnx file at the repository root …", each with the chooser in
  place and usable.
- The handler link selects the handler's type and opens its project and slice in the tree.
- A repository with no routes shows "0 (no [ApiRoute] routes in this repository)" and no routes
  table.

### Review disposition

- Round 1, effort 3, roster general.
- Counts: bug 0 open / 0 fixed / 0 wontfix; suggestion 0; nit 0. No findings raised.
- Disposition: clean (`review/disposition.md`).
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 54f346d1-2dfe-40ce-a180-56dfa9c11d74, max-turns 500, Done — 2026-12-16T07:16:32Z
- Review oracle: grok, task-work review, 2026-12-16. Effort 3, roster general, round 1. Disposition clean.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27db6-38ff-7c43-821c-bc7300bf793c, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-16T07:27:30Z

## Learnings

- Misread: the task Notes say the flat routes table and the flat project list go away here for D6, and that until card 021 the overview keeps the route count. The Goal restatement's detail pane lists the projects table, the route count, and the one-line summary, and it does not restate that the flat routes table goes away. The page keeps the routes table (see Spec corrections) so the route-to-handler anchor link this card must not change still has a home; card 021 removes the table. Acceptance does not require the table to be gone, and the route count is on the overview. Recorded as a misread, not a finding.
