# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 135a7d4404a801f5739c5c846d304f1544fbc82f..19944285f519781f5ae8c3c3369b84ce1044a546
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerDetail.razor:82

Violation. The pane still redraws on every page action for a type or slice when a related-link contributor is registered, so the card's fix (skip rendering the pane when its inputs are unchanged) holds only for panes without related links. Trigger (produced): the Diagrams plugin registers DiagramsRelatedLinkContributor (diagrams-plugin.cs:82); open a slice pane and type in the tree filter. LoadRelatedLinks stores one RelatedLinkGroup per contributor group, even with no links, so the array is not empty. RepoExplorerState.RelatedLinkGroups (repo-explorer-state.cs) has no [CloneShared], and the generated clone rebuilds the ImmutableArray and each group on every action. ImmutableArray equality compares the underlying array reference, so RenderedInputs != Inputs is true after each action. Impact: a slice pane redraws its whole type table on each keystroke. The new test and the recorded timing use a project pane, where RelatedLinkGroupsFor returns the empty array, so they miss it. Evidence: read in the code and in the compiled clone. Targeted command: ilspycmd on obj/Release/net11.0/TimeWarp.DevTools.RepoExplorer.dll, run to see whether the clone shares or rebuilds RelatedLinkGroups; it calls CreateBuilder and clones each item. Fix: mark RelatedLinkGroups [CloneShared]; it is an immutable array of immutable records and handlers only replace it. Update the clone sentence in related-link-group.cs Design to match. Recurrence: a render test with a fake contributor on a slice pane that filters the tree and asserts RepoExplorerDetail.RenderCount is unchanged.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-kind.cs:14

Opportunity. Design comments no longer match the clone. Trigger (produced): this change shares DiagramCatalogResult and CollapsedKinds, but diagram-kind.cs:14-17, a location the card names, still says the state's clone builds each DiagramKind with default arguments and that a constructor rejecting null would throw on every page action. The remaining unshared path, FailedDiagramCatalogResult, is only set when its DiagramCatalog is null, so no DiagramKind is cloned at run time. The Design region of diagrams-state.cs explains [CloneShared] only for RepositoryMap, and the one in repo-explorer-state.cs does not mention it for RepositoryExplorerResult. Impact: a reader keeps a constraint that no longer applies and cannot see why the new members are shared. Fix: correct or delete the DiagramKind sentence, and state in both state files' Design regions that these members are immutable snapshots which handlers replace and never mutate, so the clone shares them. Recurrence: none by tool; this is Design upkeep.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/063-stop-copying-the-map-and-catalog-on-every-action-and-look-up-the-selected-type-once/work.md

Opportunity. The recorded validation does not cover much of what the change rewrote. Trigger (produced): How to validate records only diagrams-sidebar.render.cs and repo-explorer-tree.render.cs. The change also rewrites the related-link request (ShownRelatedLinkRequest), the matrix Detail link (DetailLink), the route pane's input (SelectedRoute), and the pane's redraw rule, which the View source toggle depends on. Impact: a stale pane or a wrong request on those paths would not show in the record. I found no such defect by reading. Fix: run and record repo-explorer-related-links.render.cs, repo-explorer-matrix.render.cs, repo-explorer-routes.render.cs and repo-explorer-generated.render.cs, or a full ./bin/dev test, with the pass counts. Recurrence: record every render suite whose component inputs a change alters.

## Evidence

- repo-explorer-detail.png
- repo-explorer-page.png

## Reviewer summary

I reviewed commit 19944285 for task 063 (round 1, effort 1, general axis). It needs a fix pass on three open findings: M1 (bug), M2 (nit) and M3 (suggestion).

The main change is sound. The three named properties are shared by reference. The page resolves the selection once per map and key. The project pane no longer redraws when the tree is filtered.

M1: the skipped redraw does not work for type and slice panes when the Diagrams plugin is registered, as DiagramsPlugin does. The state clone rebuilds RelatedLinkGroups on every action, so the pane sees changed inputs each time and redraws all its rows. I confirmed this by reading the compiled clone code; I did not run it.
M2: two Design comments no longer describe the clone correctly.
M3: the validation record names 2 render test files and omits the related-links, matrix, routes and generated-source suites, whose code paths this change rewrote.

The implementer's restatement matches the task, so there is no misread to record. Leaving the type table unvirtualized fits the card, which asks for a limit only if a timed keystroke is still slow. Both screenshots look right as product pages.

I ran no build, tests or audit. The one targeted command was ilspycmd on the already built RepoExplorer assembly, to check M1. I changed no product or kitchen files, and work.md has no review disposition yet because findings are open.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
