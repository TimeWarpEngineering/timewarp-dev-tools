## Session

- Implementation: 01a2b403-4d09-74b3-acc1-788c1a8062a2 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T20:28:54Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 9e5ab122-8cb9-49c7-be01-bc533a50e1c7, max-turns 120, artifacts verdict.json — 2026-12-26T20:31:42Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T20:39:57Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T20:47:27Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T20:51:41Z

## Goal (implementer restatement)

- Load a solution once for both plugins, and share the folder browser.
- RR-diagrams-08: Diagrams repeats the Repo Explorer's load and repository chooser.
- Share the load through one owner that manages the workspace's lifetime and drops it on Open or Reload.
- A cache keyed only by root is not safe, because the result is disposable and can go stale.
- Share the folder browser, and keep each plugin's own choice of repository.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

- M1. Do not reuse a stale solution, message or exception.
- M2. Dispose replacements when the last reader finishes.
- M3. Replay the latest report and forward progress to joining readers.
- M4. Run and record the existing open, progress, reread and render suites.
- M5. Keep a successful first load for the other plugin’s first read. Start a watcher before the loader runs and retire on changes, errors, Open or Reload. Test both orders for one load and one disposal.
- M6. Gate the first load, add a file under the root, then start the second read and expect two loads with the file visible to the second reader.
- M7. Add .razor and .cshtml to IsInput because the map lists generated types. Extend the added-file tests and expect two loads.

## Review

- Round 1: Blocked — open M1, M2, M3, M4

- Fix pass for M1 through M3 limits sharing to overlapping reads, releases the workspace after the last lease and replays progress to a joining reader.
- For M4 the walk reserves the full suite for CI. The local CLI has no test files parameter, so the named suites and every Repo Explorer render file ran as standalone runfiles in sequence.
- Round 2: Blocked — open M5, M6
- M5 and M6. Checked the prerender and map sequence and the owner’s retirement on completion. The owner now watches before loading and checks input metadata again at handoff to catch writes whose events are still queued. This adds two directory scans for a shared read. If observation fails, readers load independently.
- Round 3: Blocked — open M7
- M7. The watcher and handoff comparison use the same input filter. Both include Razor components and views because the map lists their generated types.
- Round 4: Done
## Notes

The catalog builder and explorer each called the loader and disposed its result. LoadTypeMap already asks the explorer for its map, so the shared owner sits below both consumers. Both pages already used FolderBrowser.List but duplicated the listing markup and isolated CSS. The standalone host omits Diagrams, so the browser smoke used the repository's Diagrams test host with both plugins.

## Learnings

- Misread (review round 2): the restated M1 goal, "Never serve a completed solution, message or exception to a later reader", conflicts with the task's first goal, one load for both plugins. Round 1 offered in-flight-only sharing as one possible fix without checking the page order. A direct visit to `/diagrams` prerenders the whole catalog load before the circuit asks for the type map, so the two reads never overlap and the solution loads twice. The task needs a completed load to be reusable while nothing under the root has changed. See M5.

## Results

Repo Explorer and Diagrams share one solution load for an unchanged root, even when prerender completes before the map starts. A joining reader receives the current stage and subsequent progress. A change to a watched input, including .razor and .cshtml files, during or after loading, a watcher failure or a failed load forces a fresh read. Open, Reload and full watcher rebuilds invalidate the load. Active readers finish before the owner disposes the workspace. Both pages use one folder browser and keep independent repository selections.

### How to validate

- `./bin/dev build` passed with zero warnings and zero errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.reread.cs` passed all 10 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs` passed all 14 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-generated.render.cs` passed all 13 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.render.cs` passed all 5 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-keyboard.render.cs` passed all 3 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-matrix.render.cs` passed all 5 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs` passed all 14 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-progress.render.cs` passed all 5 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-recent.render.cs` passed all 2 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-related-links.render.cs` passed all 10 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-route-tree.render.cs` passed all 5 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs` passed all 9 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs` passed all 9 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.open.cs` passed all 6 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.progress.cs` passed all 3 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-load-owner.share.cs` passed all 10 tests. Adding either a .razor component or a .cshtml view between reads triggered two loads and exposed the new path to the second reader.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.build.cs` passed all 5 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.render.cs` passed all 13 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-related-links.render.cs` passed all 7 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs` passed all 7 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.recent.cs` passed all 7 tests.
- Smoke with the Diagrams test host configured for tests/fixtures/diagrams/sample-repository. In [Diagrams](evidence/diagrams-page.png) and [Repo Explorer](evidence/repo-explorer-page.png), choose Browse and then Up. Open plain-repository from Repo Explorer and return to Diagrams.
- Expect both listings to mark the three fixture solutions and offer Open. Repo Explorer changes to plain-repository while Diagrams stays on sample-repository. Verified with playwright-cli in Chromium.
- `ganda repo audit --fix` passed 48 checks with zero failures and three warnings about build code style, workflow OIDC scope and an unmatched path.

### Review disposition

- Outcome: clean after 4 rounds at effort 2 with the `general` axis.
- Final counts: 6 bugs fixed (M1, M2, M3, M5, M6, M7), 1 suggestion fixed (M4), 0 open, 0 wontfix.
- Files: `review/review-framework.md` and `review/round-1/` to `review/round-4/`.
