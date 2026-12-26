# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 19b5b29d24798461434c7ec63669808f869d7bf7..197750e4e3368fb25490ee5e96e9292332e19b8c
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-repo-explorer/features/explorer/repo-explorer-state.follow-route.cs:92

Opportunity. The recorded results do not cover the changed route handling. Trigger (produced): this change rewrote the Hide tests check at line 92 and the OpenFilteredAncestors call at line 104, but `### How to validate` in work.md lists only the classify, diagram-route, node-route, jump, tree and matrix runfiles, and no full `./bin/dev test` run. The test for the Hide tests branch is TestProjectLink_Should_ShowTestProjectsSoItsRowShows in tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs, which is not listed. The page screenshot shows Hide tests off on a test project link, but the record does not say whether the route or a click turned it off. Impact: a reader cannot tell from the record that opening a link to a test project still reveals its row. No defect was found by reading the code. Fix: run repo-explorer-routes.render.cs (or `./bin/dev test`) and add the result to `### How to validate`. Recurrence: CI runs the full test suite on the PR.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerDetail.razor:45

Violation of a style rule, cosmetic only. Deleting the TestFrameworks parameter left two blank lines in a row in three files: RepoExplorerDetail.razor:45, RepoExplorerMatrix.razor:19 and RepoExplorerTree.razor:64. Master has none in these files. Trigger (produced): the lines are in this diff. Impact: they break .editorconfig:97, `dotnet_style_allow_multiple_blank_lines_experimental = false:warning`; the recorded build reported zero warnings, so it did not catch them in razor files. Fix: delete one blank line in each file. Recurrence: a formatting check that also covers razor @code blocks.

### M3 — Severity: nit — Status: open

- Location: source/timewarp-dev-tools-repo-explorer/map/repository-map.cs:59

Opportunity. ProjectMap gained TestProjectVerdict, but the Design region of repository-map.cs, which explains facts such as SliceRootMatched, Declarations and RouteSlug, does not mention it. The change also deleted the repository-explorer.cs Design note that said the test frameworks sit beside the map and why. Trigger (produced): a reader looks in the map's Design region for why the verdict is on the map. Impact: the reversal of that earlier decision is recorded only in the task kitchen. Fix: add one or two lines to the repository-map.cs Design region saying that TestProjectVerdict (task 051) is recorded by the builder from the same project the scan selected, because the workspace is gone once the map exists, and that every view reads this one verdict. Recurrence: none needed beyond the Design region.

## Reviewer notes

Reviewed the full product and test diff against the task card and the goal restatement, plus the surrounding builder, map, tree view, sidebar, node path, route-following and page code.

Correctness: the old ReadFrameworks and the map builder chose projects the same way (C# only, first per file path), so moving the read into ScanProjectAsync keeps the result the same and removes the duplicate selection. The verdict is computed before the null-compilation return, so a project without a compilation still gets one, as before. The path, name and frameworks passed to Classify are the same values the old overload used. NodeSummary.Of checks type, then slice, then project, which matches how NodePath.Key is formed, and it returns the same name, kind, location and title as the old Find.

Deletions: a text search found no remaining use of ReadFrameworks, TestFrameworks, PathOf or FocusableCount in source, tests or docs. IsOverview and Disagrees remain, as the card asks.

Tests: assertions were kept when the classify test moved to the new signature, and fixtures only gained the new required argument. No check was weakened. The existing tree render test still asserts the reference and path halves through the real builder.

Record: the listed runs do not include the routes render test that covers the edited follow-route branch (M1). Style and Design notes are M2 and M3.

Screenshots: on the project page, the breadcrumb, header, title, test badge, selected row and project path all agree. Its 204 types against 141 in the tree is explained by the 63 generated-only types that Hide generated drops. On the matrix page, the sidebar shows 7 of 11 projects with 4 hidden, and the matrix bar reports 7 projects and 4 hidden test projects. Titles, placement and copy fit the content on both pages.
