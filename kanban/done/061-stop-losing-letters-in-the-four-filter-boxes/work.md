## Goal (implementer restatement)

- Stop losing letters in the four filter boxes.
- RR-explorer-ui-01 — Typing quickly in any of the four filter boxes can lose letters.
- Use `@bind:get`, `@bind:set`, and `@bind:event="oninput"` in all four boxes in three plugins.
- Fix both inputs in RepoExplorerTree.razor and RepoExplorerMatrix.razor.
- Fix the other two filters in DiagramsPage.razor and InspectorToolbar.razor.
- Check that each place still looks as described before changing it against review snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

Confirmed that all four inputs still pair `value` with `@oninput`. The jump box already uses binding.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T19:34:08Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 304724fc-21b7-488f-b787-09bc2a37602c, max-turns 80, artifacts verdict.json — 2026-12-26T19:36:18Z

## Results

The Repo Explorer tree and matrix, Diagrams sidebar and State inspector now bind each input event through Blazor's getter and setter. The renderer can track the browser's current text and avoid overwriting newer keystrokes. Each setter still dispatches the existing filter action and treats a cleared value as an empty string.

### Review disposition

- Round 1, effort 1, roster `general`. Disposition: `accepted-exceptions`, 0 open.
- Counts: 0 bugs, 0 suggestions, 1 nit (`wontfix`).
- M1 (nit, `wontfix`, decided by the reviewer): no committed test fails if a filter box goes back to `value` plus `@oninput`. The card limits the change to the four inputs, and the recorded fast typing check covers this fix.
- Files: `review/review-framework.md` and `review/round-1/`.

### How to validate

- Smoke — Run `./bin/dev run tests/fixtures/repo-explorer/sample-repository` and type quickly in the [tree](evidence/repo-explorer-tree.png) and [matrix](evidence/repo-explorer-matrix.png). Repeat in [Diagrams](evidence/diagrams-page.png) and [State](evidence/inspector-toolbar.png) in a host with those plugins enabled. For these captures I used a temporary copy of the Diagrams test host with AddState and the sample Diagrams repository.
- Expect — The complete query stays visible after renders and clearing leaves the input empty. Playwright CLI verified three zero-delay typing sequences and clearing in each box. The inspector had no logged actions, so its capture shows input retention only.
- `./bin/dev build` passed with zero warnings and errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs` passed (9 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-matrix.render.cs` passed (5 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-matrix.browser.cs` passed (2 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs` passed (5 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs` passed (14 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.render.cs` passed (12 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/state-plugin.render.cs` passed (4 tests).
- `ganda repo audit --fix` passed with 48 checks, zero failures and three warnings about build code style, OIDC scope and the unmatched _Imports.cs path.

## Review

- Round 1: Done
