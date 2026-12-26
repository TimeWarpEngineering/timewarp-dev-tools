## Session

- Implementation by Codex in the task 054 claim on 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T19:56:13Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 0c5f09ef-b531-4ed8-8f31-b26d59b73380, max-turns 120, artifacts verdict.json — 2026-12-26T19:59:56Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T20:03:51Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T20:12:23Z

## Goal (implementer restatement)

Make live reload follow folder renames, ignore files outside the solution, and report a failed watcher

- **RR-diagrams-01:** Live reload misses a renamed folder, and then lists its models twice.
- **RR-diagrams-02:** When the file watcher fails, the page still says "Live".
- **RR-diagrams-05:** Live reload adds models that are not in the solution.
- A watcher failure must publish a catalog with a higher version, because the page ignores any other. Setting the message alone does nothing.
- **Fix:** Ask for folder events, remove the entries under the old folder, and read the model files under the new one.
- **Fix:** Publish a catalog with a higher version that carries the warning, including for errors during startup. Reload after an overflow, and queue changes that arrive during the first read. Setting the message and raising `CatalogChanged` is not enough.
- **Fix:** accept a live file only when it sits under the folder of one of `DiagramCatalog.ProjectPaths`. New files in a project still appear.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Fix pass

- M1. Rebuild project paths after solution changes, project moves, additions and removals.
- M2. Skip recursive watching when the root has no .slnx.
- M3. Check the rendered warning and edit a moved file to check for duplicates.
- M4. Document the watcher and project rules in the design notes and plugin readme.
- M6. Keep the watcher and queued repairs after a failed load. Retry on solution or project changes and remove the attribution to another tab.
- M7. Update the Reload design note to describe automatic recovery and manual watcher restarts.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Blocked — open M6, M7
- Round 3: Done
## Notes

The current page delegates version checks to DiagramsState.RefreshCatalogActionSet. It already hides Live and shows LiveReloadMessage when the workspace supplies a newer catalog. The page attributes load failures to Diagrams so an automatic retry does not blame another tab.

## Results

Diagrams now follows renamed folders, removes models at their old paths, and reads new files only under solution project folders. Solution edits and project moves, additions or removals rebuild the project list. The watcher starts only for a root with a .slnx and queues edits during the first read. After an unreadable solution fails to load, the watcher retains queued repairs and retries on the next solution or project change. Watcher failures publish a newer catalog with a warning, and buffer overflow triggers a full reload with a fresh watcher.

[Diagrams warning during a solution conflict](evidence/diagrams-page.png)

### How to validate

- Smoke — Rename a nested model folder and edit the moved file. Rename its project folder and update the .slnx. Copy a model into a sibling folder outside the project and then into the project.
- Expect — Each moved model appears once under its new path. Only the copy inside the project appears. The focused tests also raise watcher errors during startup and after loading to verify warning versions and recovery after overflow. The rendered page must replace Live with the failure reason.
- Smoke — In a temporary sample repository, save conflict markers in the root .slnx, then restore its original contents without pressing Reload.
- Expect — Live disappears and the last view shows a load warning. Restoring the solution clears the warning and brings Live back. Playwright confirmed both transitions with the real solution loader. The standalone `./bin/dev run` host omits Diagrams, so this check used a temporary host with AddDiagrams and no domain readers.
- `./bin/dev build` passed with zero warnings and zero errors after trimming the workspace design notes to meet the 500-line limit.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.reread.cs` passed all ten tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs` passed all seven tests.
- `ganda repo audit --fix` passed 48 checks with no failures and three advisories covering build style enforcement, OIDC permissions and the unmatched _Imports.cs pattern.

### Review disposition

- Round 1 (effort 2, axis general) reviewed 8980329. Result: fix pass needed.
- Open: M1 (bug), M2 (suggestion), M3 (suggestion), M4 (nit).
- Accepted: M5 (suggestion, wontfix). The card fixes the project-folder rule, and no org model is affected today.
- The findings are in `review/round-1/`.
- Round 2 (effort 2, axis general) reviewed 77e3fea. Result: fix pass needed.
- Fixed: M1, M2, M3, M4. Still accepted: M5 (wontfix).
- Open: M6 (bug, an unreadable .slnx stops live reload for good) and M7 (nit, an outdated Design note on Reload).
- The findings are in `review/round-2/`.

- Round 3 (effort 2, axis general) reviewed 5bdd6c4. Outcome: accepted-exceptions, 0 open.
- Final counts: 2 bugs, 2 suggestions and 2 nits fixed (M1, M2, M3, M4, M6, M7). 1 suggestion and 1 nit accepted as wontfix (M5, M8).
- M8 (nit, wontfix): the out-of-date banner names the repository but not why the load failed. The banner is older than this task and the card does not name it. Reload or a new tab shows the reason.
- The framework is `review/review-framework.md` and the last findings are in `review/round-3/`.
