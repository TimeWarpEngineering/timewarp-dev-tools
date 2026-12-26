## Session

- Implementation on 2026-12-27 in the claimed task 038 worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T17:54:33Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 9082d6cd-2ef6-4ba9-b485-089f86532f0f, max-turns 120, artifacts verdict.json — 2026-12-26T17:56:14Z

## Goal (implementer restatement)

Fix the browser tests' waits and the Forward check, using helpers in a new shared test project.

- RR-tests-01: Browser tests wait for a page load after in-page navigation, a known intermittent CI failure.
- Use the jump file's two patterns everywhere, `WaitUntil = WaitUntilState.Commit` for Back and Forward and a poll of `location.pathname`.
- Cover diagrams-deep-links, repo-explorer-deep-links, repo-explorer-matrix, repo-explorer-related-links and repo-explorer-large-tree. Share the existing repo-explorer-jump pattern.
- RR-tests-02: The Diagrams Forward check passes even when Forward does not restore the selection.
- Share one exact `ToHaveTextAsync(name)` check between both browser tests. Keep the timeout, the visibility check, and the overlapping names.
- The new project holds only the browser helpers at first, and task 068 adds the rest.
- Check that each place still looks as described before changing it. Change only what this card names. Stop before a release.

## Review

- Round 1: Done

## Notes

Confirmed the 14 default history calls, URL waits in five files, and both substring filters. The large tree accepts any type path. The second Back from a project in the matrix test checked only the rendered pane.

## Results

Six browser test files now share navigation helpers that wait for history to commit and poll the pathname, so in-page navigation can complete without a load event. Diagrams and Repo Explorer related links check the visible diagram name with an exact text assertion. Forward must restore `door` even when the previous selection was `door-parts`.

### How to validate

- Smoke — Run the six standalone files below in sequence. In Diagrams, select door from door-parts, go Back, then Forward.
- Expect — The path and visible selection return to door-parts and then door. Repo Explorer restores the expected panes, and keyboard navigation in the large tree reaches a type path.
- `./bin/dev build` passed with zero warnings and errors after correcting analyzer diagnostics in the new helper.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.browser.cs` passed 5/5.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-deep-links.browser.cs` passed 5/5.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.browser.cs` passed 2/2.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-large-tree.browser.cs` passed 2/2.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-matrix.browser.cs` passed 2/2.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-related-links.browser.cs` passed 3/3.
- `ganda repo audit --fix` passed 48 checks with zero failures and three warnings (build-code-style, pull-request-id-token, written-paths). Verified with the pre-existing CLI edit set aside, then restored that edit outside the commit.

### Review disposition

- Round 1, effort 2, roster `general`, reviewed at 8a9d2c5a2. Files are under `review/` (`review-framework.md`, `round-1/`).
- Findings: 0 bugs, 0 suggestions, 0 nits. Disposition: `clean`.
- The restated goal matches the task. No gates were re-run by the reviewer.
- The CLI edit described above as outside the commit (`IL2026` and `IL3050` removed from `NoWarn` in `tools/dev-cli/Directory.Build.props`) is now on the branch in the host's audit commit 8a9d2c5a2.
