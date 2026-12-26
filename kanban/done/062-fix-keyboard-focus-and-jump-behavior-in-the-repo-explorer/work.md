## Goal (implementer restatement)

Fix keyboard focus and jump behavior in the Repo Explorer
- **RR-explorer-ui-03:** Holding Arrow Down to the end of the tree can leave keyboard focus on the wrong row.
- **RR-explorer-ui-04:** Jumping to the node that is already selected does not bring it into view.
- **RR-explorer-ui-07:** Pressing `/` in the open jump box can move focus to the filter behind it.
- **RR-explorer-ui-13:** The Change repository popover does not manage keyboard focus.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

2026-12-27 · Confirmed all four findings in the claimed tree. A boundary key overwrote pending focus, the page and tree skipped unchanged routes and keys, the slash listener lacked a modal guard, and the chooser dispatched state without moving focus.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T19:49:22Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 98039097-dc66-4a40-b80f-4dc61d44e53f, max-turns 80, artifacts verdict.json — 2026-12-26T19:52:07Z

Fix pass 2 · Confirmed that focusInput selected the query after scope clicks and that the design notes omitted the new focus and reveal behavior.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T19:55:30Z

## Results

Repo Explorer now preserves pending keyboard focus at the tree boundary. Jumping to the current node reopens its ancestors and scrolls it into view without adding a history entry. The sidebar ignores slash while a modal is open, scope clicks return focus without selecting the query, and Change repository moves focus into the path field and back to its button on close.

[Repository chooser and tree](evidence/repo-explorer-page.png) · [Jump box](evidence/repo-explorer-jump-box.png) · [Evidence notes](evidence/readme.md)

Review round 1 (effort 1, general): 2 open suggestions, M1 and M2. No bugs or nits. Fix pass 2 addressed M1 with a typing regression test and M2 with updated design notes and RevealRequest parameter placement. Details are in `review/round-1/`.

Review round 2 (effort 1, general): M1 and M2 are fixed, with no new findings. Final counts are 2 suggestions fixed, 0 open and 0 wontfix. Disposition: clean. Details are in `review/round-2/`.

### How to validate

- Smoke — Run `./bin/dev run tests/fixtures/repo-explorer/sample-repository` and visit `/repo-explorer`. Hold Arrow Down to the last row. Open Change repository and press Escape. Jump to GetTodoHandler, fold its parent with Arrow Left, and jump to it again. Tab to a scope and press slash, then type Get in the query, toggle Routes and type Todo.
- Expect — Focus stays on the last row at the boundary. The path receives focus on open and the button regains it on Escape. The repeated jump reveals the type and Back returns to the overview. Slash stays inside the modal and the focused query reads GetTodo with the caret at the end (confirmed with Playwright).
- `./bin/dev build` passed with zero warnings and errors on fix pass 2.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.browser.cs` passed 2/2 on fix pass 2.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-large-tree.browser.cs` passed 2/2 on the initial pass.
- `ganda repo audit --fix` passed 48 checks with zero failures and three advisories covering build code style, PR OIDC permissions and the unmatched `_Imports.cs` path in `.editorconfig`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
