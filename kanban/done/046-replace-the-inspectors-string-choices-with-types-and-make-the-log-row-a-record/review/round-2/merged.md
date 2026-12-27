# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 33a92613cd171e7a8ac57aec1389f0686c7cbdf9..c133da157199fc63d3baf230f300e4063a34de45
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-state/features/inspector/store-choice.cs:12

Opportunity. StoreChoice wrapped the old null, empty string and id encoding, and its consumers kept branching on it. Fixed: StoreChoice now holds a private three-value kind, and PinnedStoreId is gone. InspectorView.Create, InspectorLog.ReadForRender, StoreSelection.Effective and InspectorViewHelper.StoreSelectValue all take StoreChoice. ToOption is the only encoder and sits beside FromOption. The picker and the fold share StoreSelection.ListedPin. No use of PinnedStoreId or IsListed remains in source or tests, and a new test round-trips all three choices.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-state/features/inspector/inspector-state.cs:19

Opportunity. A Design region described the old null and empty pin, and the reason the picker markers are safe had been dropped. Fixed: inspector-state.cs now describes SelectedStoreChoice as follow, untagged or a named store. The sentence that store ids are Guids, so neither marker collides with a real id, is now in the store-choice.cs Design region. The store-selection.cs notes were updated to match.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs:214

Opportunity. The render tag mapping had lost test coverage when the parse moved to ingest. Fixed: four ingest tests now post a span and check the stored RenderKind. PRERENDER gives Prerender, interactive gives Interactive, and both an unrecognized tag and a missing tag give Unknown.

## Evidence

- action-detail.png
- inspector.png
- tab-strip.png

## Reviewer summary

Round 2 review of task 046 at c133da15: clean. All three round 1 findings (M1, M2, M3) are fixed, and I found no new ones.

I reviewed the change since round 1, including the merge of origin/master at 2a2b9e858. The conflict in TabStrip.razor was resolved correctly: it keeps the enum comparison and writes explicit "true" and "false" values for aria-selected.

I ran no build, tests or audit. The recorded Results cover the build on the merged tree, the affected test files, a Playwright smoke run and the audit.

Two things to know, neither a finding:
- The record says inspector-view.create.cs passed "on the initial pass", so it was not rerun after the fix. The only later change to that code passes StoreChoice through one call, which the rerun render tests also exercise. CI should confirm it.
- No pull request exists yet, so there is no CI result.

I added the review disposition (clean) to Results in work.md and left it unstaged for the host. The implementer's restatement matches the task, so there is no misread to record.
