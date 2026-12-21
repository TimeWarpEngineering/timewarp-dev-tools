# Work — task 034

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-dev-tools (filter: TimeWarp*).
- TimeWarp.Terminal 2.0.0-beta.8 -> 2.0.0-beta.9 (dev-only: tools/dev-cli/Directory.Build.props).
- TimeWarp.SourceGenerators 1.0.0-beta.22 -> 1.0.0-beta.23 (dev-only: PrivateAssets=all on Directory.Build.props).
- TimeWarp.Build.Tasks 2.0.1-beta.3 -> 2.0.1-beta.4 (dev-only: PrivateAssets=all on Directory.Build.props).
- TimeWarp.State 12.0.0-beta.23 -> 12.0.0-beta.24 (library: timewarp-dev-tools-shell).
- TimeWarp.State.Blazor 12.0.0-beta.23 -> 12.0.0-beta.24 (library: timewarp-dev-tools-shell).
- TimeWarp.State.DevTools.Export 12.0.0-beta.23 -> 12.0.0-beta.25 (library: timewarp-dev-tools-state).
- TimeWarp.Mediator 15.0.0-beta.12 -> 15.0.0-beta.13 (library: timewarp-dev-tools-host).
- TimeWarp.Mediator.Generators 15.0.0-beta.12 -> 15.0.0-beta.13 (dev-only: PrivateAssets=all on timewarp-dev-tools-host).
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`; apply shipped code fixes with `ganda repo fix <ID>` and commit; hand-fix the rest (never via a fix that deletes text, e.g. TWA0053).
- Edit Directory.Packages.props in this repo only.
- Set <Version> in source/Directory.Build.props from 1.0.0-beta.7 to 1.0.0-beta.8 (suffix -beta.N, never +beta.N). The wave releases it after merge.

## Spec corrections

- Original: `TimeWarp.State 12.0.0-beta.23 -> 12.0.0-beta.24` and `TimeWarp.State.Blazor 12.0.0-beta.23 -> 12.0.0-beta.24`.
  Change: bump both to `12.0.0-beta.25`. `TimeWarp.State.DevTools.Export 12.0.0-beta.25` depends on `TimeWarp.State (>= 12.0.0-beta.25)`, so a beta.24 pin fails restore with NU1605 (package downgrade, warnings as errors). TimeWarp.State and TimeWarp.State.Blazor 12.0.0-beta.25 are published on nuget.org. The goal (refresh the outdated TimeWarp pins) is unchanged.

## Review

- Round 1: Done

## Notes

- Before the bump `./bin/dev build` gave 0 warnings and 0 errors.
- After the bump (with the beta.25 correction) the build failed on one new diagnostic id, TWA0023 (identifier must end with its type stem). TimeWarp.Build.Tasks 2.0.1-beta.4 now also checks lambda parameters, foreach variables and locals. A survey build with `-p:TreatWarningsAsErrors=false` found 139 sites: 34 under `source/` and 105 under `tests/`. No other id was new.
- `ganda repo fix TWA0023 --dry-run`: "no code fix in the project's analyzer packages; 171 remain" (the 171 include the dev-cli runfiles, which already reported TWA0023 as warnings before the bump and do not treat warnings as errors). So every site in `source/` and `tests/` was hand-fixed by renaming the identifier to end with its type stem. The dev-cli runfile warnings were already there before this change and stay as they were.
- Hand fixes: each flagged identifier was renamed to end with its type stem, for example `devtools` to `devToolsBuilder`, `group` to `grouping`, `entry` to `actionLogEntry`, `p` to `devToolsPage`, `parameters` to `componentParameterCollectionBuilder`. A prefix was used where the plain stem would collide with a name already in scope (`candidateTypeDeclaration`, `candidateDotnetProjectResource`, `solutionDiagramEntry`). `repo-explorer-plugin.render.cs` reads the host's `program.cs` as text, so its expected string changed from `devtools.AddRepoExplorer()` to `devToolsBuilder.AddRepoExplorer()`.
- `ganda repo audit --fix` also raised three dev-only pins that it checks: TimeWarp.Nuru and TimeWarp.Nuru.DevCli 4.0.0-beta.26 -> 4.0.0-beta.27, and TimeWarp.Terminal 2.0.0-beta.9 -> 2.0.0-beta.10. Only `tools/dev-cli` references them. That change is committed as audit policy, and `dotnet build tools/dev-cli/dev.cs` compiles at the new pins.

## Results

Refreshes the TimeWarp package pins in `Directory.Packages.props` and sets the package version to 1.0.0-beta.8 for the wave release. Library pins: TimeWarp.State and TimeWarp.State.Blazor 12.0.0-beta.25, TimeWarp.State.DevTools.Export 12.0.0-beta.25, TimeWarp.Mediator 15.0.0-beta.13. Dev-only pins: TimeWarp.Mediator.Generators 15.0.0-beta.13, TimeWarp.SourceGenerators 1.0.0-beta.23, TimeWarp.Build.Tasks 2.0.1-beta.4, TimeWarp.Terminal 2.0.0-beta.10, TimeWarp.Nuru and TimeWarp.Nuru.DevCli 4.0.0-beta.27 (the last two came from `audit --fix`). The task asked for State and State.Blazor at beta.24, but they go to beta.25 because DevTools.Export beta.25 requires State >= beta.25 (see Spec corrections). TimeWarp.Build.Tasks beta.4 extends TWA0023 (identifier must end with its type stem) to lambda parameters, foreach variables and locals. `ganda repo fix TWA0023` has no code fix for it, so the 139 sites in `source/` and `tests/` are renamed by hand. The renames do not change behavior.

Gates:

- `./bin/dev build`: succeeded, 0 warnings, 0 errors (log: before the fix 28 TWA0023 errors; after the renames clean).
- `dotnet build tools/dev-cli/dev.cs`: succeeded at the audit-raised Nuru/Terminal pins.
- Test files (each `dotnet run --file <file>`, run one after another; `./bin/dev test` has no `files` parameter):
  - tests/timewarp-dev-tools-tests/dev-tools-builder.add-plugin.cs: pass
  - tests/timewarp-dev-tools-tests/dev-tools-contract.references.cs: pass
  - tests/timewarp-dev-tools-tests/dev-tools-ingest-cors.cs: pass
  - tests/timewarp-dev-tools-tests/dev-tools-page.navigation.cs: pass
  - tests/timewarp-dev-tools-tests/dev-tools-shell.test-host.cs: pass
  - tests/timewarp-dev-tools-tests/diagram-catalog.build.cs: pass
  - tests/timewarp-dev-tools-tests/diagrams-deep-links.render.cs: pass
  - tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs: pass
  - tests/timewarp-dev-tools-tests/diagrams-related-links.render.cs: pass
  - tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs: pass
  - tests/timewarp-dev-tools-tests/inspector-log.entries.cs: pass
  - tests/timewarp-dev-tools-tests/inspector-state.actions.cs: pass
  - tests/timewarp-dev-tools-tests/inspector-state.loop.cs: pass
  - tests/timewarp-dev-tools-tests/inspector-view.create.cs: pass
  - tests/timewarp-dev-tools-tests/manifest-ingest-endpoint.cs: pass
  - tests/timewarp-dev-tools-tests/plugin-host.error-boundary.cs: pass
  - tests/timewarp-dev-tools-tests/repo-explorer-generated.render.cs: pass
  - tests/timewarp-dev-tools-tests/repo-explorer-jump.render.cs: pass
  - tests/timewarp-dev-tools-tests/repo-explorer-keyboard.render.cs: pass
  - tests/timewarp-dev-tools-tests/repo-explorer-matrix.render.cs: pass
  - tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs: pass (14), after the expected `program.cs` text was updated for the renamed lambda parameter
  - tests/timewarp-dev-tools-tests/repo-explorer-progress.render.cs: pass
  - tests/timewarp-dev-tools-tests/repo-explorer-recent.render.cs: pass
  - tests/timewarp-dev-tools-tests/repo-explorer-related-links.render.cs: pass
  - tests/timewarp-dev-tools-tests/repo-explorer-route-tree.render.cs: pass
  - tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs: pass
  - tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs: pass
  - tests/timewarp-dev-tools-tests/repo-explorer.references.cs: pass
  - tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs: pass
  - tests/timewarp-dev-tools-tests/state-diff.compare.cs: pass
  - tests/timewarp-dev-tools-tests/state-plugin.render.cs: pass
  - tests/timewarp-dev-tools-tests/state-tree.parse.cs: pass
  - tests/timewarp-dev-tools-tests/timewarp-dev-tools-hosting.add-timewarp-dev-tools.cs: pass
  - tests/timewarp-dev-tools-diagrams-test-host/program.cs and tests/timewarp-dev-tools-diagrams-test-providers/fake-state-machine-reader.cs: not standalone runfiles (no `#if !JARIBU_MULTI` guard); compiled by `./bin/dev build`, CI runs them.
