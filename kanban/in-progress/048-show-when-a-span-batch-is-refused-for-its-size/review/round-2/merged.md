# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a20d7627ff12d91d1ab3c7de0c28ba0799522c07..afd9547938c5e718d791155e2741f511f8af7509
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
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-state/inspector-log.cs:31

Opportunity. The Design region was not reconciled with the change: it did not mention RecordOversizedBatch raising Changed while paused, or Clear resetting the refusal count. Fixed in d4874ab: inspector-log.cs lines 31-34 now state both, matching the code, and the span-ingest-endpoint.cs Design region says InspectorLog records each 413 refusal.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-state/components/inspector/InspectorToolbar.razor:32

Opportunity. The refusal notice read as part of the unlabeled action count and did not say that actions were lost. Fixed in d4874ab: the notice has its own refusal class using --twe-status-error, which is defined for both themes, sits on its own full-width row after the count, and reads '2 span batches refused (over 1 MiB). Actions are missing.' The render test pins the new copy and evidence/inspector.png was retaken.

## Evidence

- inspector.png

## Reviewer summary

Round 2 review of task 048 at afd9547, covering the fix pass since round 1. Both earlier suggestions are fixed and I found nothing new, so the disposition is clean. M1: the Design regions now say that a 413 refusal is counted, that it raises Changed even while paused, and that Clear resets the count. M2: the toolbar now shows a separate red row, "2 span batches refused (over 1 MiB). Actions are missing.", below the filter and apart from the action count. The implementer's restatement matches the task, so there is no misread to record. I ran no build, tests or audit. The recorded results cover the fix: build clean, state plugin render 4/4 and audit 0 failures on the fix pass; span ingest 13/13 is from the initial implementation, and only comments changed in that code since. I judged the narrow-width layout from the CSS and dark theme from the color token and the implementer's Playwright note, because the only screenshot is light theme at desktop width. Still unknown: whether any org app really sends batches over 1 MiB. The implementer found it possible with full WASM snapshots but had no runtime traffic to check. If the warning shows up in real use, splitting batches needs its own task in timewarp-state. I updated the review lines in work.md and left them unstaged.
