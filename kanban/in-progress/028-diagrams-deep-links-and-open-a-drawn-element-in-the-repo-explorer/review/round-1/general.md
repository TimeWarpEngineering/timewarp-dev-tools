# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: bd8bbb1887c3b2e39219e89387a7bd08ff545151..148df6ff0be595e5ead27461aa4e576c3f2015ba
- Round: 1
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-dev-tools-diagrams/components/pages/DiagramsPage.razor:392

Violation. Produced by opening an unknown diagram URL, selecting a valid diagram, hiding the list, then pressing Back. The missing diagram clears the selection, which removes the only Show list button while ListHidden still suppresses the sidebar. The user cannot recover through the sidebar. Keep the toggle available without a selection or restore the list when a route misses. Add a browser regression covering this history sequence.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.open-repository.cs:38

Violation. Produced by selecting door-parts in the sample repository and clicking Open with the current repository path. The handler clears RouteSubPath but retains SelectedId, so Adopt keeps door-parts. Navigation to /diagrams then skips FollowRoute because RouteSubPath is already empty. A cold load of that same URL selects door instead. Clear SelectedId before adopting the opened catalog or explicitly apply the default route. Add a bUnit regression that reopens the fixture from a nondefault selection and checks the bare URL and default diagram together.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-type-link.cs:47

Violation, constructed. The map's short display format includes containing types and generic parameters. For Outer<T>.Inner, SimpleName truncates at the first angle bracket and returns Outer, losing Inner and potentially making Outer ambiguous. Extract the final type segment before removing its generic parameters and cover this combination in the resolution tests. Constructed trigger, recorded once because the reviewed repository and fixtures contain no such nested declaration.

## Reviewer notes

Reviewed the task and restatement, route generation and matching, state transitions, browser history, viewport highlighting and clipboard behavior, Repo Explorer registration and type resolution, source links, tests, and recorded validation. The screenshot's Diagrams title matches the content, the selected Lock is clearly outlined, and the Open in Repo Explorer action sits beside its reference with clear copy. The recorded gates cover the changed paths. Two navigation sequences still violate the expected recovery and default-selection behavior.