- `ganda repo audit --fix`: 47 passed, 0 failed, 0 warnings. The first run raised the Nuru/Terminal dev-only pins (committed); the rerun changed nothing.

### How to validate

- Smoke: `./bin/dev build`.
- Expect: the build succeeds with 0 warnings and 0 errors at the new pins (no NU1605, no TWA0023).
- Smoke: `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs` and `dotnet run --file tests/timewarp-dev-tools-tests/inspector-log.entries.cs`.
- Expect: every test passes.
- Smoke: `grep -n '<Version>' source/Directory.Build.props`.
- Expect: `1.0.0-beta.8`.

### Review disposition

Round 1, effort 2, roster general, reviewed `3c4a6f9f6e31cc2e7b14f61277bca7d23b798750`. Findings: none. Counts: bug 0, suggestion 0, nit 0. Disposition: clean. Paths: `review/review-framework.md`; the host writes `review/round-1/` from the review answer. The goal restatement matches the task. State and State.Blazor at 12.0.0-beta.25 are the recorded spec correction: Export 12.0.0-beta.25 depends on State >= 12.0.0-beta.25 (nuspec), and State.Blazor 12.0.0-beta.25 is the matching pin. The Nuru and Terminal pins past the wave list are the committed `ganda repo audit --fix` result.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 24ba48b6-c095-478b-b1ed-9321a2d1e700, max-turns 500, Done — 2026-12-21T19:54:45Z
- Review oracle: round 1, general, effort 2, grok 4.7, 2026-12-22. Disposition clean. No product edits.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a29a2c-2b8a-7640-b6fc-b5271817723f, max-turns 120, artifacts verdict.json — 2026-12-21T20:00:10Z
