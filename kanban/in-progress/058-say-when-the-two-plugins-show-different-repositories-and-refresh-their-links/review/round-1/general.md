# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e4a2008bca1fa092b5d04f807e220fe233e0ea46..4b7e070aa1a93ef6ef6d3cfb56dd7c2e44a5d2a7
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-dev-tools-diagrams/components/pages/DiagramsPage.razor:499

Violation. The mismatch notice and the type links use different sources, so the page can contradict itself. The notice (line 309) reads the live Explorer.RepositoryRoot, which RepositoryExplorer.OpenAsync changes before its load starts. The links (line 499) only compare the cached DiagramsState.RepositoryMap with the catalog, and that map is cleared only on LoadCompleted. Trigger (produced): both plugins on repository A with an element open in Diagrams; another tab opens B in Repo Explorer; before B finishes loading, any interaction re-renders Diagrams (Show source, a filter key). Impact: the page says to open the same repository to see links while still showing Open in Repo Explorer, and that link leads to a Repo Explorer that is now loading B. The window is the length of the load, which the RepositoryExplorer Design region puts at most of a minute for a design-time build. Found by reading the code, not reproduced. Fix: compute one roots-differ value per render and use it for both the notice and linkRepositoryMap, so no link is offered while the roots differ. Recurrence: a render test with a loader held open that opens another root, re-renders the page, and expects the notice and no link.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.load-type-map.cs:6

Opportunity. Design regions in the changed files describe the old behavior or omit the new one. Trigger (produced): this file still says the page dispatches LoadTypeMap once it is interactive, and does not mention the root comparison before the load or the second comparison after the await. DiagramsPage.razor:35-37 says the same, and does not mention the RepositoryExplorer.LoadCompleted subscription, CheckedCatalogRoot or the mismatch notice. The RepoExplorerPage.razor design comment does not mention its notice or IRelatedLinkContributor.RepositoryRoot. Impact: Design regions are the intent source for later changes, and these now point to a single load per page. Fix: update the three regions to say when the map is requested again (the catalog root changes, or a Repo Explorer load completes), that differing roots clear the map without starting a load, and what each notice compares. Recurrence: none automated; this needs reviewer judgment.

### M3 — Severity: nit — Status: open

- Location: documentation/writing-a-plugin.md:142

Opportunity, documentation drift. IRelatedLinkContributor gained an optional RepositoryRoot member that drives the Repo Explorer mismatch notice, but the plugin author guide's list for that interface does not mention it. The only RepositoryRoot in the guide is the one on RelatedLinkRequest. Trigger (produced): an author follows the guide to write a contributor tied to one repository. Impact: the member defaults to null, so their links disappear without a message when the roots differ, which is the problem this card fixes for Diagrams. Fix: add a bullet saying to return the contributor's full repository root so the Repo Explorer can name it when it differs, to leave it null when the contributor works across repositories, and that reading it must not start a load. Recurrence: none automated.

## Reviewer notes

Reviewed the full product diff against the card and the goal restatement, plus the code it reaches: RepositoryExplorer, DiagramWorkspace, the Diagrams and Repo Explorer state actions, DiagramTypeLink, and the plugin docs. The separate choices are kept. RepositoryRoots.Resolve normalizes a requested root the same way both loaders do. LoadTypeMap clears the map without starting a load when the roots differ, and compares again after its await, so a replaced load cannot write a stale map. Load completion on either side triggers another check, and the refresh does not loop because LoadTypeMap reuses the current load. Subscriptions are removed on dispose. The new tests cover a mismatch with no load, recovery, and a return to mismatch in Diagrams, and link removal and restoration in an open Repo Explorer type pane; no existing assertion was loosened. The recorded results cover the change, and no gate was run in this review. Three findings are open: the notice and the link can disagree while a Repo Explorer load is running (M1), stale Design regions (M2), and an undocumented contract member (M3). Screenshots: on the Diagrams page the notice sits under the title and above the repository chooser, names the other path, and the Lock element bar shows no Repo Explorer link. On the Repo Explorer page the notice sits under the bar and above the tree and overview, and names the Diagrams path. Titles match the content, and the copy is short and says what to do.
