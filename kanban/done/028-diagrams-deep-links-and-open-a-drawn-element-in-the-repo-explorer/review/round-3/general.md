# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: bd8bbb1887c3b2e39219e89387a7bd08ff545151..a63fb5aa0c03af620c50b4bbe13d61a16b7a7e3a
- Round: 3
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/components/pages/DiagramsPage.razor:399

Returning to an unknown diagram with the sidebar hidden previously removed the Show list control. The shared toggle remains available below the missing-diagram message. The round-three change preserves this fix.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.open-repository.cs:40

Reopening the repository previously retained a nondefault selection at /diagrams. OpenRepository clears SelectedId before adopting the catalog. The new route guard preserves that default selection and still resets a named route on Back.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-type-link.cs:47

SimpleName can reduce Outer<T>.Inner to Outer instead of Inner. Extracting the final type segment before removing generic parameters would address this. The reviewed repository and fixtures contain no such declaration, so this constructed edge case remains an accepted exception.

## Reviewer notes

Reviewed the delta since round 2 against the task, matching implementer restatement and recorded CI failure. ApplyRoute now preserves a valid selection when both the incoming and previous routes are empty or the previous route is null. Returning from a named route still selects the default. The recorded build, 13 plugin render tests, 12 deep-link render tests and audit passed. Existing assertions cover selection and Back behavior, although they cannot reliably force the original timing race. The screenshot's Diagrams title matches the content, the selected door-parts model and highlighted Lock are easy to identify, and Open in Repo Explorer is clearly placed beside the selected element and source reference. No new findings.
