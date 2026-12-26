# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: eda9450f55458af6c8da85bc764cce84bca3e83c..f8159139c06bd9c3197bf45fc0c18d9d4ef31722
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.refresh-catalog.cs:38

Violation. An idle Diagrams tab on a deep link shows a not-found note when another tab opens a different repository. Trigger (produced): click any diagram in tab B, which puts {kind}/{diagram} in its URL, then open another repository in tab A. RefreshCatalog calls Adopt while RouteSubPath still holds the old link, so ApplyRoute matches it against the new catalog, DiagramRoute.Match returns NotFound, SelectedId becomes null and the diagram column reads 'The diagram … was not found in this repository.' DiagramsPage.RefreshCatalogAsync (DiagramsPage.razor:116) never navigates to BasePath either. Impact: this breaks the task's 'after a success, idle tabs show the new repository' and the page's Design rule that another repository goes back to /diagrams. A local open clears the route and selection and navigates, and the Explorer page does so through SettleRepositoryAsync. DiagramsPage.ReloadAsync has the same gap when Reload brings a repository other than the one on screen, which is now a normal step after the out-of-date message. Fix: when the adopted catalog's root differs from the last drawn root, clear RouteSubPath, SelectedId, RouteMessage and SelectedElement before Adopt, and have the page navigate to BasePath when SubPath is not empty. Keep the route for a live edit or a reload of the same root. Recurrence: extend the idle-page render test with a tab on a non-default diagram link; expect the bare URL and the new default diagram, as OpenFromANonDefaultSelection_Should_ShowTheBareUrlAndTheDefaultDiagram does for a local open.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor:249

Violation. Reload loses the deep link when the tab has not mapped a repository yet. Trigger (produced): cold-load a Repo Explorer link such as /repo-explorer/matrix while the configured repository fails to load, repair the repository, then click Reload. LastMappedRoot is null, RepositoryRoots.AreEqual(null, root) is false, so SettleRepositoryAsync treats the first map as a changed repository and navigates to the overview. Before this change ReloadAsync called FollowRouteAsync and kept the URL, and the page's Design region still says Reload follows the URL again on the new map. The same path runs when another tab's load gives a failed deep-linked tab its first map. Fix: do not count a first map as a changed root. For Reload and for the LoadCompleted refresh, follow the route when previousRoot is null; a local Open can keep going to the overview. Recurrence: a render test with a deep link, a failed first load and a successful Reload that expects the same URL and node.

### M3 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-diagrams/components/pages/DiagramsPage.razor:250

Opportunity. The out-of-date message does not say which repository failed, and it reads as if the one on screen did. Trigger (produced): open a missing path in another tab. diagrams-page.png shows the path of many-repository, then 'This view is out of date. The repository failed to load in another tab. Reload to retry.' many-repository loaded fine; a different path failed, and Reload goes to that path and replaces the view with its error. Impact: a person who clicks Reload to refresh the repository on screen loses it without warning. The same copy is at RepoExplorerPage.razor:419 and in repo-explorer-page.png. Fix: keep the failed result's RepositoryRoot in state in place of the OutOfDate bool (null means up to date) and name it, for example 'Another tab tried to open {path} and it failed to load. This view shows the last repository that loaded. Reload tries {path} again.' Recurrence: assert the failed path in the message in both idle-page tests.

### M4 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-repo-explorer/features/explorer/repo-explorer-state.refresh-repository.cs:29

Opportunity. A tab that shows a failed load never lists a replaced load that finishes later. Trigger (produced): tab A opens a slow repository X, tab B opens a missing path, and X finishes afterwards. LatestAsync now returns the failure to tab A at once, so A copies RecentRepositories before X is in the list. When X finishes, LoadCompleted fires, but RefreshRepository sees no newer generation and changes nothing. With no map on screen the chooser is in place and there is no Change repository button, so SetChooserOpen cannot refresh the list either. Impact: the host's list has X, but the tab that asked for it does not show it until another load is adopted. Before this change the tab waited for X, so X was listed. Fix: in RefreshRepository, set RecentRepositories from the RepositoryExplorer on every completion, before the generation check. Recurrence: a render test that finishes a replaced load after a failed one and expects its root under Recent.

### M5 — Severity: suggestion — Status: open

- Location: tests/timewarp-dev-tools-tests/repo-explorer-progress.render.cs:64

Opportunity. RR-explorer-ui-06 has no automated test, and the recorded results do not cover all of the change. The new Explorer test checks the root, the summary and the message, but nothing checks that the filter, the open nodes and the route survive a local failed open followed by reopening the same repository; work.md records only a manual Playwright check of the URL and filter. The record also omits existing tests over the changed code: diagram-catalog.reread.cs (live reload through DiagramWorkspace and RefreshCatalog), diagrams-deep-links.render.cs (routes across Adopt), and repo-explorer-recent.render.cs (a failed load and the recent list). diagrams-sidebar.render.cs is recorded only from before the merge. Impact: a later edit to Adopt or SettleRepositoryAsync can bring the reported bug back unnoticed. Fix: add a render test that sets a filter, opens a node and a deep link, opens a missing path, reopens the first repository, and expects all three kept. Run it with the four files named here and record the results under How to validate. Recurrence: that test.

## Reviewer notes

Scope: the product and test diff from origin/master to f815913, plus the code it reaches: both pages, both states and their open, reload, load and refresh handlers, DiagramRoute, FollowRoute, RepositoryRoots and the related-link contributor. I checked it against the task card and the goal restatement, which agree, so there is no misread.

RR-explorer-core-05 holds. Each start completes a replacement signal under the lock, and LatestAsync rechecks that signal under the same lock before it returns, so a waiter moves to the newer load and does not return a replaced one. The old load is not cancelled and still records its root; ReplacedLoad_Should_BeListedBehindTheLaterChoice now also asserts that the waiter moves on first. M4 covers a tab that does not show that late entry.

RR-diagrams-03 holds for the simple case. Every load raises an event, handlers read the current snapshot on the circuit, generations stop stale events, and a failure keeps the view and marks it. The related-link contributor fires only for the current snapshot. It fails for a Diagrams tab on a deep link (M1).

RR-explorer-ui-06 is fixed for a repository the tab has already mapped, because LastMappedRoot survives a failure. The first map after a failed cold load is treated as a changed root, which drops the deep link on Reload (M2). The behavior has no automated test (M5).

Screenshots: on both pages the title, the retained content and the message placement above the content are right, and the Live badge is correctly gone from Diagrams. The message wording is not clear about which repository failed (M3).

Residual risk, not filed: a page ignores completion events while its own load is running. A load in another tab that starts and finishes between that load's LatestAsync returning and the result being adopted is missed until the next event. The window is very short, and dispatching the refresh action after each local load would close it.

No build, test, audit, hook or targeted command was run.
