## Session

- Fix pass on 2026-12-27 for round 1 findings M1 through M4.
- Implementation on 2026-12-27 in the claimed task 068 worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T22:18:02Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ed8415be-d72f-413b-b983-fcece9d4e063, max-turns 200, artifacts verdict.json — 2026-12-26T22:21:16Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T22:33:03Z

## Goal (implementer restatement)

Move the remaining copied test setup into the shared test project, and check dependency rules in one test.

- RR-tests-03 — Use one non-packable test support project next to the diagram test providers.
- Share browser host start, stop, readiness wait and free port with the host project, fixture folder and environment as parameters. Make the shared wait asynchronous.
- Share RoutedPage, the router stand-in.
- Share one bUnit context factory.
- Share RepoRoot.
- Share FolderRepositoryLoader and FileRepositoryLoader.
- Share AddProject for in-memory repositories.
- Share in-process test server setup for State and ingest.
- Keep each file runnable on its own.
- RR-tests-05 — Write one test over observed project and package edges with a small table of allowed directions for I1, I2, I4, I6, I8 and the host's allowed plugins.
- Delete the three text tests and the second graph reader. Keep the two compiled-assembly checks.
- RR-tests-06 — Compare Hue with a fixed number.
- Delete the first Replace swapping door for door.
- Poll the scale instead of a fixed 100 ms pause.
- Delete tests/.gitkeep.
- Check each place before changing it. Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

Task 038 already supplied the non-packable support project. Its browser wait helpers remain in place. The shared fixture accepts a host project, fixture folder and environment, while each suite owns its data and scrollbar choice. Generated mediator registration stays in each runfile. The graph test restores the solution itself before reading the seven project graphs.

The first tree run timed out in ProjectAndSlice_Should_OpenAndCloseFromTheirRow after one assertion check. Awaiting bUnit's asynchronous assertions kept the same 30-second limit and expectations. The rerun passed all nine cases.

## Results

Moved browser startup and cleanup, bUnit rendering and routing, repository fixtures, and State test servers into the existing test support project. One restore graph test checks dependency rules across seven production projects alongside the two compiled-assembly checks. The store badge test now pins the expected hue, and the wheel test waits for zoom. Removed a redundant string replacement and the empty test placeholder.

### How to validate

- Smoke — Build the solution, then run the files below sequentially. The installed CLI has no files parameter on test.
- Expect — All 263 cases across 45 runfiles pass, including browser navigation, zoom, fixture reloads and dependency checks.
- `./bin/dev build` passed with zero warnings and zero errors after correcting analyzer findings and preserving the loader callbacks.
- `dotnet run --file tests/timewarp-dev-tools-tests/dependency-rules.references.cs` passed 1.
- `dotnet run --file tests/timewarp-dev-tools-tests/action-log-list.columns.cs` passed 1.
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-contract.references.cs` passed 1.
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-page.navigation.cs` passed 5.
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-shell.favicon.cs` passed 2.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.build.cs` passed 8.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.reread.cs` passed 10.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.browser.cs` passed 7.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.render.cs` passed 15.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-host.browser.cs` passed 7.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-layout.browser.cs` passed 3.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs` passed 13.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-related-links.render.cs` passed 8.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs` passed 7.
- `dotnet run --file tests/timewarp-dev-tools-tests/folder-browser.list.cs` passed 6.
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-state.actions.cs` passed 3.
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-state.loop.cs` passed 4.
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-view.create.cs` passed 2.
- `dotnet run --file tests/timewarp-dev-tools-tests/manifest-ingest-endpoint.cs` passed 16.
- `dotnet run --file tests/timewarp-dev-tools-tests/plugin-host.error-boundary.cs` passed 4.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-deep-links.browser.cs` passed 5.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-generated.render.cs` passed 13.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.browser.cs` passed 2.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.render.cs` passed 5.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-keyboard.render.cs` passed 3.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-large-tree.browser.cs` passed 2.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-layout.browser.cs` passed 3.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-matrix.browser.cs` passed 2.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-matrix.render.cs` passed 5.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs` passed 14.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-progress.render.cs` passed 5.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-recent.render.cs` passed 2.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-related-links.browser.cs` passed 3.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-related-links.render.cs` passed 11.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-route-tree.render.cs` passed 5.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs` passed 9.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs` passed 9 after the asynchronous wait fix.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer.references.cs` passed 1.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.open.cs` passed 6.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.progress.cs` passed 3.
- `dotnet run --file tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs` passed 13.
- `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs` passed 5.
- `dotnet run --file tests/timewarp-dev-tools-tests/state-plugin.render.cs` passed 3.
- `dotnet run --file tests/timewarp-dev-tools-tests/store-badge.label.cs` passed 8.
- `dotnet run --file tests/timewarp-dev-tools-tests/timewarp-dev-tools-hosting.add-timewarp-dev-tools.cs` passed 3.
- `ganda repo audit --fix` passed with 48 checks passed, zero failures and three advisories (build-code-style, pull-request-id-token and written-paths).

#### Round 1 fixes

- Smoke — Set aside the host's generated `obj/project.assets.json` after the build. Run the dependency test first, then the other changed files sequentially.
- Expect — The dependency test recreates the missing host graph and checks all seven projects. All ten browser suites start after fixture restore and host build.
- `./bin/dev build` passed with zero warnings and zero errors. The host graph was regenerated and all 101 cases in 17 files passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/dependency-rules.references.cs` passed 1.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.build.cs` passed 8.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.reread.cs` passed 10.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.browser.cs` passed 7.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.render.cs` passed 15.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-host.browser.cs` passed 7.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-layout.browser.cs` passed 3.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs` passed 13.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-related-links.render.cs` passed 8.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs` passed 7.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-deep-links.browser.cs` passed 5.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.browser.cs` passed 2.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-large-tree.browser.cs` passed 2.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-layout.browser.cs` passed 3.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-matrix.browser.cs` passed 2.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-related-links.browser.cs` passed 3.
- `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs` passed 5.
- `ganda repo audit --fix` passed 48 checks with zero failures and three warnings (build-code-style, pull-request-id-token and written-paths).

### Review

- Round 1 on 7858192 (effort 3, roster: general): 0 bugs, 2 suggestions and 2 nits.
- M1 — BrowserHost selects the port after the Release build, immediately before configuring the host process.
- M2 — The dependency test restores the solution through Amuru and checks for restore success before reading the graphs.
- M3 — Corrected the dependency exclusions purpose and standalone host startup order.
- M4 — Removed unused networking imports in ten browser tests and unused immutable collection and Roslyn imports in six diagram tests.
- The goal restatement matches the task. No misread.
- Round 2 on ec698af (effort 2, roster: general): M1 through M4 are fixed. No new findings.
- Final counts: 0 open, 4 fixed (2 suggestions and 2 nits), 0 wontfix.
- Disposition: clean.
- Files: `review/review-framework.md`, `review/round-1/` and `review/round-2/`.
