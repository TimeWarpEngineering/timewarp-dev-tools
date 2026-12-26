# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 0999e3ca29486f0b7e2e7037055d82b0ca478b67..a20d7627ff12d91d1ab3c7de0c28ba0799522c07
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
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-state/inspector-log.cs:31

Opportunity. The Design region was not reconciled with the change. Trigger (produced): anyone reading the region after this commit. Line 8 lists Add, SetPaused and Clear as the members that raise Changed, and line 31 says Clear drops visible spans and the pause buffer. RecordOversizedBatch now raises Changed too, even while paused, and Clear also resets the refused count and raises Changed when only that count was non-zero. Impact: Design regions are the intent source for this code, and this one now describes the old behavior. Fix: in the inspector-log.cs Design region, say that RecordOversizedBatch counts span posts refused with 413, raises Changed even when paused because it adds no row, and that Clear resets the count. Add a clause to the span-ingest-endpoint.cs Design region that a 413 is recorded on InspectorLog. Recurrence: judgment only; the tw-agent-context-regions rule already covers it.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-state/components/inspector/InspectorToolbar.razor:33

Opportunity. The refusal notice is hard to read as a warning. Trigger (produced): evidence/inspector.png, after two refused posts. The notice reuses the muted monospace count class and sits directly before the unlabeled action count, so the toolbar reads as one string: '2 batches refused (over 1 MiB) 0'. It never says what the refusal means, while the list below says 'No actions yet. Dispatch an action in the inspected app.' Impact: a developer can miss that actions were lost, which is the gap this card is meant to show. Fix: give the notice its own class with a color that stands out and passes contrast in both themes (for example --twe-status-error; --twe-warning is about 3.19 to 1 on white, per RR-state-13), separate it from the action count, and state the consequence, for example '2 span batches refused (over 1 MiB), actions missing'. Update the text assertion in tests/timewarp-dev-tools-tests/state-plugin.render.cs and retake evidence/inspector.png. Recurrence: the render test pins the copy.

## Evidence

- evidence/inspector.png

## Reviewer summary

Round 1 review of task 048 at a20d762. The change does what the card asks in this repository: a span post refused with 413 is counted in InspectorLog, open inspectors refresh, the toolbar shows the count, and Clear resets it. I found no behavior bugs. Two suggestions are open. M1: the InspectorLog Design region still describes the behavior before this change. M2: the toolbar notice looks like part of the bare action count beside it and does not say that actions are missing. The implementer's restatement matches the task, so no misread was recorded. I ran no build, tests or audit; I read the recorded results (build clean, span ingest 13/13, state plugin render 4/4, audit 0 failures), and they cover the change. One thing stays unknown: whether an org app really sends batches over 1 MiB. The implementer found that 64 full WASM snapshots can reach the limit but had no runtime traffic to check. If the new count ever shows up in real use, splitting batches in the timewarp-state export package needs its own task there. I added a short review note to work.md.

## Reviewer detail

fix pass needed for open findings M1, M2
