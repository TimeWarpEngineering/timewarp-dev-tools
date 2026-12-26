# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 2c8ad72f9879b69d1b9a7b9cb7d0f4718131767a..7909586f0c28ec6a768408284cda23ff649b05f8
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/features/explorer/repo-explorer-state.cs:134

Violation, now fixed. Clicking the tree row that was already selected redrew the detail pane and erased the applied SubPath. SelectTreeNode now returns early when the current match already has the clicked key, so the SubPath survives. RepoExplorerDetail.PaneInputs compares the case type plus the key, message or label instead of the instance, so the follow after a click on a new node no longer forces a second redraw by itself. Recurrence: FoldingSelectedSlice_Should_KeepItsAppliedRouteAndSkipRedrawingDetail opens and closes the selected slice and asserts the SubPath and the render count.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/features/explorer/repo-explorer-state.cs:183

Violation, now fixed. A reload of the same repository briefly showed the overview. Adopt now resolves the current pane against the new map when the root is unchanged, and clears it only for a different repository. SettleRepositoryAsync passes reapply: true, so the URL is still followed once on the new map and its ancestors open. Recurrence: ReloadingRepository_Should_NeverReplaceTypeOrMatrixWithOverview records the pane at each markup update, on a type and on the matrix, for a cross-tab reload and for the Reload button.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerDetail.razor:5

Opportunity, now done. RepoExplorerDetail and the five pane components each have a Purpose note. The plain-text breadcrumb reason is back in RepoExplorerDetail, and the related-links and View source reasons are in RepoExplorerNode, which now owns that markup.

### M4 — Severity: suggestion — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerDetail.razor.css:32

Opportunity, now done. The header, breadcrumb and selection rules are plain isolated selectors again. Rules for one pane moved to the .razor.css of Node, Overview, Route and Unknown, and the .chain container query moved with its rules. Each moved class was checked against the component that uses it. The remaining ::deep rules cover shared classes, links and pane roots.

### M5 — Severity: nit — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/features/explorer/repo-explorer-state.fold-node.cs:2

Opportunity, now done. Purpose names the Left and Right keys and a click on a route area row. Design says folding never selects a node or changes the URL, and explains why project and slice clicks use ToggleNode.

## Reviewer notes

Reviewed the fix delta from 2c8ad72 to 7909586 and the code it reaches: SelectTreeNode, Adopt, FollowRoute, RefreshRepository, the page's follow and settle paths, the detail pane's render check, the split CSS and the two new tests. All five round 1 findings are fixed. The value comparison covers everything the pane draws, because the map, open declaration, base path and related links are still compared separately. Reapplying the URL after a reload runs once and does not loop. It opens ancestors as before, and the refresh event fires only when a load completes. Switching to another repository still clears the pane and returns to the overview. A cold load can still pass through the overview before the first follow; the first follow after a cold load worked this way before this task, so it is not a finding. The new tests assert the behavior round 1 found broken, and no existing assertion was loosened in the delta. The recorded build, nine test files and audit cover the change. In the seven screenshots the titles match their content, the breadcrumbs and tree selection agree with the pane, the matrix keeps the selected handler, the route chain is styled correctly after the CSS move, and the unknown page explains the problem and links back to the overview. They show the light theme at one width only. A read-only merge check against origin/master showed no conflict markers, but the merged code was not built or tested.
