# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b02d6ea9d1c3f88ea96e960da3b483492d832ec0..a1e308c1d5e198b153fd44465e82a5c045834d15
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-state/inspector-log.cs:132

Opportunity (deletion). InspectorView.DiffFor now reads ActionLogEntry.PreviousFoldedState, so TryGetPreviousSnapshot has no caller in source/. Only inspector-log.entries.cs calls it (lines 81, 84, 86, 175, 294), and no other org repo's master checkout references it. The change also added a branch (lines 144-147) that searches the visible rows when the asked state differs from the row's own state, plus a test for it at lines 84-85. Trigger (produced by a full log, but reachable only from tests today): ask about another state whose only snapshot row was trimmed. The method returns false, which is the RR-state-05 defect again. Impact: a public method with two different answers for trimmed history, kept only for tests. Task 043 removed test-only log members for the same reason, and this card says the diff needs no search. Fix: delete TryGetPreviousSnapshot and the Design line 'A caller can ask about another state at this sequence. Only the row's own diff is cached.' Make ActionLogEntry.PreviousFoldedState public, because the tests have no InternalsVisibleTo, and assert on that property from Snapshot(). Drop the OtherState assertion. Recurrence: with one stored value per row there is no second lookup to disagree with it.

### M2 — Severity: suggestion — Status: open


Opportunity. The '### How to validate' record in work.md does not cover the whole change. It lists only inspector-log.entries.cs (14) and inspector-view.create.cs (3). The change also rewrites the pause buffer, Clear and store listing, and it rewires the toolbar's pause and refused-batch values in Inspector.razor. Trigger (produced): a regression in the toolbar, pause, Clear, ingest or store selection would not show in the recorded runs. Impact: the record gives no test evidence for those paths. The smoke covers only the paused toolbar and one diff. Fix: run these files from tests/timewarp-dev-tools-tests and record each result in work.md: inspector.render.cs, inspector-state.actions.cs, inspector-state.loop.cs, span-ingest-endpoint.cs, store-selection.effective.cs and state-plugin.render.cs. A recorded ./bin/dev test run also satisfies this. Recurrence: CI runs the full suite, and the record should name the test files that use the changed type.

## Reviewer notes

Reviewed the full diff against the task and the implementer's restatement, plus the call sites (Inspector.razor, the panels, StoreSelection, the select, pause and clear actions) and the tests. The restatement matches the task.

RR-state-02: FirstSequence is set once per store and is reset only by Clear or eviction, so rows rolling off no longer reorder stores. RR-state-03: the cap equals the 500-row cap. With 501 stores and at most 500 rows, at least one store is always invisible, so the eviction query cannot come up empty. Prerender stores go first, then the oldest. RR-state-04: the first paused write copies the entries and the per-store dictionaries. The visible fold therefore stays still during a pause, and Resume swaps in the fork with the overflowed snapshots. Clear while paused drops both buffers and still raises Changed. RR-state-05: the previous snapshot is taken from the store's record before the new one is noted, so trimming cannot lose it. RR-state-08: ReadForRender returns rows, stores, selection, fold, pause flag and refused count under one lock, and FoldThrough returns nothing for an unknown sequence.

The new tests cover order after rolling, reset on Clear, eviction order, pause overflow and a trimmed predecessor. No assertion was weakened. Two suggestions are open: a lookup method that only tests use (M1) and a thin validation record (M2). The field-by-field row copy and the per-span Changed event are left to tasks 046 and 047.

Screenshot inspector.png: the State navigation item is selected, the paused toolbar offers Resume, and the row count of 3 matches the three rows. The second row is highlighted, and the Diff tab heading Increment matches it, with count going from 0 to 1. The placement and copy fit the content. The Result column is cut off at this width because the log scrolls sideways, and the count has no label. This change did not touch either, so I raised no finding.
