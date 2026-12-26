# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d795684bc5032f8f98875c270cbca485cb2057da..77b02c239b6803ff69b3108d255d917baed046dc
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: wontfix

- Location: source/timewarp-dev-tools-abstractions/dev-tools-plugin-context.cs:23

Opportunity. The page that prompted RR-shell-01 is still unreachable, and the original Results did not say so. Trigger (produced): in timewarp-ganda, type TimeWarpEngineering/timewarp.enterprises in the board's scope picker. BoardPage.razor:50 calls Link(null) and board-ui-state.show-scope.cs:23-26 appends the scope itself, so the URL /board/TimeWarpEngineering/timewarp.enterprises never passes through the new check. Impact: that board still gets the shell's not-found result, with no exception to explain it. Fix: in timewarp-ganda, give the board a scope path whose last segment has no dot (a trailing slash was served in this card's measurement, or use a query value) and build it through Link. Recurrence: a ganda board-host test that opens a dotted repository scope. Wontfix here: the card's own measurement selected the fallback of refusing the path, the card limits changes to what it names, and the remaining fix is in another repository. Recorded in work.md as an unfiled follow-up.

## Reviewer notes

Reviewed the full branch diff (Link, the shell test host, the plugin guide, the kitchen) against the card, the goal restatement, and the RR-shell-01 evidence in task 036. The restatement matches the card. The implementer ran the measurement the card required, and its result (a missing stylesheet reaching the page) selects the fallback that was implemented.

Correctness, by reading: Link cuts the path at the first ? or #, decodes %2E, takes the text after the last slash, and refuses it when a dot is followed later by a non-dot. That agrees with the recorded routing results for a.b, a., a.b/, a.b. and a%2Eb. The new tests check four refused paths against both Link and the server, one allowed path with dots elsewhere, and a missing asset returning 404.

Callers: the in-repo test callers pass slugged paths. Taratibu passes a GUID run id, ganda intake ends in a GUID, and ganda board passes null. None of them will start throwing.

Test host: it now calls MapStaticAssets, which needs a manifest in the collection run. timewarp-dev-tools-tests.csproj already sets Root mode for this, and dev-tools-shell.favicon.cs relies on the same setup.

Docs: the guide and the Design region match the code. The other texts that describe :nonfile stay correct because the constraint stays.

Record: build, the targeted test file and audit are recorded; a full test run is not, and CI covers it. No gates or targeted commands were run for this review.

Conclusion: no defect in the change. One suggestion (M1) is accepted as an exception because its fix belongs in timewarp-ganda.
