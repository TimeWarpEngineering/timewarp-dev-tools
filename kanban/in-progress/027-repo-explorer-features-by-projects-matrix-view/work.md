# Work: Repo Explorer Features by projects matrix view (027)

## Goal (implementer restatement)

Add a second view to the Repo Explorer page: a matrix of slice labels (rows) against projects
(columns), each cell the number of types that project's slice with that label holds. It shows a
feature that spans projects at a glance, which the one-project-at-a-time tree hides.

Acceptance, in my words:

- Rows are slice labels, sorted by their total type count (most first, ties by label); columns are
  the projects in `RepositoryMap` order. A project with no slice of a row's label has an empty
  cell. The types that sit outside every slice root form their own "Outside slices" row, pinned at
  the end whatever its total (so a project that is wholly outside slices still shows its count).
  Each row shows its total.
- Every cell with types links to that slice's pane (task 020's `projects/{p}/slices/{s}`). A
  column header links to the project pane; a row header links to a label view that lists that
  label's slices across the projects (a new deep link, `labels/{label}`, with its own pane).
- A filter box on the matrix narrows rows to labels that contain the text (case-insensitive).
  The sidebar's Hide tests toggle drops test projects' columns, the same way it drops them from
  the tree, and the matrix says how many it hid.
- The matrix is a URL (`/repo-explorer/matrix`) reached from a view switch in the repository bar.
  Opening it keeps the tree's selection (the tree still highlights the node), the switch's "Detail"
  link returns to that node's URL, and browser Back returns to the URL the person came from.
- On `timewarp-architecture` the matrix stays readable at 1886 and at 1280 px wide: sticky row
  and column headers, and I measure which headers or cells get truncated at each width and record
  it under `## Results`.
- Tests: a bUnit runfile for cell counts, sort, the outside-slices row, filter and hide tests, and
  links; a Playwright runfile for the view switch, Back, and a cell / header link. Evidence
  screenshots in the light and dark theme. `./bin/dev build` green. No version bump, no release.

## Results

The Repo Explorer gets a Features × projects view: a matrix of slice labels against projects with
the type count of each project's slice in each cell, reached from a Detail / Features × projects
switch in the repository bar at `/repo-explorer/matrix`. Labels sort by total types, with the
Outside slices row pinned last; projects keep the map's order, and a project with no types is left
out (the bar says how many). A cell links to the slice pane, a project header to the project pane,
and a label to a new label pane at `/repo-explorer/labels/{label}` that lists the label's slices
across projects. The matrix has its own label filter, follows the sidebar's Hide tests, and keeps
the tree's selection: the tree still highlights the node, Detail links back to it, and Back returns
to the URL the person came from. The row labels, the project headers and the Total column are
sticky, so a wide matrix scrolls without losing them. `FeatureMatrix` (map) builds the view;
`NodeRoute` gains the `matrix` and `labels/{label}` routes; `RepoExplorerState` gains
`MatrixShown`, `SelectedLabel` and `MatrixFilter` (`SetMatrixFilter`). No version bump.

### Measurement on timewarp-architecture

Release host, Chromium, 1030 px high, Hide tests on: 33 project columns, 43 label rows (42 labels
plus Outside slices, 834 types), table 1212 × 1282 px. Measured in the page (scrollWidth against
clientWidth of each label link, scrollHeight against clientHeight of each rotated project name, and
each cell):

| Width | Matrix box | Columns fully in view | Sideways scroll | Labels cut | Project names cut | Cells cut |
|-------|------------|-----------------------|-----------------|------------|-------------------|-----------|
| 1886 | 1214 × 799 | 33 of 33 | no | 0 of 43 (widest 191 px of 16 rem) | 4 of 33 | 0 |
| 1280 | 624 × 774 | 14 of 33 | yes; labels and Total stay pinned | 0 of 43 | 4 of 33 | 0 |

The four cut project names are longer than the 10 rem header (`timewarp-architecture-analyzers`,
`timewarp-architecture-attributes`, `timewarp-architecture-convention-analyzers`,
`foundation-contracts-generators`); each ends in an ellipsis and its link's title holds the whole
name. Both widths scroll down to reach every row, with the project headers sticky. The first
capture at 1886 needed a sideways scroll (1324 px table in a 1230 px box, Total off screen); the
Total column was then pinned to the right edge and the cell minimum narrowed from 2 rem to 1.75 rem
so all 33 columns fit.

### Evidence

- [evidence/repo-explorer-matrix.png](evidence/repo-explorer-matrix.png): the matrix at 1886, light theme, tree selection kept.
- [evidence/repo-explorer-matrix-dark.png](evidence/repo-explorer-matrix-dark.png): dark theme, scrolled to the Outside slices row.
- [evidence/repo-explorer-matrix-1280.png](evidence/repo-explorer-matrix-1280.png): the matrix at 1280.
- [evidence/repo-explorer-matrix-filtered-dark.png](evidence/repo-explorer-matrix-filtered-dark.png): the label filter `role`, dark theme.
- [evidence/repo-explorer-labels-identity.png](evidence/repo-explorer-labels-identity.png): the label pane for Identity.
- [evidence/readme.md](evidence/readme.md)

