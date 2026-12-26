## Session

- Implementation: 01a2b403-4d09-74b3-acc1-788c1a8062a2 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T20:28:54Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 9e5ab122-8cb9-49c7-be01-bc533a50e1c7, max-turns 120, artifacts verdict.json — 2026-12-26T20:31:42Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T20:39:57Z

## Goal (implementer restatement)

- Load a solution once for both plugins, and share the folder browser.
- RR-diagrams-08: Diagrams repeats the Repo Explorer's load and repository chooser.
- Share the load through one owner that manages the workspace's lifetime and drops it on Open or Reload.
- A cache keyed only by root is not safe, because the result is disposable and can go stale.
- Share the folder browser, and keep each plugin's own choice of repository.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

- M1. Never serve a completed solution, message or exception to a later reader.
- M2. Dispose replacements when the last reader finishes.
- M3. Replay the latest report and forward progress to joining readers.
- M4. Run and record the existing open, progress, reread and render suites.

## Review

- Round 1: Blocked — open M1, M2, M3, M4

- Fix pass for M1 through M3 limits sharing to overlapping reads, releases the workspace after the last lease and replays progress to a joining reader.
- For M4 the walk reserves the full suite for CI. The local CLI has no test files parameter, so the named suites and every Repo Explorer render file ran as standalone runfiles in sequence.
- Round 2: Blocked — open M5, M6
## Notes

The catalog builder and explorer each called the loader and disposed its result. LoadTypeMap already asks the explorer for its map, so the shared owner sits below both consumers. Both pages already used FolderBrowser.List but duplicated the listing markup and isolated CSS. The standalone host omits Diagrams, so the browser smoke used the repository's Diagrams test host with both plugins.

## Learnings

- Misread (review round 2): the restated M1 goal, "Never serve a completed solution, message or exception to a later reader", conflicts with the task's first goal, one load for both plugins. Round 1 offered in-flight-only sharing as one possible fix without checking the page order. A direct visit to `/diagrams` prerenders the whole catalog load before the circuit asks for the type map, so the two reads never overlap and the solution loads twice. The task needs a completed load to be reusable while nothing under the root has changed. See M5.

## Results

Repo Explorer and Diagrams share one solution load when reads of the same root overlap. A joining reader receives the current stage and subsequent progress. Later reads start fresh so they see intervening edits and recover from loader failures. Open, Reload and full watcher rebuilds invalidate the load. Active readers finish before the owner disposes the workspace. Both pages use one folder browser and keep independent repository selections.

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
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-load-owner.share.cs` passed all 6 tests.
- Smoke with the Diagrams test host configured for tests/fixtures/diagrams/sample-repository. In [Diagrams](evidence/diagrams-page.png) and [Repo Explorer](evidence/repo-explorer-page.png), choose Browse and then Up. Open plain-repository from Repo Explorer and return to Diagrams.
- Expect both listings to mark the three fixture solutions and offer Open. Repo Explorer changes to plain-repository while Diagrams stays on sample-repository. Verified with playwright-cli in Chromium.
- `ganda repo audit --fix` passed 48 checks with zero failures and three warnings about build code style, workflow OIDC scope and an unmatched path.
