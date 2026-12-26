## Goal (implementer restatement)

- Compare repository roots in one place, and delete unused Diagrams contract members.
- RR-diagrams-12: Some contract members are unused, and some facts are written more than once.
- Delete the two interface members, `IDiagramModelReader.DiagramKind` and `ISolutionDiagramReader.DiagramKind`.
- Use `RepoExplorerOptions.RepositoryRootKey` in the plugin and its test.
- Use one comparer with the trimming rule, including for null, in diagram-type-link, diagrams-related-link-contributor, repository-explorer and diagrams-state.refresh-catalog.
- Share only the `tests/` folder check, because `TestProjectRule.IsTestPath` also covers project names that end in `-tests`.
- Keep `IsWatching` and `DiagramWorkspace.RepositoryRoot`, which tests use.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

Implementer walk for task 052 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T18:44:04Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 43830dc6-6bb1-488d-951d-ed55528dd02c, max-turns 80, artifacts verdict.json — 2026-12-26T18:45:39Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T18:48:21Z

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

The catalog takes its kind from each ModelReading. The three fake readers now exercise the smaller contracts. DiagramWorkspace.IsWatching and RepositoryRoot retain their test callers. The four comparison sites named on the card now share the same rule. Repo Explorer state and recent-root highlighting still use ordinal comparison outside those sites.

## Results

Diagrams links, catalog refresh and Repo Explorer history now compare roots with the same trailing-separator and platform case rules. The reader interfaces leave diagram kinds to each reading. Diagrams uses Repo Explorer's configuration key and tests-folder check while the `-tests` project-name rule remains specific to project classification.

### How to validate

- Smoke — Run the build and the four standalone test files below in order.
- Expect — Equivalent root spellings match, Linux preserves case distinctions, two null roots compare equal, and a missing map offers no link. A model under `app-tests/` alone stays visible. The plugin falls back to Repo Explorer's configured root. Test projects match either a tests folder or a -tests suffix. Equivalent roots appear only once in recent repositories.
- `./bin/dev build` passed with zero warnings and errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/test-project-rule.classify.cs` passed 5 of 5.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.recent.cs` passed 7 of 7.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-route.match.cs` passed 16 of 16.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs` passed 13 of 13 on retry without edits. The first fix-pass run passed 12 of 13 because Selection_Should_SwapTheViewportDiagram hit a stale onclick handler (UnknownEventHandlerIdException).
- `fake-class-model-reader.cs` has no standalone Jaribu guard. The provider project compiled and the plugin tests exercised it.
- `fake-observed-package-reader.cs` has no standalone Jaribu guard. The provider project compiled and the plugin tests exercised it.
- `fake-state-machine-reader.cs` has no standalone Jaribu guard. The provider project compiled and the plugin tests exercised it.
- `ganda repo audit --fix` passed with 48 checks, zero failures and three warnings (build-code-style, pull-request-id-token and written-paths).

### Review disposition

- Round 1, effort 1, roster `general`, reviewed commit `16e176cda138decdef72dae2a0f41f770a6e28b5`.
- Open: 2 suggestions (M1, M2). Fixed: 0. Wontfix: 0. No bugs.
- M1: the packaged Diagrams readme still says a reader declares its `DiagramKind`.
- M2: the recorded tests leave out the two existing files that cover the changed `TestProjectRule` and `RepositoryExplorer` code.
- Round 2, effort 1, roster `general`, reviewed commit `050689b7d459b21c7a34549a23bbf87a0989e587`: disposition `clean`. Open: 0. Fixed: 2 suggestions (M1, M2). Wontfix: 0. No new findings. The round is under `review/round-2/`.
- Fix pass 2 addressed M1 by documenting the kind on each reading and M2 by running and recording both missing suites. The round is under `review/round-1/`, and the framework is `review/review-framework.md`.
