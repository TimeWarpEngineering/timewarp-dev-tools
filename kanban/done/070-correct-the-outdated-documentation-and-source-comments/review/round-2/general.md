# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 17782415c6af926f65adeda65f0540b080ff26d0..ec886ea6bf81f11f1a8cf8dd26ce9f7cb8b80654
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/writing-a-plugin.md:120

Opportunity (documentation drift). The first edit removed the true sentence "The shell's own state (theme) is not part of the contract." Fixed in 3217a02: the sentence is back at the start of the bullet, and the new state registration text follows it. That text matches AddTimeWarpDevTools, which passes the shell assembly and each plugin's assembly to AddTimeWarpState.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/readme.md:9

Opportunity (documentation drift). The first edit removed the localhost and no-network-call guidance along with the false claim about running code. Fixed in 3217a02: the readme now says to keep the host on localhost and that the plugin itself makes no network calls, and it keeps the MSBuild warning. This matches the Design region in diagrams-plugin.cs, and a search of the project for network clients found none.

### M3 — Severity: bug — Status: wontfix

- Location: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor.css:77

Violation, predates this change. In evidence/repo-explorer-page.png the in-place chooser runs past the right edge: the path box and the Recent path are cut off, and the Open and Browse... buttons are not visible. Trigger (produced): a long recent path with no repository mapped. Likely cause, from reading the CSS and not measured: .chooser-panel.in-place is flex: 1 0 100% with the default min-width: auto, so the nowrap recent path widens the panel and .repo-explorer clips it. Impact: a mouse user cannot reach Open or Browse in that state; Enter in the path box still opens a path. Fix: set min-width: 0 or max-width: 100% on .chooser-panel.in-place. Recurrence: a browser test with a long recent path that checks the Open button is inside the viewport. Wontfix on this card: the diff does not touch this CSS, and the card says to change only what it names. It needs its own task, which has not been filed by this review.

## Reviewer notes

Reviewed the delta since round 1: commit 3217a02, which edits documentation/writing-a-plugin.md, the Diagrams readme and the kitchen's work.md, plus the host's kitchen commit. Checked the restored contract sentence and registration text against dev-tools-application-extensions.cs, and the localhost and network text against the Design region in diagrams-plugin.cs and a search for network clients in that project. Both are accurate, and M1 and M2 are fixed.

Also reread the whole product diff against the task and the implementer's restatement. They match, so there is no misread to record. The recorded results cover the fix pass with a build and an audit. The fix is documentation only, so the earlier route tests and browser check still apply.

Opened the screenshot as a product page. The title matches the content, the missing-solution message ends after the folder path, and the Recent list is under the path box. The chooser still runs off the right edge, which is M3. It predates this change and stays wontfix here. No new findings.
