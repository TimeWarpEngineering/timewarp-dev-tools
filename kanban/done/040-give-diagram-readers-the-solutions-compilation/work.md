## Goal (implementer restatement)

- Give diagram readers the solution's compilation
- **RR-static-readers-01:** DevTools cannot draw a machine that names a static method from another file, and both org product machines do.
- **Change:** a diagram reader gets one file today. Let it also get the real compilation of the project, which DevTools already loads.
- **Why here:** `IDiagramModelReader` belongs to that repository. This is option (c) of open task 051.
- **Where:** `DT/ramani-source-compilation.cs:105-130` compiles one file and adds empty stand-ins for missing types. `GEN/interpreter/machine-interpreter.arguments.cs:225-247` needs the real method.
- **Fix:** give the readers a real compilation of the project. Open task 051 has the same preferred fix.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- 2026-12-27 implementer, claimed task 040.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T18:06:17Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session d7f2ffda-71cc-4105-bf5a-e074fb7591a4, max-turns 120, artifacts verdict.json — 2026-12-26T18:08:25Z

- Fix pass 2 covers M1 batch and helper-only edits, M2 referenced projects and M3 delete and restore.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T18:11:53Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-26T22:44:53Z

- 2026-12-27 resume verified that only kitchen files changed after 2b242fe. The integration build and seven test runs below cover the same product tree. A merge preview against c0751f0 found no conflicts.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T00:25:04Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Blocked — 2026-12-27T00:30:16Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Blocked — 2026-12-27T00:32:09Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T00:49:32Z

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
- Round 3: Done
## Notes

On resume, PR [#38](https://github.com/TimeWarpEngineering/timewarp-dev-tools/pull/38) passed CI at 994a491. GitHub reports conflicts with master. The implement oracle prohibits merging. A read-only projection against 8452b17 confirms conflicts in diagram-catalog-builder.cs, diagram-workspace.cs, i-diagram-model-reader.cs, the diagrams readme and diagram-catalog.reread.cs. Preserve the workspace batch, declared dependencies, solution redraws and reader error handling from master. Refresh retained compilations before reading the union of affected models and keep both sets of regression tests.

Verified in Ramani that RamaniSourceCompilation emits empty stand-ins and ReadMethodGroup needs an ordinary static IMethodSymbol. This task supplies the DevTools contract. Ramani must adopt it separately. No release.

2026-12-27: Merged origin/master (75801fb) and resolved the five conflicts: `RereadChanges` refreshes the retained compilations first, then re-reads the union of changed files, declared dependents and models in affected projects; folder moves also refresh compiled helpers; this task's tests moved to `diagram-catalog.compilation.cs` for the 500-line limit. `./bin/dev build` passed with 0 warnings, and the 7 covering test files passed (65 tests: compilation 4, reread 10, build 8, plugin 13, sidebar 7, related-links 8, deep-links 15).

The catalog requests compilations only for projects with matching files and shares immutable snapshots across state copies. Linked files use the first owning project. Live edits update all trees in a batch before readers run. Referenced compilations are updated recursively and shared by their dependents. Empty trees retain deleted paths for restoration. Reload for project membership changes.

## Results

Diagram readers can resolve static methods declared in sibling files through SourceFile.Compilation and the matching syntax tree. The existing Read signature and standalone syntax-only constructor remain compatible. Live reload redraws affected models after a batch of edits, including edits to helpers in referenced projects. Restoring a deleted helper restores binding without a manual reload.

No product change: Fix pass 4 traced CS0117 to the Inspector tab migration. PR #69 fixed it on master in ed12263 after both failed CI runs. The merge preview against 4314431 was clean and uses DetailTab.Diff. The task branch retains its matching string API. The audit below also passed in fix pass 4.

### How to validate

- Smoke — check PR #38 CI on the new head against master containing #69.
- Expect — the state project compiles without CS0117 at inspector-view.cs line 56. No product or test files changed since the recorded local build and tests.

- Smoke — run the catalog tests below against the temporary sample repository.
- Expect — the reader resolves Guards.Open on load and Guards.Close after editing both files in model-first order. A helper-only edit repairs an unresolved model. Deleting a referenced helper dims the drawing and restoring it clears the error. Broken edits keep the last good drawing and the watcher reloads a changed file.
- `./bin/dev build` passed with zero warnings on the integrated tree at 2b242fe.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.compilation.cs` passed all 4 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.reread.cs` passed all 10 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.build.cs` passed all 8 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs` passed all 13 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs` passed all 7 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-related-links.render.cs` passed all 8 tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.render.cs` passed all 15 tests.
- `ganda repo audit --fix` passed on resume with 48 checks passed, zero failures and three warnings (build-code-style, pull-request-id-token, written-paths).

### Review

- Round 1 (effort 2, roster `general`), reviewed at f0f9110: 2 bugs and 1 suggestion, all open. Fix pass 2 addresses M1, M2 and M3 with regression coverage.
- The first load meets the card. The round 1 findings were about live reload with the retained compilations: M1 dependent models were not re-read, M2 edits in a referenced project were not seen, M3 a deleted and restored file lost its compilation.
- Round 2 (effort 2, roster `general`), reviewed the fix delta at 5c7276e: M1, M2 and M3 are fixed. One new nit, M4, is `wontfix`.
- M4: after a live edit, a model file linked into two retained projects can be read from the second project instead of the first owner. It needs a second project that also owns a model of its own. The linked `-model.cs` files in timewarp-architecture and timewarp-dev-tools-app do not meet that condition, so the trigger is constructed.
- Round 3 (roster `general`), reviewed the master integration (2b242fe) at 4c22bc9: no new findings. M1, M2 and M3 stay fixed and M4 stays `wontfix`.
- Final counts: bug 2 fixed, suggestion 1 fixed, nit 1 wontfix, 0 open. Disposition: `accepted-exceptions` (M4).
- No build, test, or audit was run by the reviewer in any round. The findings come from reading the code.
- CI risk seen in round 3: PR #38 fails to build because master does. After #67 and #68 merged, `inspector-view.cs:56` on master names `InspectorState.DetailTabDiff`, which #67 removed. This task does not touch that code. Master needs its own fix before this PR can pass.
- Findings: `merged.md` under `review/round-1/`, `review/round-2/` and `review/round-3/` (written by the host).
