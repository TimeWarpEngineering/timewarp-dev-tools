# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 41787cfbc3e27ad7532ecd960fda0380bb79dc4a..33a92613cd171e7a8ac57aec1389f0686c7cbdf9
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-state/features/inspector/store-choice.cs:16

Opportunity. StoreChoice wraps the old encoding instead of replacing it. RR-state-12 objected that three shapes (follow, untagged, one store) are carried by null, an empty string and an id. PinnedStoreId still exposes exactly that, and every consumer unwraps it at once: inspector-view.cs:50, InspectorLog.ReadForRender (inspector-log.cs:143), StoreSelection.Effective (store-selection.cs:51) and InspectorViewHelper.StoreSelectValue (inspector-view-helper.cs:45) all take string? and branch on null or Length == 0. The picker codec is also split: FromOption decodes on StoreChoice, while the untagged encoding is written twice in InspectorViewHelper (lines 52 and 58). Trigger (produced): any change to the store choice or its option values. Impact: the compiler does not point at the places to change, which is the impact the task set out to remove. Fix: pass StoreChoice through ReadForRender, StoreSelection.Effective and StoreSelectValue, and put one ToOption encoder beside FromOption, used by both StoreSelectValue and StoreOptionValue. Recurrence: the type itself, once no signature takes the nullable string pin.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-dev-tools-state/features/inspector/inspector-state.cs:20

Opportunity. Design regions no longer match the code. inspector-state.cs:20-21 still says 'Pinned store id for the State panel. Null follows the default store... Empty pins the untagged bucket', but the property is now a StoreChoice struct that is never null or empty. The change also deleted the invariant that makes the markers safe ('Store ids are Guids, so neither marker collides with a real id') from inspector-state.select-store-option.cs and did not carry it to store-choice.cs, where FollowValue, UntaggedValue and FromOption now live. Trigger (produced): the next reader or agent that relies on these regions as intent. Impact: wrong stated intent, and a lost reason for the marker format. Fix: describe SelectedStoreChoice as a StoreChoice in inspector-state.cs, and move the Guid and marker sentence into the store-choice.cs Design region. Recurrence: none proposed.

### M3 — Severity: suggestion — Status: open

- Location: tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs:208

Opportunity. Coverage of the render tag mapping shrank when the parse moved. store-badge.label.cs used to assert that the raw tag 'other' is treated as unknown and that 'interactive' gives the live description. Those now take enum values, so they no longer exercise the parse. The only ingest test that sets the tag sends 'PRERENDER'. Trigger (produced): a later edit to ParseRender (span-ingest-endpoint.cs:144) that mishandles the interactive tag or an unrecognized one. Impact: every live store would lose its live badge, or an unrecognized tag would be misclassified, with all tests green. Fix: add ingest cases for the interactive tag giving RenderKind.Interactive, and for an unrecognized and a missing tag giving RenderKind.Unknown. Recurrence: those tests.

## Reviewer notes

Reviewed the full source and test diff against the task, the Goal restatement and the original RR-state-12 finding, plus the call sites of every changed member. Correctness holds. The record update sets Sequence and PreviousFoldedState and keeps the other fields. I found no code that compares ActionLogEntry by equality, so the move to value equality has no effect in this repo. Default selection, store eviction order and badge text behave as before for prerender, interactive and missing tags. One visible difference: ActionDetail now hides the Render row for an unrecognized tag, but the raw tag still appears in the attribute list below it, so this is acceptable. The tab handlers still ignore undefined values, and a new test covers that. Old constants, BadgeKind, KindOf and WithSequence have no remaining uses in the plugin. The restatement matches the task, so no misread was recorded. The recorded Results cover the build, the eight affected test files, a smoke run and the audit; I did not rerun any of them. Screenshots: the State page highlights State in the navigation, the log shows distinct pre and live badges, the picker value matches the live badge and selected row, and 'State after action' shows count 1. The Action tab is titled with the selected action, Increment, and shows Render as interactive, matching the raw tag below it. Placement and copy read correctly on both. The remaining issues are the leaky StoreChoice encoding (M1), stale or dropped Design text (M2) and thinner render tag coverage (M3).
