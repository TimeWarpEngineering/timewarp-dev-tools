# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 148df6ff0be595e5ead27461aa4e576c3f2015ba..6ce511c9a0d66981e9b5b01827405a3406355d60
- Round: 2
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/components/pages/DiagramsPage.razor:399

Returning to an unknown diagram with the sidebar hidden previously removed the only Show list control. The shared toggle now renders beneath the missing-diagram message when no diagram is selected. New bUnit and Playwright regressions verify recovery through the sidebar.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.open-repository.cs:40

Reopening the current repository previously retained a nondefault selection at /diagrams. OpenRepository now clears SelectedId before adopting the catalog, restoring the same default diagram as a cold load. The new bUnit regression verifies both the URL and selection.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-type-link.cs:47

Violation, constructed. SimpleName can reduce Outer<T>.Inner to Outer instead of Inner. Extracting the final type segment before removing generic parameters would address this. The reviewed repository and fixtures contain no such declaration. Constructed trigger, recorded once and accepted without blocking.

## Evidence

- evidence/diagrams-class-model-source-door-model-door-class-model-door-parts-elements-lock.png
- evidence/diagrams-class-model-no-such-model-list-hidden.png

## Reviewer summary

Round 2 confirms M1 and M2 are fixed. M3 remains a nonblocking constructed edge case. The disposition is accepted-exceptions, with no open findings. Reviewed the recorded green build, audit, 12 render tests, 5 browser tests, related regression results, and both screenshots without rerunning gates. Updated work.md and left it unstaged.
