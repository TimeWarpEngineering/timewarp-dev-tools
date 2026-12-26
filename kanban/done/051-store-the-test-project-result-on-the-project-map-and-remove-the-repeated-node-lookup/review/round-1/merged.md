# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 19b5b29d24798461434c7ec63669808f869d7bf7..197750e4e3368fb25490ee5e96e9292332e19b8c
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/features/explorer/repo-explorer-state.follow-route.cs:92

Opportunity. The recorded results do not cover the changed route handling. Trigger (produced): this change rewrote the Hide tests check at line 92 and the OpenFilteredAncestors call at line 104, but `### How to validate` in work.md lists only the classify, diagram-route, node-route, jump, tree and matrix runfiles, and no full `./bin/dev test` run. The test for the Hide tests branch is TestProjectLink_Should_ShowTestProjectsSoItsRowShows in tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs, which is not listed. The page screenshot shows Hide tests off on a test project link, but the record does not say whether the route or a click turned it off. Impact: a reader cannot tell from the record that opening a link to a test project still reveals its row. No defect was found by reading the code. Fix: run repo-explorer-routes.render.cs (or `./bin/dev test`) and add the result to `### How to validate`. Recurrence: CI runs the full test suite on the PR.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerDetail.razor:45

Violation of a style rule, cosmetic only. Deleting the TestFrameworks parameter left two blank lines in a row in three files: RepoExplorerDetail.razor:45, RepoExplorerMatrix.razor:19 and RepoExplorerTree.razor:64. Master has none in these files. Trigger (produced): the lines are in this diff. Impact: they break .editorconfig:97, `dotnet_style_allow_multiple_blank_lines_experimental = false:warning`; the recorded build reported zero warnings, so it did not catch them in razor files. Fix: delete one blank line in each file. Recurrence: a formatting check that also covers razor @code blocks.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/map/repository-map.cs:59

Opportunity. ProjectMap gained TestProjectVerdict, but the Design region of repository-map.cs, which explains facts such as SliceRootMatched, Declarations and RouteSlug, does not mention it. The change also deleted the repository-explorer.cs Design note that said the test frameworks sit beside the map and why. Trigger (produced): a reader looks in the map's Design region for why the verdict is on the map. Impact: the reversal of that earlier decision is recorded only in the task kitchen. Fix: add one or two lines to the repository-map.cs Design region saying that TestProjectVerdict (task 051) is recorded by the builder from the same project the scan selected, because the workspace is gone once the map exists, and that every view reads this one verdict. Recurrence: none needed beyond the Design region.

## Evidence

- repo-explorer-page.png
- repo-explorer-matrix.png

## Reviewer summary

Round 1 review of task 051 at 197750e. The code change is correct and matches both the task card and the implementer's restatement, so there is no misread to record. ScanProjectAsync now reads the frameworks from the project already selected for the map and stores a TestProjectVerdict on ProjectMap. ReadFrameworks, RepositoryExplorerResult.TestFrameworks, the three component parameters and the extra view arguments are gone, with no references left in source or tests. NodeSummary.Of builds the same header values from the resolved NodePath that Find built. PathOf and FocusableCount are deleted; IsOverview and Disagrees are kept. Both screenshots were opened and read correctly as product pages.

Three small findings are open. M1: the recorded test runs leave out repo-explorer-routes.render.cs, which covers the changed Hide tests branch in follow-route. M2: deleting the parameters left double blank lines in three razor files. M3: the Design region in repository-map.cs does not mention the new verdict field, and the note that explained the old placement was deleted.

I ran no build, test, audit or hook, and no targeted command was needed. This was a read of the diff, the surrounding code and the recorded results. The branch is 3 commits behind master; those commits touch only kanban files.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
