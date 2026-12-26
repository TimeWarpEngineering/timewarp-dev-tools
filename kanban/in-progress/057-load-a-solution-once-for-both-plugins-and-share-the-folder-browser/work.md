## Session

- Implementation: 01a2b403-4d09-74b3-acc1-788c1a8062a2 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T20:28:54Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 9e5ab122-8cb9-49c7-be01-bc533a50e1c7, max-turns 120, artifacts verdict.json — 2026-12-26T20:31:42Z

## Goal (implementer restatement)

- Load a solution once for both plugins, and share the folder browser.
- RR-diagrams-08: Diagrams repeats the Repo Explorer's load and repository chooser.
- Share the load through one owner that manages the workspace's lifetime and drops it on Open or Reload.
- A cache keyed only by root is not safe, because the result is disposable and can go stale.
- Share the folder browser, and keep each plugin's own choice of repository.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3, M4

## Notes

The catalog builder and explorer each called the loader and disposed its result. LoadTypeMap already asks the explorer for its map, so the shared owner sits below both consumers. Both pages already used FolderBrowser.List but duplicated the listing markup and isolated CSS. The standalone host omits Diagrams, so the browser smoke used the repository's Diagrams test host with both plugins.

## Results

Repo Explorer and Diagrams now share one solution load for the same root. Open, Reload and full watcher rebuilds invalidate the load. Active readers finish before the owner disposes the workspace. Both pages use one folder browser and keep independent repository selections.

### How to validate

- `./bin/dev build` passed with zero warnings and zero errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-load-owner.share.cs` passed all four tests covering sequential and overlapping loads, invalidation, disposal, and distinct roots.
- Smoke with the Diagrams test host configured for tests/fixtures/diagrams/sample-repository. In [Diagrams](evidence/diagrams-page.png) and [Repo Explorer](evidence/repo-explorer-page.png), choose Browse and then Up. Open plain-repository from Repo Explorer and return to Diagrams.
- Expect both listings to mark the three fixture solutions and offer Open. Repo Explorer changes to plain-repository while Diagrams stays on sample-repository. Verified with playwright-cli in Chromium.
- `ganda repo audit --fix` passed with 48 checks, zero failures and three advisory warnings for build code style, workflow OIDC scope and the unmatched _Imports.cs pattern in .editorconfig.
