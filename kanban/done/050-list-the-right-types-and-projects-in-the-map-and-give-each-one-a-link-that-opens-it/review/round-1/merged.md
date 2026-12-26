# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5ec5ffa9eaff811214e5842a2805746105064a61..45dfe17b5f0b86007c5d57107c611aa2149b3385
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/readme.md:98

Opportunity, documentation drift. The Deep links section says a type's URL is the slug of its full name and names one exception, a generated-only type that gets {type}-generated. This change adds a second exception in RouteSlugSet.Claim (repository-map-builder.cs:389-405): a later handwritten type with the same full name gets {type}-2, {type}-3 and so on. Trigger (produced): the task 036 review names TimeWarp.State.ServiceCollectionExtensions, declared in both timewarp-state and timewarp-state-blazor. Impact: a reader who builds a type link from the readme's rule opens the other project's type, and the -2 in the address bar is unexplained. Fix: add one sentence beside the generated-only one, saying that when several projects declare a handwritten type with the same full name, the first in map order keeps {type} and later ones get {type}-2, {type}-3, ... Edit the readme only; the code is right. Recurrence: none proposed; the new links test already holds the behavior.

## Reviewer summary

I reviewed task 050 round 1 at 45dfe17. All three fixes are correct and match both the card and the implementer's restatement, so there is no misread to record.

- Extension blocks are no longer listed as types.
- The first handwritten type with a given name keeps its link, and later ones get -2, -3 and so on.
- Multi-targeted projects take their name and URL from the project file name.

I found one open issue, M1. The Repo Explorer readme's Deep links section still documents only the {type}-generated suffix and does not mention the new numbered links for handwritten types. It needs a one-sentence fix.

I ran no build, tests or audit. The recorded Results cover the change: the build passed, the new links test passed 1/1, the generated-code tests passed 13/13, and the audit had 47 passed, 0 failed and 4 warnings. A full test run is not recorded, and no pull request exists yet, so CI still has to cover the rest of the suite. I did not add a review disposition to work.md because the review is not finished.

## Reviewer detail

fix pass needed for open findings M1
