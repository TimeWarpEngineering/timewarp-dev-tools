# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7d518b4d841c450de30d86ddea18b7d0d7697946..846c5f745a7a02c81c5dc3b9569a202ab19061dd
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-dev-tools-diagrams/components/DiagramSourcePane.razor:48

Opportunity, constructed. The diagnostics list prints a bare line number under the displayed file's heading, even for a diagnostic in another file. Trigger (constructed): a reader emits a diagnostic whose RelativePath differs from the entry's; no current reader does, because Muundo's observed-package-reader rewrites those to the solution path with line 0 and puts the real place in the message. Impact: once Muundo drops that workaround, the number reads as a line of the displayed file, although the copied reference is right. Fix: show the relative path beside the line when it differs from the entry's. Recurrence: extend SourcePane_Should_MarkOnlyDiagnosticsForTheDisplayedFile to check the foreign item's text. Wontfix rationale: constructed trigger, and the card limits the change to line highlighting; settle it before Muundo drops the workaround.

### M2 — Severity: nit — Status: wontfix

- Location: kanban/in-progress/060-highlight-the-right-participant-box-and-the-right-source-line/evidence/readme.md:1

Opportunity. The evidence note asks the reader to look at the model line in diagram-source-pane.png, but the shot shows source lines 1 to 10 and the model is at line 14. The sample also has no diagnostics, so the changed marking is not visible. Impact: the screenshot does not demonstrate RR-diagrams-10. Fix: scroll the pane to the model line, or use an entry with a diagnostic. Recurrence: none needed beyond the render test. Wontfix rationale: SourcePane_Should_MarkOnlyDiagnosticsForTheDisplayedFile checks the behavior directly, so a new screenshot is not worth a fix pass.

## Reviewer notes

Reviewed the full product and test diff, the surrounding viewport script and CSS, the source pane, the diagnostic path producers in this repo, and the real consumers and producers in timewarp-pele, timewarp-ramani and timewarp-muundo (their local master checkouts, read only).

RR-diagrams-06: correct. Pele draws the lifeline, activation and destroy marks with the same data-id as the participant but without pele-node, and draws header and footer boxes as pele-node, so the exact-node pass picks only the boxes. Clearing data-selected before each pass still removes every earlier mark. The view pans to the first match only, which is reasonable for two boxes. Drawings with no exact node, such as package groups and use-case boundaries drawn as clusters, keep the previous behavior.

RR-diagrams-10: correct. Entry and diagnostic paths both come from DiagramReferences.RelativePath, so ordinal equality holds. All diagnostics remain listed.

Tests: the browser test puts a loose label match and a lifeline before two boxes and expects exactly two marks, which the old code fails. The render test uses two files and expects one marked line, which the old code also fails. No check was weakened. The Design comments were updated with the behavior.

Record: Results and How to validate cover the change, and they disclose that the sequence drawing was injected into the test host. The goal restatement matches the task, so there is no misread.

Screenshots: in diagrams-viewport.png both Lock boxes are outlined, and the Request Lock label and the lifeline are plain. The door-parts class-model title over a sequence drawing comes from the injected fixture, not the product. In diagram-source-pane.png the title, selected list item, element bar and source heading agree with the drawing, and Lock is outlined; the model line is out of view (M2).

Conclusion: approve with two wontfix nits.
