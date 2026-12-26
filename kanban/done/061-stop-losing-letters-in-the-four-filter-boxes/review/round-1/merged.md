# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f0e142fe0e57286174482b7db010d00ca755bd31..1cd46d0fb396e56be6276ce63b31697c45c50127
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
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-state/components/inspector/InspectorToolbar.razor:20

Opportunity. No committed test fails if one of the four filter boxes goes back to value plus @oninput. Trigger: a later edit restores the old pair. The render tests send one complete value per input event, so they pass with either form. repo-explorer-large-tree.browser.cs types Type39 into the tree filter but only waits for the Clear button. No committed test types in the inspector filter. Impact: the lost-letters bug could return unnoticed. Fix: a Roslyn analyzer or audit check that flags value plus @oninput on the same input, which also covers future inputs. Recurrence: that same check. Wontfix here, decided by the reviewer: the card says to change only what it names, and the recorded Playwright check of three zero-delay typing sequences per box covers this fix.

## Evidence

- diagrams-page.png
- repo-explorer-matrix.png
- repo-explorer-tree.png
- inspector-toolbar.png

## Reviewer summary

The change is correct and ready to go on; no finding is open. All four filter boxes (Repo Explorer tree and matrix, Diagrams sidebar, State inspector) now use @bind:get, @bind:set and @bind:event="oninput", as the card asks. No value-plus-@oninput input is left under source/. The implementer's restatement matches the task, so there is no misread to record.

I checked one way this fix could go wrong. If the filter action finished late, Blazor would render the old filter and overwrite the typed text. From reading the code, that does not happen: the four handlers store the raw text without waiting, and the TimeWarp.State behaviors I read add no wait for these states. I read those behaviors in the local timewarp-state master checkout, not in the pinned 12.0.0-beta.26 package. The inspector toolbar gets its state from its parent page, and the parent's render is queued first, so the toolbar draws the new text.

I ran no build, tests or audit. The recorded results show a clean build, seven passing test files, and a Playwright check of fast typing and clearing in each box. I opened all four screenshots; each shows the full query and the pages read correctly.

One nit is recorded as wontfix: no committed test would fail if a box went back to the old pattern. A possible follow-up is an analyzer that flags value plus @oninput on the same input. I added the review disposition to Results in work.md and left it unstaged for the host.
