## Session

- Implementation, task 058 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T20:40:20Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session fd9a279c-661e-412b-b35c-3d8f7e14d4bf, max-turns 120, artifacts verdict.json — 2026-12-26T20:42:32Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T20:46:07Z

## Goal (implementer restatement)

- Say when the two plugins show different repositories, and refresh their links.
- RR-x-01: Repo Explorer and Diagrams remember separate repositories, and their links disappear without a message.
- Keep the choices separate.
- Name the other plugin's repository when they differ.
- Compare the roots before loading the map.
- Check the links again when either repository changes.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
## Notes

- Fix pass 2 addressed M1 by sharing the live root comparison between the notice and both links. M2 and M3 updated the page and map design comments and the plugin guide for RepositoryRoot.

- Rechecked RR-x-01 after task 053. Both services keep their own requested roots. The explorer already asks contributors again on catalog changes and map replacement. Diagrams only requested a map on first render and compared roots after loading it.
- The standalone host registers only Repo Explorer. Used the repository's Diagrams test host with both plugins and copies of the plain and sample fixtures.
- The first render can precede the cold catalog load. Check the displayed root after rendering and remember it before dispatch so a map update does not request another map.
- Use asynchronous bUnit waits after a singleton Open. A blocking wait can hold the completion thread ahead of the page continuation, as documented in repo-explorer-progress.render.cs.

## Results

Repo Explorer and Diagrams keep independent repository choices. When their roots differ, each page names the other plugin's path and explains how to restore links. Diagrams checks the roots before requesting a type map and refreshes links when either repository changes, including in an open tab. A render during a pending Repo Explorer load hides stale element and source links together.

### Review disposition

Clean after 2 rounds with one general reviewer. All 3 findings are fixed: 1 bug (M1) and 2 nits (M2, M3). None are open or wontfix. Round 2 covered the fix pass (f2b4365) and found nothing new. See [the framework](review/review-framework.md) and `review/round-2/merged.md`.

### How to validate

- Smoke with the Diagrams test host. Playwright verified both notices and refreshed both screenshots on fix pass 2. Open the sample repository's door-parts Lock element and the plain repository in Repo Explorer in separate tabs. Expect both paths in the notices and no link to the other repository. See [Diagrams](evidence/diagrams-page.png) and [Repo Explorer](evidence/repo-explorer-page.png).
- Playwright passed. Switch Repo Explorer to the sample repository. Expect both notices to clear and the open element to link to /repo-explorer/types/door-parts-lock. Open that type, then switch Diagrams to plain and back to sample. Expect its link count in the open type pane to go from one to zero and back to one.
- `./bin/dev build` passed with zero warnings and zero errors after fixing test identifier names and file length on fix pass 2.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.render.cs` passed 15/15 on fix pass 2. Hold the other repository load open and show source. Expect the notice and neither link.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-related-links.render.cs` passed 8/8, including removal and restoration of the diagram link in an open type pane.
- `ganda repo audit --fix` passed 47 checks with zero failures and four notices covering build-code-style, kanban-landed for the active task 057, pull-request-id-token and written-paths.
