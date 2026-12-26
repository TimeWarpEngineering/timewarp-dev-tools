## Goal (implementer restatement)

- Store the test-project result on the project map, and remove the repeated node lookup.
- RR-explorer-core-07. Have `ScanProjectAsync` read the frameworks and store a `TestProjectVerdict` on `ProjectMap`.
- Delete `ReadFrameworks`, `RepositoryExplorerResult.TestFrameworks`, three component parameters, and the extra argument on two views.
- RR-explorer-core-08. Delete `NodeSummary.PathOf` and `SidebarTree.FocusableCount`.
- Replace `NodeSummary.Find` and build the header from the `NodePath` already found.
- Keep `IsOverview` and `Disagrees`.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

Task 051 follows task 050, merged in PR #41. Confirmed the repeated project selection and the detail header lookup in the claimed tree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T18:47:08Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 758b11a8-c065-4c10-be57-2cbbf2804982, max-turns 120, artifacts verdict.json — 2026-12-26T18:48:48Z

- Fix pass 2 covers M1 (test-project route validation), M2 (Razor parameter spacing) and M3 (why the builder records the verdict).
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T18:51:49Z

## Results

Repo Explorer now classifies each selected project during the map scan and stores its verdict on ProjectMap. The tree, matrix, detail pane and route handling share that verdict. The detail header uses the resolved NodePath, removing a second map search. Removed the unused PathOf and FocusableCount members and retained IsOverview and Disagrees.

### How to validate

- Smoke with `./bin/dev run` and open [the test project](evidence/repo-explorer-page.png) at `/repo-explorer/projects/timewarp-dev-tools-tests`. Expect the selected row and detail header to agree on the project, with a test badge and the project file path.
- Open [the matrix](evidence/repo-explorer-matrix.png) at `/repo-explorer/matrix` with Hide tests enabled. Expect both views to show seven projects and report four hidden. Verified both routes with Playwright CLI.
- `./bin/dev build` passed with zero warnings and errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/test-project-rule.classify.cs` passed 5/5.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-route.match.cs` passed 14/14.
- `dotnet run --file tests/timewarp-dev-tools-tests/node-route.match.cs` passed 10/10.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.render.cs` passed 5/5.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs` passed 9/9.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-matrix.render.cs` passed 5/5.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs` passed 7/7 on the fix pass. `TestProjectLink_Should_ShowTestProjectsSoItsRowShows` verified that following a type link clears Hide tests and selects the target node without a checkbox click.
- `ganda repo audit --fix` passed on the fix pass with 48 checks passed, zero failures and three advisory warnings (build code style, pull request OIDC permissions and the unmatched _Imports.cs pattern in .editorconfig).

### Review disposition

- Disposition: clean after 2 rounds, effort 1 (roster: general) in round 2.
- Final counts: 0 open, 3 fixed (M1 suggestion, M2 nit, M3 nit), 0 wontfix.
- Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
