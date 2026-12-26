# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 19944285f519781f5ae8c3c3369b84ce1044a546..d41393c311291bd6a91a8b06303a8703d7cc7383
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/features/explorer/repo-explorer-state.cs:103

Violation, now fixed. The detail pane redrew on every page action for a type or slice with a related-link contributor registered, because the state clone rebuilt RelatedLinkGroups each time. Fix made: RelatedLinkGroups is [CloneShared]. Sharing is safe because LoadRelatedLinks and the clear paths replace the array whole and its records are immutable. Targeted command: ilspycmd on the already built obj/Release/net11.0/TimeWarp.DevTools.RepoExplorer.dll, run to check that the attribute takes effect on an ImmutableArray property; the clone assigns the source field directly. Recurrence: FilteringTree_Should_SkipRedrawingSlicePaneWithRelatedLinks filters the tree with a fake contributor on a slice pane and asserts that the pane's RenderCount is unchanged.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-kind.cs:14

Opportunity, now fixed. Design comments did not match the clone. The outdated DiagramKind sentence is deleted, and the Design regions of diagrams-state.cs and repo-explorer-state.cs now say that the shared members are immutable snapshots which handlers replace.

### M3 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/063-stop-copying-the-map-and-catalog-on-every-action-and-look-up-the-selected-type-once/work.md

Opportunity, now fixed. The validation record left out suites for paths the change rewrote. It now lists related-links 11/11, matrix 5/5, routes 9/9 and generated 13/13, beside sidebar 7/7 and tree 9/9. Each count matches the number of tests in its file.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-dev-tools-abstractions/related-link.cs:10

Opportunity. The Design region still says RelatedLink has no constructor checks because the generated clone of a state that holds it builds it with default arguments. Trigger (produced): the M1 fix shares RelatedLinkGroups, the only state member that holds RelatedLink, so no current state clones the record. Impact: a reader keeps a constraint that no current state needs. Fix: delete the sentence, or limit it to a state that holds the record without [CloneShared]. Recurrence: none by tool; this is Design upkeep. Wontfix rationale: the sentence is still true of any state without [CloneShared], it has no runtime effect, and it does not justify another fix pass. Correct it when the file is next edited.

## Reviewer notes

I reviewed the delta from 19944285 to d41393c3: the RelatedLinkGroups attribute, the Design comment edits, the new related-links render test and the updated validation record. I also read the related-link handler, the detail pane's redraw rule and the compiled clone.

M1 is fixed. The clone assigns RelatedLinkGroups by reference, so the pane's input comparison holds across a filter action. Handlers only replace the array, and its groups and links are immutable, so sharing is safe. A new answer from a contributor creates a new array, so the pane still redraws when links change. The new test uses a slice pane with two links, waits for the filtered tree and then checks the pane's render count, so it covers the case that failed in round 1.

M2 is fixed: the comments in the named files match the code. The same outdated clone explanation remains in related-link.cs, which I recorded once as M4 and marked wontfix.

M3 is fixed: the record covers all six affected render suites, and the counts match the test files.

The restatement in work.md matches the task. Leaving the type table unvirtualized still fits the card, which asks for a limit only if a timed keystroke stays slow.

Screenshots: the project page shows the filtered tree beside the full project pane, and the title, breadcrumbs, 177-type count and slice totals (69 + 108) agree. The NodePath page shows matching breadcrumbs, summary line, facts and selected tree row. Placement and copy read correctly on both. The images predate the fix pass, which changed no markup.
