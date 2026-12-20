# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: bd8bbb1887c3b2e39219e89387a7bd08ff545151..148df6ff0be595e5ead27461aa4e576c3f2015ba
- Round: 1
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/components/pages/DiagramsPage.razor:392

Violation. Produced by opening an unknown diagram URL, selecting a valid diagram, hiding the list, then pressing Back. The missing diagram clears the selection, which removes the only Show list button while ListHidden still suppresses the sidebar. The user cannot recover through the sidebar. Keep the toggle available without a selection or restore the list when a route misses. Add a browser regression covering this history sequence.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.open-repository.cs:38

Violation. Produced by selecting door-parts in the sample repository and clicking Open with the current repository path. The handler clears RouteSubPath but retains SelectedId, so Adopt keeps door-parts. Navigation to /diagrams then skips FollowRoute because RouteSubPath is already empty. A cold load of that same URL selects door instead. Clear SelectedId before adopting the opened catalog or explicitly apply the default route. Add a bUnit regression that reopens the fixture from a nondefault selection and checks the bare URL and default diagram together.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-type-link.cs:47

Violation, constructed. The map's short display format includes containing types and generic parameters. For Outer<T>.Inner, SimpleName truncates at the first angle bracket and returns Outer, losing Inner and potentially making Outer ambiguous. Extract the final type segment before removing its generic parameters and cover this combination in the resolution tests. Constructed trigger, recorded once because the reviewed repository and fixtures contain no such nested declaration.

## Evidence

- evidence/diagrams-class-model-source-door-model-door-class-model-door-parts-elements-lock.png

## Reviewer summary

Round 1 found two navigation bugs requiring a fix pass and one nonblocking constructed edge case. The implementation matches the task restatement. Reviewed the recorded green build, audit, targeted runfiles, and required screenshot without rerunning gates. Updated work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2
