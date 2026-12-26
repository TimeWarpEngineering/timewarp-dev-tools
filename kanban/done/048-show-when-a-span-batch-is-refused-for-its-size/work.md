## Goal (implementer restatement)

- Show when a span batch is refused for its size.
- RR-state-10: A span batch over 1 MiB is refused whole, with no sign in the inspector.
- First check whether any org app sends a batch over 1 MiB.
- If none does, only add the refused count to the toolbar.
- If one does, splitting batches is a change to the export package in timewarp-state. Put the body limit in the Export package beside `IngestSchema`, and have the exporters split a batch that exceeds it.
- In this repository, count refused posts and show the count in the toolbar.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Session
- Fix pass 2, 2026-12-27. Updated the Design regions for paused notifications and count-only clears (M1). Separated the warning from the count, updated the render assertion and refreshed the screenshot (M2).

- Implementation: Codex, task 048, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T23:03:18Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 9250805d-c6c0-43d5-b81a-926e42a825f4, max-turns 80, artifacts verdict.json — 2026-12-26T23:04:48Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T23:07:41Z

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

- Confirmed the 1 MiB limit in SpanIngestEndpoint and the declared, streamed and Kestrel 413 paths in IngestRequest. The toolbar previously showed only the filtered action count.
- A search of local org master checkouts found exporter registrations in timewarp-architecture and timewarp-dev-tools-app (web-server-state-dev-tools.cs and web-spa/program.cs). Both enable development snapshots with Export 12.0.0-beta.26. At that tag, 64 WASM snapshots of 16,384 characters can fill 1 MiB before JSON overhead. Neither the checked-in material nor review 036 showed an actual oversized app post. Runtime traffic was unavailable. No exporter change.

## Results

The State inspector warns that actions are missing and shows how many span batches exceeded 1 MiB on a separate toolbar row. Each HTTP 413 from span ingest updates open inspectors without adding an action. Clear resets the shared count, and the toolbar hides the notice at zero. See the [inspector screenshot](evidence/inspector.png).

### Review

- Round 1, effort 1, roster general: 0 bugs, 2 suggestions open (M1 stale Design regions, M2 toolbar notice copy and placement). Sent to a fix pass. See `review/round-1/`.
- Round 2, effort 1, roster general, at afd9547: M1 and M2 fixed, no new findings. Final counts: 0 open, 2 fixed (suggestions), 0 wontfix. Disposition: clean. See `review/round-2/`.

### How to validate

- Smoke — Open /state in a host with AddState, send two application/json posts over 1 MiB to /ingest/spans, then click Clear. For Playwright CLI I enabled AddState in a temporary copy of the Diagrams test host because the standalone host omits State.
- Expect — Both requests return 413. The open toolbar shows “2 span batches refused (over 1 MiB). Actions are missing.” with zero actions and Clear removes the notice. Playwright verified the separate warning row in both light and dark themes and confirmed that Clear removed it.
- `./bin/dev build` passed with zero warnings and errors on the fix pass.
- `dotnet run --file tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs` passed 13/13 on the initial implementation. The fix pass changed only comments in the ingest code.
- `dotnet run --file tests/timewarp-dev-tools-tests/state-plugin.render.cs` passed 4/4 on the fix pass.
- `ganda repo audit --fix` passed with 47 checks, 0 failures and 4 warnings (build code style, task 040 and 043 landing, OIDC scope and written paths).
