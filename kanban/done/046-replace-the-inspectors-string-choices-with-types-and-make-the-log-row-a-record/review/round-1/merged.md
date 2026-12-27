# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 41787cfbc3e27ad7532ecd960fda0380bb79dc4a..33a92613cd171e7a8ac57aec1389f0686c7cbdf9
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-state/features/inspector/store-choice.cs:16

Opportunity. StoreChoice wraps the old encoding instead of replacing it. RR-state-12 objected that three shapes (follow, untagged, one store) are carried by null, an empty string and an id. PinnedStoreId still exposes exactly that, and every consumer unwraps it at once: inspector-view.cs:50, InspectorLog.ReadForRender (inspector-log.cs:143), StoreSelection.Effective (store-selection.cs:51) and InspectorViewHelper.StoreSelectValue (inspector-view-helper.cs:45) all take string? and branch on null or Length == 0. The picker codec is also split: FromOption decodes on StoreChoice, while the untagged encoding is written twice in InspectorViewHelper (lines 52 and 58). Trigger (produced): any change to the store choice or its option values. Impact: the compiler does not point at the places to change, which is the impact the task set out to remove. Fix: pass StoreChoice through ReadForRender, StoreSelection.Effective and StoreSelectValue, and put one ToOption encoder beside FromOption, used by both StoreSelectValue and StoreOptionValue. Recurrence: the type itself, once no signature takes the nullable string pin.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-state/features/inspector/inspector-state.cs:20

Opportunity. Design regions no longer match the code. inspector-state.cs:20-21 still says 'Pinned store id for the State panel. Null follows the default store... Empty pins the untagged bucket', but the property is now a StoreChoice struct that is never null or empty. The change also deleted the invariant that makes the markers safe ('Store ids are Guids, so neither marker collides with a real id') from inspector-state.select-store-option.cs and did not carry it to store-choice.cs, where FollowValue, UntaggedValue and FromOption now live. Trigger (produced): the next reader or agent that relies on these regions as intent. Impact: wrong stated intent, and a lost reason for the marker format. Fix: describe SelectedStoreChoice as a StoreChoice in inspector-state.cs, and move the Guid and marker sentence into the store-choice.cs Design region. Recurrence: none proposed.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs:208

Opportunity. Coverage of the render tag mapping shrank when the parse moved. store-badge.label.cs used to assert that the raw tag 'other' is treated as unknown and that 'interactive' gives the live description. Those now take enum values, so they no longer exercise the parse. The only ingest test that sets the tag sends 'PRERENDER'. Trigger (produced): a later edit to ParseRender (span-ingest-endpoint.cs:144) that mishandles the interactive tag or an unrecognized one. Impact: every live store would lose its live badge, or an unrecognized tag would be misclassified, with all tests green. Fix: add ingest cases for the interactive tag giving RenderKind.Interactive, and for an unrecognized and a missing tag giving RenderKind.Unknown. Recurrence: those tests.

## Evidence

- action-detail.png
- inspector.png

## Reviewer summary

Round 1 review of task 046 at 33a92613. No bugs found. The two tab sets and the render kind are now enums, the render tag is parsed once in TryMap, and ActionLogEntry is a record, so sequencing keeps every field. Three small findings are open. M1: StoreChoice still exposes the old null / empty string / id encoding, and its consumers keep branching on it. M2: one Design region is out of date and one invariant was dropped. M3: the assertion that an unrecognized render tag counts as unknown was deleted and not replaced, and the interactive mapping has no ingest test. I read the full diff, the call sites, the original RR-state-12 finding and both screenshots. I ran no build, tests or audit. The recorded Results cover the build, the eight affected test files and the audit. The implementer's goal restatement matches the task, so there is no misread to record. I wrote no kitchen files, and there is no disposition yet because findings are open.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
