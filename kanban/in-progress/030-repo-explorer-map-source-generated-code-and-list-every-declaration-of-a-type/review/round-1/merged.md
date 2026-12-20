# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5864a30084c42a3598d23019028906a79e518901..ebfe78fc428654d47111302285b6d4e9505ddf6e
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
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/map/node-route.cs:134

Violation. The new fixture produces App.Shared.Clock in app-a as generated code and in app-b as handwritten code. TypeSubPath emits types/app-shared-clock for both, while MatchType always resolves that URL to app-b. Following the generated type's project-table or jump link therefore opens the wrong project and makes its generated source inaccessible through that link. Preserve the existing handwritten URL and add a disambiguated route for generated types whose slug already resolves to another node. Extend the fixture to assert that both types round-trip through their own links and that the generated pane opens Clock.g.cs.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/030-repo-explorer-map-source-generated-code-and-list-every-declaration-of-a-type/work.md:68

Violation. The task explicitly requires existing runfiles to pass, and that acceptance item remains unchecked. The recorded gates cover six existing runfiles, omitting existing consumers such as the deep-link browser, keyboard, matrix and layout tests. This leaves navigation and rendering regressions unverified. Run the existing suite through the repository test command or the remaining runfiles, resolve failures, and record the results and completed acceptance item. Keep the full suite in the validation record for future changes to shared explorer behavior.

## Evidence

- evidence/repo-explorer-types-timewarp-architecture-features-agentlinks-domain-agenthumanlink.png
- evidence/repo-explorer-tree.png

## Reviewer summary

Round 1 found two open bugs. A generated type can link to its handwritten namesake in another project, and the recorded validation does not establish that all existing runfiles pass. The implementation otherwise matches the task and its restatement. Both requested screenshots were reviewed. The recorded build and audit passed, and the new tests passed 12 of 12. No gates were rerun. The review disposition is recorded in work.md.

## Reviewer detail

fix pass needed for open findings M1, M2
