# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d795684bc5032f8f98875c270cbca485cb2057da..77b02c239b6803ff69b3108d255d917baed046dc
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 1 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-abstractions/dev-tools-plugin-context.cs:23

Opportunity. The page that prompted RR-shell-01 is still unreachable, and the original Results did not say so. Trigger (produced): in timewarp-ganda, type TimeWarpEngineering/timewarp.enterprises in the board's scope picker. BoardPage.razor:50 calls Link(null) and board-ui-state.show-scope.cs:23-26 appends the scope itself, so the URL /board/TimeWarpEngineering/timewarp.enterprises never passes through the new check. Impact: that board still gets the shell's not-found result, with no exception to explain it. Fix: in timewarp-ganda, give the board a scope path whose last segment has no dot (a trailing slash was served in this card's measurement, or use a query value) and build it through Link. Recurrence: a ganda board-host test that opens a dotted repository scope. Wontfix here: the card's own measurement selected the fallback of refusing the path, the card limits changes to what it names, and the remaining fix is in another repository. Recorded in work.md as an unfiled follow-up.

## Reviewer summary

Round 1 review of task 041 at 77b02c2: no open findings, one accepted exception (M1).

What changed: DevToolsPluginContext.Link now throws ArgumentException when the last path segment looks like a file name. The :nonfile route constraint stays. This is the fallback the card asked for: the recorded measurement shows that without :nonfile a missing stylesheet returns the plugin-not-found page with 200 instead of a 404. By reading, Link's check agrees with the recorded routing results for trailing dots, trailing slashes, %2E escapes, and dots in a query or fragment. The plugin guide matches the behavior.

Callers: no current Link caller I found in the org's repos passes a dotted last segment. Taratibu run ids are GUIDs without dots, ganda intake links end in a GUID, and this repo's own routes turn dots into dashes.

Main thing to know: the page that prompted this card, timewarp-ganda's board for timewarp.enterprises, still cannot be opened. That board builds its URL without passing the scope to Link, so it neither works nor gets the new exception. The fix belongs in timewarp-ganda, and I have not filed a task for it.

Gates: I ran no build, tests or audit. The implementer recorded a clean ./bin/dev build, 13 of 13 tests in dev-tools-shell.test-host.cs, and a passing repo audit. The full test suite is not in the record, so CI has to cover it. By reading, the collection test project already produces the static assets manifest the changed test host needs, and I found no dotted link in the other tests that call Link.

I added the review disposition to work.md and left it unstaged. The goal restatement matches the card, so there is no misread to record.
