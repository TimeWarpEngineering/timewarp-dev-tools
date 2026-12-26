## Session

- Implementer, task 044, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T23:36:48Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 502cf298-f714-45d2-9eb3-fe94f30159dc, max-turns 120, artifacts verdict.json — 2026-12-26T23:38:44Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T23:44:19Z

## Goal (implementer restatement)

Keep one record per store in the inspector log, and read the log once per render
- **RR-state-02:** Once the log is full, "Follow live" can switch stores on every span.
- **RR-state-03:** The snapshot index grows until someone presses Clear.
- **RR-state-04:** Spans that overflow the pause buffer leave the State panel out of date after Resume.
- **RR-state-05:** The Diff tab says "No earlier snapshot" when the earlier row was trimmed.
- **RR-state-08:** One render can mix several versions of the log.
- **Fix:** Record each store's first sequence when its first span arrives, sort on that, and reset it on Clear. Rewriting the collectors is optional.
- **Fix:** cap the number of stores in the per-store record of RR-state-02 and drop the oldest store that has no visible rows, prerender stores first.
- **Fix:** when `Pending` overflows, apply the snapshot of each dropped span on Resume. Keeping a second "latest while paused" map, merged on Resume, does that and keeps the fold still during the pause.
- **Fix:** when a span is appended, store the index's current snapshot for that state on the row as its previous snapshot. The diff then needs no search.
- **Fix:** one `InspectorLog` method that returns rows, stores, fold, selected row, and previous snapshot under one lock. `FoldThrough` returns nothing for an unknown sequence.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

M1 removed the unused public TryGetPreviousSnapshot lookup. Tests and Diff now read ActionLogEntry.PreviousFoldedState directly, so trimming earlier rows cannot change the answer. M2 added six test runs covering the toolbar, state changes, ingestion and store selection.

Verified the findings against the claim. ListStores reconstructed first sequences from surviving rows and snapshots. Pending discarded overflow before indexing it. Diff scanned the remaining rows. InspectorView and the toolbar made separate log reads. StoreSelection and DiffPanel already consume the corrected order and diff.

MaxStores matches the 500-row cap so every visible store fits. The first paused write copies the bounded buffer and per-store dictionaries, sharing immutable snapshots and rows. Resume swaps buffers.

## Results

The inspector keeps Follow live on the newest live store as rows roll off. It retains at most 500 stores, evicting invisible prerenders first. Resume publishes snapshots from spans that overflowed the pause buffer. Each row carries its prior snapshot for Diff. The page reads rows, selection, stores, fold and toolbar values under one lock, and an unknown sequence yields an empty fold.

### Review disposition

- Clean after two rounds with one general reviewer (effort 2, then effort 1).
- Two suggestions were raised and both are fixed: M1 (test-only lookup deleted) and M2 (six more test files recorded). None are open or wontfix.
- The framework is `review/review-framework.md`. The last round is under `review/round-2/`.

### How to validate

- `./bin/dev build` passed with zero errors and warnings after correcting the test identifier flagged by TWA0023.
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-log.entries.cs` passed 14/14.
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-view.create.cs` passed 3/3 in the initial implementation pass.
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector.render.cs` passed 1/1.
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-state.actions.cs` passed 3/3.
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-state.loop.cs` passed 4/4.
- `dotnet run --file tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs` passed 13/13.
- `dotnet run --file tests/timewarp-dev-tools-tests/store-selection.effective.cs` passed 5/5.
- `dotnet run --file tests/timewarp-dev-tools-tests/state-plugin.render.cs` passed 4/4.
- Smoke with a State-enabled host at /state. Add three Increment actions with count 0, 1 and 2, select the second, open Diff and pause.
- Expect three rows, Resume and a count change from 0 to 1. Playwright confirmed this in the [Inspector screenshot](evidence/inspector.png). The standalone `./bin/dev run` omits State, so the smoke used a temporary copy of the host with AddState and sample rows. The browser reported a missing development hot-reload settings file. The inspector remained interactive.
- `ganda repo audit --fix` passed with 47 checks passed, zero failures and four advisories (build style, task 040 landing, OIDC scope and an unmatched _Imports.cs pattern).
