# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 197750e4e3368fb25490ee5e96e9292332e19b8c..8bfe1574dbcb40b95d779c53dbb41356698939e7
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/features/explorer/repo-explorer-state.follow-route.cs:92

Opportunity. The recorded results did not cover the changed Hide tests branch in route handling. Fixed: `### How to validate` in work.md now records repo-explorer-routes.render.cs passing 7/7 and names TestProjectLink_Should_ShowTestProjectsSoItsRowShows. That test starts with Hide tests on, navigates to a type in a test project, and asserts that Hide tests is cleared and the row is selected.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerDetail.razor:45

Violation of a style rule, cosmetic only. Deleting the TestFrameworks parameter left two blank lines in a row in RepoExplorerDetail.razor, RepoExplorerMatrix.razor and RepoExplorerTree.razor. Fixed in c495a19: one blank line was removed in each file, and a scan of the source and test files this task changed found no double blank lines.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/map/repository-map.cs:8

Opportunity. The Design region of repository-map.cs did not explain why the test-project verdict is on the map. Fixed in c495a19: lines 8-9 say the builder records TestProjectVerdict (task 051) from the same project the scan selected, and that every view reads it from ProjectMap once the workspace is disposed. This matches the code in ScanProjectAsync.

## Reviewer notes

Reviewed the delta 197750e..8bfe157 and rechecked M1, M2 and M3 against the current files. The product delta is three deleted blank lines and two Design comment lines, so there is no behavior change to assess. The new Design text is accurate: ScanProjectAsync classifies the project before it asks for the compilation, and the tree, matrix, detail pane and route handling all read ProjectMap.TestProjectVerdict.

I also reread the map code from the whole task. NodeSummary.Of builds the header from the resolved NodePath, and a text search of source and tests found no remaining use of ReadFrameworks, TestFrameworks, NodeSummary.Find, NodeSummary.PathOf or FocusableCount. The goal restatement matches the task card.

Record: the routes test run is now listed, and the test file holds seven tests, matching the recorded 7/7. The pass results themselves are the implementer's record; I did not rerun them.

Screenshots: on the project page, the breadcrumb, header, title, test badge, selected row and project path all name timewarp-dev-tools-tests. Its 204 types against 141 in the tree matches the 63 generated-only types hidden by Hide generated. On the matrix page, the sidebar shows 7 of 11 projects with 4 hidden, and the matrix bar reports 7 projects and 4 test projects hidden. Titles, placement and copy fit the content on both pages.

Conclusion: no open findings.