### How to validate

Smoke: `./bin/dev run ../timewarp-architecture`, open `/repo-explorer`, select a slice in the tree,
then click **Features × projects** in the bar.
Expect: the matrix replaces the detail pane with labels by total and Outside slices last, the tree
row stays highlighted, **Detail** goes back to the slice, and browser Back returns to it too. A cell
opens its slice pane, a project header its project pane, a label its label pane (whose
"Features × projects" crumb returns to the matrix). Typing in "Filter slice labels" narrows the
rows ("n of N labels"); unticking Hide tests adds the test projects' columns.

Gates on the committed tree:

- `./bin/dev build`: green (0 warnings, 0 errors).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-matrix.render.cs`: 5 passed (new).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-matrix.browser.cs`: 2 passed (new, Playwright).
- `dotnet run --file tests/timewarp-dev-tools-tests/node-route.match.cs`: 20 passed (covers NodeRoute).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs`: 9 passed (covers the page and detail pane).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs`: 7 passed (covers the detail pane).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-route-tree.render.cs`: 5 passed (covers FollowRoute and the page).
- `./bin/dev deps check`: not run; no package reference changed.

Fix pass (implement-fix-2, CI red):

- `./bin/dev build`: green (0 warnings, 0 errors).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-progress.render.cs`: 3 passed, 8 runs in a row (before the fix it failed about 1 run in 2 to 3 locally, at line 168).

### CI fix: SupersededLoad_Should_ShowTheNewLoadsStageOnly

CI run 49901739160 failed on both attempts with one test,
`repo-explorer-progress.render.cs` `SupersededLoad_Should_ShowTheNewLoadsStageOnly` (line 168: the
bar's root stayed empty for 30 s). Master is red with the same test since PR #26 (run 49894220522),
so this diff did not cause it. The failure is a test thread-starvation flake. Instrumented runs
showed `Adopt` for the later load landing exactly 30 s after the last render, when the wait timed
out. The later load is a `Task.Run` task. The test's `await later.WaitAsync(Wait)` resumed inline on
the pool thread that finished it, ahead of the page's `LatestAsync` continuation. That continuation
is registered only once the earlier load's map build ends, and that build was often still running.
The test then called the blocking `WaitForAssertion`, which held that thread, so the page's
continuation (and the render that shows the root) could not run until the timeout. Fix: that one wait is now
`await WaitForAssertionAsync(...)`, which frees the thread. The Design region records why. No
product change: the product's load path never blocks a pool thread.

### Review

Round 1, effort 3, roster general, turn cap 200. Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Disposition at the end of round 1: clean.

Round 2, effort 1, roster general, turn cap 80. Scope: the superseded-load wait and the CI-fix record, not the whole task diff. Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Disposition: clean. No open findings and no wontfix. Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`. Gates were not re-run; the fix-pass record above covers the delta.

## Spec corrections

- Original: "a project outside slices is a row of its own at the end". Read as: the types that sit
  outside every slice root form one "Outside slices" row, always last; a project with no slice-root
  match shows its count only in that row. Rows are labels, so a project cannot be a row; this keeps
  the requirement's intent (unsliced code is visible and set apart at the end).
- Original: "a row and column header links to the project and to the label's slices". The map had
  no label view, so this task adds one: `/repo-explorer/labels/{label}`, a pane listing that label's
  slices across projects, each linking to its slice pane.

## Review

- Round 1: Done
- Round 2: Done
## Notes

- The matrix filter is its own box, not the sidebar filter: the sidebar's matches project and type
  names too, and narrowing rows by a type name would hide every row. Hide tests is the sidebar's
  checkbox, shared, and the matrix bar says how many test projects it hides.
- A label URL clears the tree selection, as the overview does: a label is not a tree node.
- Evidence host ran on port 5297: another session's host held 5290, so `dev run` could not bind.

## Learnings

Misread, recorded and not filed. The requirements bullet says "a project outside slices is a row of its own at the end." The restatement reads that as one Outside slices row (the glossary's Outside slices group: types whose namespace is outside the slice root), pinned last, with projects staying columns. A project with an unmatched slice root then shows its count in that row, not as a row of its own. That reading matches the acceptance criterion ("an outside slices row"), task 018's T9, and the spec correction already in this file. The matrix that shipped follows the restatement. Round 2 checked the restatement against the task again and found no further mismatch.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 48caacae-5bfd-48e8-b605-dbd5df8691c8, max-turns 500, Done — 2026-12-16T20:39:08Z
- Review oracle: general, grok, session 01a28095-0ca3-7aa1-8d69-5f5521974fee, effort 3, roster general, round 1, turn cap 200, artifacts round-1/general.md, round-1/merged.md, disposition.md — 2026-12-17
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28095-0ca3-7aa1-8d69-5f5521974fee, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-16T20:50:26Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 46135843-938b-4f21-b9c3-88fa58649e5f, max-turns 500, Done — 2026-12-16T21:11:13Z
- Review oracle: review-2 by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 01a280b2-6c49-7060-b7fd-74257ffde26a, effort 1, roster general, round 2, turn cap 80, artifacts round-2/general.md, round-2/merged.md, disposition.md — 2026-12-17
