# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 17782415c6af926f65adeda65f0540b080ff26d0..ec886ea6bf81f11f1a8cf8dd26ce9f7cb8b80654
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 1 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/writing-a-plugin.md:120

Opportunity (documentation drift). The first edit removed the true sentence "The shell's own state (theme) is not part of the contract." Fixed in 3217a02: the sentence is back at the start of the bullet, and the new state registration text follows it. That text matches AddTimeWarpDevTools, which passes the shell assembly and each plugin's assembly to AddTimeWarpState.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/readme.md:9

Opportunity (documentation drift). The first edit removed the localhost and no-network-call guidance along with the false claim about running code. Fixed in 3217a02: the readme now says to keep the host on localhost and that the plugin itself makes no network calls, and it keeps the MSBuild warning. This matches the Design region in diagrams-plugin.cs, and a search of the project for network clients found none.

### M3 — Severity: bug — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor.css:77

Violation, predates this change. In evidence/repo-explorer-page.png the in-place chooser runs past the right edge: the path box and the Recent path are cut off, and the Open and Browse... buttons are not visible. Trigger (produced): a long recent path with no repository mapped. Likely cause, from reading the CSS and not measured: .chooser-panel.in-place is flex: 1 0 100% with the default min-width: auto, so the nowrap recent path widens the panel and .repo-explorer clips it. Impact: a mouse user cannot reach Open or Browse in that state; Enter in the path box still opens a path. Fix: set min-width: 0 or max-width: 100% on .chooser-panel.in-place. Recurrence: a browser test with a long recent path that checks the Open button is inside the viewport. Wontfix on this card: the diff does not touch this CSS, and the card says to change only what it names. It needs its own task, which has not been filed by this review.

## Evidence

- repo-explorer-page.png

## Reviewer summary

Round 2 review of task 070 at ec886ea. The fix pass changed two documentation passages, and both open findings from round 1 are fixed.

M1: the plugin guide says again that the shell's own state (theme) is not part of the contract, and it keeps the new text about state registration. M2: the Diagrams readme again tells the reader to keep the host on localhost and says the plugin makes no network calls, and it keeps the MSBuild warning. Both match the code. I found no new problems in the fix, and the implementer's restatement still matches the task.

M3 stays wontfix, so the disposition is accepted-exceptions. It is a layout bug that predates this change: with a long recent path, the in-place repository chooser runs off the right edge, and the Open and Browse buttons are not visible. This card allows only the named text fixes. M3 needs its own task, which I did not file.

I ran no build, test, audit or hook. Results record a clean build and an audit with no failures for the fix pass, and 16 passing route tests from the first pass. They do not record a full test run. I added the review disposition to Results in work.md and left it unstaged for the host.
