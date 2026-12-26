# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7d518b4d841c450de30d86ddea18b7d0d7697946..846c5f745a7a02c81c5dc3b9569a202ab19061dd
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 2 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/components/DiagramSourcePane.razor:48

Opportunity, constructed. The diagnostics list prints a bare line number under the displayed file's heading, even for a diagnostic in another file. Trigger (constructed): a reader emits a diagnostic whose RelativePath differs from the entry's; no current reader does, because Muundo's observed-package-reader rewrites those to the solution path with line 0 and puts the real place in the message. Impact: once Muundo drops that workaround, the number reads as a line of the displayed file, although the copied reference is right. Fix: show the relative path beside the line when it differs from the entry's. Recurrence: extend SourcePane_Should_MarkOnlyDiagnosticsForTheDisplayedFile to check the foreign item's text. Wontfix rationale: constructed trigger, and the card limits the change to line highlighting; settle it before Muundo drops the workaround.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: kanban/in-progress/060-highlight-the-right-participant-box-and-the-right-source-line/evidence/readme.md:1

Opportunity. The evidence note asks the reader to look at the model line in diagram-source-pane.png, but the shot shows source lines 1 to 10 and the model is at line 14. The sample also has no diagnostics, so the changed marking is not visible. Impact: the screenshot does not demonstrate RR-diagrams-10. Fix: scroll the pane to the model line, or use an entry with a diagnostic. Recurrence: none needed beyond the render test. Wontfix rationale: SourcePane_Should_MarkOnlyDiagnosticsForTheDisplayedFile checks the behavior directly, so a new screenshot is not worth a fix pass.

## Evidence

- diagram-source-pane.png
- diagrams-viewport.png

## Reviewer summary

Round 1 review of task 060 at 846c5f7. Both fixes are correct and match the task. The viewport now marks every .pele-node whose data-id equals the selected name and uses the old loose rule only when there is none. I checked this against the timewarp-pele renderer source: header and footer participant boxes are pele-node groups with the bare participant id, while lifelines, activations and edge labels are not pele-node. The source pane marks only lines from diagnostics whose RelativePath equals the entry's, and the catalog builder and the Ramani and Muundo readers use the same path form. The two new tests would fail on the old code. I did not run any build, test or audit; I relied on the recorded results (build clean, render 14/14, browser 6/6, audit 48 checks with zero failures). I opened both screenshots. Two nits are recorded as wontfix, so the disposition is accepted-exceptions, and it is written in work.md under Results. Follow-up: before Muundo drops its workaround for diagnostics in other files, the diagnostics list should show the file name for those entries.
