# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 0999e3ca29486f0b7e2e7037055d82b0ca478b67..a20d7627ff12d91d1ab3c7de0c28ba0799522c07
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-state/inspector-log.cs:31

Opportunity. The Design region was not reconciled with the change. Trigger (produced): anyone reading the region after this commit. Line 8 lists Add, SetPaused and Clear as the members that raise Changed, and line 31 says Clear drops visible spans and the pause buffer. RecordOversizedBatch now raises Changed too, even while paused, and Clear also resets the refused count and raises Changed when only that count was non-zero. Impact: Design regions are the intent source for this code, and this one now describes the old behavior. Fix: in the inspector-log.cs Design region, say that RecordOversizedBatch counts span posts refused with 413, raises Changed even when paused because it adds no row, and that Clear resets the count. Add a clause to the span-ingest-endpoint.cs Design region that a 413 is recorded on InspectorLog. Recurrence: judgment only; the tw-agent-context-regions rule already covers it.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-state/components/inspector/InspectorToolbar.razor:33

Opportunity. The refusal notice is hard to read as a warning. Trigger (produced): evidence/inspector.png, after two refused posts. The notice reuses the muted monospace count class and sits directly before the unlabeled action count, so the toolbar reads as one string: '2 batches refused (over 1 MiB) 0'. It never says what the refusal means, while the list below says 'No actions yet. Dispatch an action in the inspected app.' Impact: a developer can miss that actions were lost, which is the gap this card is meant to show. Fix: give the notice its own class with a color that stands out and passes contrast in both themes (for example --twe-status-error; --twe-warning is about 3.19 to 1 on white, per RR-state-13), separate it from the action count, and state the consequence, for example '2 span batches refused (over 1 MiB), actions missing'. Update the text assertion in tests/timewarp-dev-tools-tests/state-plugin.render.cs and retake evidence/inspector.png. Recurrence: the render test pins the copy.

## Reviewer notes

Reviewed the full source and test diff from 0999e3c to a20d762, plus IngestRequest, InspectorView, the ClearLog and NoteDataChanged actions, the toolbar CSS and tokens, the RR-state-10 record in task 036, the recorded results, and the screenshot. Correctness: all three 413 paths in IngestRequest (declared length, chunked body, Kestrel rejection) return a status-code result that the endpoint matches, so each refused span post is counted once; 415 and 400 responses are not counted. The count is read and written under the log's lock, and Changed is raised outside it, as Add does. Clear raises Changed when only the refused count is non-zero, so other open tabs also drop the notice. Manifest posts are not counted, which fits the card. Tests cover the declared and chunked 413 paths, the 415 case, the rendered plural text, the Changed notifications, and the reset. The singular text and the live circuit update have no automated test; the implementer records checking the live update by hand. No check was weakened. The restatement matches the task. Whether any org app sends an oversized batch was checked in source only and is honestly recorded as unproven, so leaving the exporter alone is acceptable. Page review: the notice appears in the toolbar where the card asks, but its styling, its position beside the bare action count, and its copy undersell a data loss (M2). The Design region is out of date (M1). No targeted command was needed.
