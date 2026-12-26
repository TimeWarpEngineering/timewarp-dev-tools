# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c1b825833c5617a770c10ef24792f094f9376c61..77fbcf08b200466abf35a01b963a24f3162a2861
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/writing-a-plugin.md:72

Opportunity (documentation drift). The guide promised a generic icon for an unknown name, although registration now throws. Fixed in 61fd21d: the guide says Icon defaults to Apps and an unknown name throws ArgumentException when the host adds the plugin. The related-links section now names RelatedLinkRequest.TypeRequest and RelatedLinkRequest.FoldersRequest with their members. A search found no other text that describes the old behavior.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/042-clear-a-plugins-error-panel-on-navigation-and-tidy-the-shell-and-its-contract/work.md:62

Opportunity (validation record did not cover the Diagrams contributor). Fixed: How to validate now records diagrams-related-links.render.cs at 7/7. That file has tests for a type link and for a slice's folders, so both request kinds are covered.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-abstractions/related-link-request.cs:20

Opportunity. The hierarchy was closed only by a private constructor, so the consumer ended in a hard cast. Fixed in 61fd21d: the base is now `public closed class RelatedLinkRequest`, and the Design region says the set is closed. DiagramsRelatedLinkContributor uses a switch expression over both cases with no default arm. TreatWarningsAsErrors is on for source, so a missed kind should fail the build. The recorded build passed with zero warnings.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-shell/dev-tools-builder.cs:50

Opportunity. The unknown-icon error did not name the plugin. Fixed in 61fd21d: Validate throws "DevTools plugin '{Id}' has unknown icon '{icon}' (FluentUI Regular, size 20)." with nameof(devToolsPlugin) and keeps the original as the inner exception. UnknownIcon_Should_ThrowWithName asserts the plugin id, the icon and the parameter name.

## Evidence

- dev-tools-shell.png

## Reviewer summary

Round 2 review of task 042 at 77fbcf0, covering the fix commit 61fd21d. All four round 1 findings are fixed, and I found no new ones. The disposition is clean.

- M1: the plugin guide now says Icon defaults to Apps and that an unknown name throws ArgumentException. It also names both request types.
- M2: the record now includes the Diagrams contributor tests, 7/7.
- M3: RelatedLinkRequest is a C# closed class, and Diagrams dispatches with a switch expression that has no default arm. Warnings are errors in source, so a missed request kind should fail the build.
- M4: the registration error names the plugin id and the icon, and the test asserts both.

The implementer's restatement matches the task, so there is no misread to record.

I did not run the build, tests or audit, and I ran no targeted check. I relied on the recorded results: a clean build, test files at 4/4, 12/12, 10/10 and 7/7, and an audit with zero failures and three advisory warnings. I added the review disposition to Results in work.md and left it unstaged for the host.

Follow-up: timewarp-ganda must replace the icon name Inbox when it takes the new version, as the card says.
