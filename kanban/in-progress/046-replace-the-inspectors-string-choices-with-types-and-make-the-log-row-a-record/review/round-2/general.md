# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 33a92613cd171e7a8ac57aec1389f0686c7cbdf9..c133da157199fc63d3baf230f300e4063a34de45
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-dev-tools-state/features/inspector/store-choice.cs:12

Opportunity. StoreChoice wrapped the old null, empty string and id encoding, and its consumers kept branching on it. Fixed: StoreChoice now holds a private three-value kind, and PinnedStoreId is gone. InspectorView.Create, InspectorLog.ReadForRender, StoreSelection.Effective and InspectorViewHelper.StoreSelectValue all take StoreChoice. ToOption is the only encoder and sits beside FromOption. The picker and the fold share StoreSelection.ListedPin. No use of PinnedStoreId or IsListed remains in source or tests, and a new test round-trips all three choices.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-dev-tools-state/features/inspector/inspector-state.cs:19

Opportunity. A Design region described the old null and empty pin, and the reason the picker markers are safe had been dropped. Fixed: inspector-state.cs now describes SelectedStoreChoice as follow, untagged or a named store. The sentence that store ids are Guids, so neither marker collides with a real id, is now in the store-choice.cs Design region. The store-selection.cs notes were updated to match.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs:214

Opportunity. The render tag mapping had lost test coverage when the parse moved to ingest. Fixed: four ingest tests now post a span and check the stored RenderKind. PRERENDER gives Prerender, interactive gives Interactive, and both an unrecognized tag and a missing tag give Unknown.

## Reviewer notes

Reviewed the source and test changes from the round 1 commit 33a92613 to c133da15, the merge resolution, and the remaining uses of every changed member. M1, M2 and M3 are fixed.

Behavior holds. Follow never matches a listed store, an untagged pin matches only the empty store id, and a pin on a store that is gone falls back to the default in both the picker and the fold. The default struct value is Follow, so an uninitialized choice is safe. The record update still sets Sequence and PreviousFoldedState and keeps the other fields.

The merge keeps master's changes to the Diff message, the out-of-range time handling and the aria-selected values, together with their tests. The converted tests assert the same behavior through StoreChoice, and none were weakened. The Goal restatement matches the task, so no misread was recorded.

Screenshots:
- inspector.png: State is highlighted in the navigation and the tabs, the picker value and live badge match the selected row, and 'State after action' shows count 1.
- action-detail.png: the panel is titled Increment for the selected row, and Render reads interactive, matching the raw tag below it.
- tab-strip.png: Diff is the only highlighted tab, the title is Increment, and the change reads count 0 to 1.

In tab-strip.png the log's Result column is cut off at a 1280 pixel width. The log has a fixed minimum width and scrolls sideways by design, and this task changes no stylesheet, so it is not a finding here.
