# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 135a7d4404a801f5739c5c846d304f1544fbc82f..19944285f519781f5ae8c3c3369b84ce1044a546
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerDetail.razor:82

Violation. The pane still redraws on every page action for a type or slice when a related-link contributor is registered, so the card's fix (skip rendering the pane when its inputs are unchanged) holds only for panes without related links. Trigger (produced): the Diagrams plugin registers DiagramsRelatedLinkContributor (diagrams-plugin.cs:82); open a slice pane and type in the tree filter. LoadRelatedLinks stores one RelatedLinkGroup per contributor group, even with no links, so the array is not empty. RepoExplorerState.RelatedLinkGroups (repo-explorer-state.cs) has no [CloneShared], and the generated clone rebuilds the ImmutableArray and each group on every action. ImmutableArray equality compares the underlying array reference, so RenderedInputs != Inputs is true after each action. Impact: a slice pane redraws its whole type table on each keystroke. The new test and the recorded timing use a project pane, where RelatedLinkGroupsFor returns the empty array, so they miss it. Evidence: read in the code and in the compiled clone. Targeted command: ilspycmd on obj/Release/net11.0/TimeWarp.DevTools.RepoExplorer.dll, run to see whether the clone shares or rebuilds RelatedLinkGroups; it calls CreateBuilder and clones each item. Fix: mark RelatedLinkGroups [CloneShared]; it is an immutable array of immutable records and handlers only replace it. Update the clone sentence in related-link-group.cs Design to match. Recurrence: a render test with a fake contributor on a slice pane that filters the tree and asserts RepoExplorerDetail.RenderCount is unchanged.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-kind.cs:14

Opportunity. Design comments no longer match the clone. Trigger (produced): this change shares DiagramCatalogResult and CollapsedKinds, but diagram-kind.cs:14-17, a location the card names, still says the state's clone builds each DiagramKind with default arguments and that a constructor rejecting null would throw on every page action. The remaining unshared path, FailedDiagramCatalogResult, is only set when its DiagramCatalog is null, so no DiagramKind is cloned at run time. The Design region of diagrams-state.cs explains [CloneShared] only for RepositoryMap, and the one in repo-explorer-state.cs does not mention it for RepositoryExplorerResult. Impact: a reader keeps a constraint that no longer applies and cannot see why the new members are shared. Fix: correct or delete the DiagramKind sentence, and state in both state files' Design regions that these members are immutable snapshots which handlers replace and never mutate, so the clone shares them. Recurrence: none by tool; this is Design upkeep.

### M3 — Severity: suggestion — Status: open

- Location: kanban/in-progress/063-stop-copying-the-map-and-catalog-on-every-action-and-look-up-the-selected-type-once/work.md

Opportunity. The recorded validation does not cover much of what the change rewrote. Trigger (produced): How to validate records only diagrams-sidebar.render.cs and repo-explorer-tree.render.cs. The change also rewrites the related-link request (ShownRelatedLinkRequest), the matrix Detail link (DetailLink), the route pane's input (SelectedRoute), and the pane's redraw rule, which the View source toggle depends on. Impact: a stale pane or a wrong request on those paths would not show in the record. I found no such defect by reading. Fix: run and record repo-explorer-related-links.render.cs, repo-explorer-matrix.render.cs, repo-explorer-routes.render.cs and repo-explorer-generated.render.cs, or a full ./bin/dev test, with the pass counts. Recurrence: record every render suite whose component inputs a change alters.

## Reviewer notes

I read the full product diff, both state classes, the page and detail components, node lookup, the follow-route, select-node, refresh and related-link handlers, the TimeWarp.State cloning documentation, the compiled clone code, the related-links render tests, and the kitchen record.

What holds: DiagramCatalogResult, CollapsedKinds and RepositoryExplorerResult are immutable snapshots that handlers replace, so sharing them is safe. ResolveSelection is keyed on map identity and selection key, so a reload that reuses a key resolves again. Clearing the key while a RouteMessage is set matches the old behavior for the tree, the pane and the related links. The Detail link reads the selection only when the matrix is shown, and FollowRoute never sets a message together with the matrix. The first render and prerender are not blocked by ShouldRender. The project pane skips redraws on filtering, and the new test checks that.

What does not hold: RelatedLinkGroups is one of the pane's compared inputs but is rebuilt by the state clone on each action, so type and slice panes with a contributor registered still redraw every time (M1). Two Design comments are out of date (M2). The recorded test runs leave out suites for paths this change rewrote (M3).

Leaving the table unvirtualized follows the card, which asks for a limit only if a timed keystroke stays slow; the record gives 13 to 33 ms with 177 rows and says larger repositories were not timed.

Screenshots: the project page shows the filtered tree beside the full project pane, with the title, breadcrumbs, 177-type count and slice totals (69 + 108) in agreement. The NodePath page shows matching breadcrumbs, summary line, facts and selected tree row. Placement and copy read correctly on both.
