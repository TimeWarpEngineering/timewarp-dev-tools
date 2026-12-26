## Session

- Implementation under ganda task work 063 (2026-12-27).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T21:09:10Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session e61bff9b-05f1-4705-95b3-9939dda4ceb2, max-turns 80, artifacts verdict.json — 2026-12-26T21:11:44Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T21:15:11Z

## Goal (implementer restatement)

- Stop copying the map and catalog on every action, and look up the selected type once
- **RR-diagrams-09:** Every page action copies the whole catalog, and in the Repo Explorer the whole map.
- **RR-explorer-ui-11:** A project's pane draws every type it holds, and redraws them on each page action.
- Mark `DiagramCatalogResult`, `CollapsedKinds`, and `RepositoryExplorerResult` `[CloneShared]`. Limit how many types the pane draws only if a timed keystroke is still slow afterwards.
- **Fix:** look the node up once per render and pass it down. Skip rendering the pane when its inputs are unchanged, which becomes possible once the map object is shared (RR-explorer-ui-09). Virtualize the table.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3

- Fix pass 2 addressed M1 by sharing immutable related-link groups and testing a slice with a fake contributor. The test dispatches filter input on the renderer to avoid a stale bUnit handler.
- M2 updated the state and record design comments. M3 added the four missing suite results below.
- Round 2: Done
## Notes

The current state properties lacked CloneShared. The page, contributor request and detail pane each resolved the key, and the project pane flattened every slice on each render. The map and catalog are immutable snapshots and toggling a kind replaces the immutable set.

## Results

State actions now share the catalog, collapsed kinds, repository result and related-link groups. Repo Explorer resolves the selection once per map and key and reuses it for navigation, related links, the tree and the detail pane. Filtering skips unchanged pane renders even when a contributor has supplied links. The full type table stays available because ten local filter keystrokes took 13–33 ms with 177 type rows mounted.

### How to validate

- Smoke — Run `./bin/dev run`, open the [project pane](evidence/repo-explorer-page.png), filter by node, alternate p and Backspace, then follow the [NodePath link](evidence/repo-explorer-detail.png).
- Expect — The tree narrows while the pane retains all 177 rows. Selecting NodePath replaces the project facts with its type, breadcrumbs and location.
- Playwright CLI on local Chromium, 725 types across 11 projects. From the input event to the first animation frame after a tree DOM mutation, in ms, measured 33, 25, 21, 21, 13, 26, 19, 19, 18, 15. Larger repositories were not timed.
- `./bin/dev build` passed with zero warnings and errors after correcting TWA0023 test identifiers.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs` passed 7/7 including catalog and collapsed-set reference checks.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs` passed 9/9 including map identity and unchanged detail render count.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-related-links.render.cs` passed 11/11 including filtering to Invoice while the Orders slice retains its render count.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-matrix.render.cs` passed 5/5 including the Detail link.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs` passed 9/9 including route selection.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-generated.render.cs` passed 13/13 including View source.
- `ganda repo audit --fix` passed 48 checks with zero failures. Advisory warnings remain for build-code-style, pull-request-id-token and the existing _Imports.cs pattern in .editorconfig.

### Review disposition

- Two rounds, effort 1, general reviewer. Disposition: accepted-exceptions, 0 open.
- Fixed: M1 (bug), M2 (nit), M3 (suggestion). Wontfix: M4 (nit), a leftover clone sentence in the Design region of `related-link.cs`; the rationale is in the disposition.
- Files: `review/review-framework.md`, `review/round-2/merged.md` (written by the host), `review/disposition.md`.
