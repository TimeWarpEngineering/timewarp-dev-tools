# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f0e142fe0e57286174482b7db010d00ca755bd31..1cd46d0fb396e56be6276ce63b31697c45c50127
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-dev-tools-state/components/inspector/InspectorToolbar.razor:20

Opportunity. No committed test fails if one of the four filter boxes goes back to value plus @oninput. Trigger: a later edit restores the old pair. The render tests send one complete value per input event, so they pass with either form. repo-explorer-large-tree.browser.cs types Type39 into the tree filter but only waits for the Clear button. No committed test types in the inspector filter. Impact: the lost-letters bug could return unnoticed. Fix: a Roslyn analyzer or audit check that flags value plus @oninput on the same input, which also covers future inputs. Recurrence: that same check. Wontfix here, decided by the reviewer: the card says to change only what it names, and the recorded Playwright check of three zero-delay typing sequences per box covers this fix.

## Reviewer notes

Reviewed the four changed .razor files, their set-filter handlers, the parent Inspector page, the existing filter tests, the TimeWarp.State behaviors (local timewarp-state master checkout), the recorded Results and the four screenshots. The binding matches the card in all four boxes, and each setter still dispatches the same action and maps null to an empty string. The handlers store the raw text synchronously and no state in this repo defines an initialization task, so the render after a key shows the new text and not the old filter. The inspector toolbar takes InspectorState as a parameter; the subscribed parent page is queued to render before the toolbar, so the toolbar gets the new state first. Escape and the Clear buttons use the same actions as before. Scope is limited to the inputs the card names, and the restatement matches the task. The recorded gates cover each changed component; the inspector's typing is covered only by the recorded Playwright check. Screenshots: titles, placement and copy fit the content on the Diagrams, tree and matrix pages, with match counts that agree with the filtered lists. The State page shows the full query with an empty log, as the Results say. One nit on a missing regression guard is recorded as wontfix.
