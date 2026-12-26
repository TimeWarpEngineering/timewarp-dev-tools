# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 4b7e070aa1a93ef6ef6d3cfb56dd7c2e44a5d2a7..c50db34487dc2b26484340022fc13f20d55dd2b3
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/components/pages/DiagramsPage.razor:502

Violation. The mismatch notice read the live Repo Explorer root while the type links used only the cached map, so a render during a pending Repo Explorer load could show the notice and a stale Open in Repo Explorer link together. Fixed in f2b4365: rootsDiffer is computed once per render (lines 299-301) and drives both the notice (line 312) and linkRepositoryMap (line 502), which feeds the element link and the source file link. Recurrence: the render test LoadingAnotherExplorerRoot_Should_HideBothLinksOnRender holds the other load open, shows the source pane, and expects the notice and neither link.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.load-type-map.cs:6

Opportunity. Design regions described a single map load per page and omitted the root comparisons and notices. Fixed in f2b4365: the load-type-map, DiagramsPage.razor and RepoExplorerPage.razor comments now say when the map is requested again, that differing roots clear it without a load, that both roots are compared again after the await, and what each notice compares. Checked against the code and they match.

### M3 — Severity: nit — Status: fixed

- Location: documentation/writing-a-plugin.md:143

Opportunity, documentation drift. The plugin author guide did not mention IRelatedLinkContributor.RepositoryRoot. Fixed in f2b4365: a new bullet says to return the full repository path, to leave it null when the contributor works across repositories, and that reading it must never start a load. This matches the interface's Design region.

## Reviewer notes

Reviewed the fix delta f2b4365 (page, two Design comments, plugin guide, render test, evidence, work.md) and the code it reaches: RepositoryExplorer.OpenAsync and LatestAsync, the LoadTypeMap handler, and the Diagrams link contributor. M1, M2 and M3 are fixed. Both Repo Explorer links on the Diagrams page come from linkRepositoryMap, which is null whenever the roots differ, so the notice and a link cannot appear together. When Repo Explorer is not registered, the other root is null and the page behaves as before. The new test asserts that the load is still pending when it checks the page, and it releases the load in a finally block. The test loader change only adds an optional held load, and no existing assertion was loosened. The recorded results cover the fix, and no gate or targeted command was run. The goal restatement matches the card. Screenshots: on the Diagrams page the notice sits under the title and above the repository box, names the Repo Explorer path, and the Lock bar shows no Repo Explorer link. On the Repo Explorer page the notice sits under the toolbar and above the tree and overview, and names the Diagrams path. Titles match the content, and the copy is short and says what to do. No new findings.
