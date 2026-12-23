## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-dev-tools.
- Filter: (all)
- Outdated:
- TimeWarp.Nuru 4.0.0-beta.27 -> 4.0.0-beta.28 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.Amuru 3.0.0-beta.15 -> 3.0.0-beta.17 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.Amuru.Tools 3.0.0-beta.15 -> 3.0.0-beta.17 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.Nuru.DevCli 4.0.0-beta.27 -> 4.0.0-beta.28 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.State 12.0.0-beta.25 -> 12.0.0-beta.26 (library: source/timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj has no PrivateAssets=all)
- TimeWarp.State.Blazor 12.0.0-beta.25 -> 12.0.0-beta.26 (library: source/timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj has no PrivateAssets=all)
- TimeWarp.State.DevTools.Export 12.0.0-beta.25 -> 12.0.0-beta.26 (library: source/timewarp-dev-tools-state/timewarp-dev-tools-state.csproj has no PrivateAssets=all)
- Microsoft.CodeAnalysis.CSharp.Workspaces 5.12.0 -> 5.13.0 (library: source/timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj has no PrivateAssets=all)
- Microsoft.CodeAnalysis.Workspaces.MSBuild 5.12.0 -> 5.13.0 (library: source/timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj has no PrivateAssets=all)
- Aspire.Hosting 17.0.1 -> 17.0.2 (library: source/timewarp-dev-tools-hosting/timewarp-dev-tools-hosting.csproj has no PrivateAssets=all)
- Aspire.Hosting.Dotnet 17.0.1 -> 17.0.2 (library: source/timewarp-dev-tools-hosting/timewarp-dev-tools-hosting.csproj has no PrivateAssets=all)
- TimeWarp.Jaribu 1.0.0-beta.23 -> 1.0.0-beta.25 (dev-only: tests/timewarp-dev-tools-tests/timewarp-dev-tools-tests.csproj)
- TimeWarp.Jaribu.TestingPlatform 1.0.0-beta.23 -> 1.0.0-beta.25 (dev-only: tests/timewarp-dev-tools-tests/timewarp-dev-tools-tests.csproj)
- Microsoft.Playwright 1.65.2 -> 1.66.1 (dev-only: tests/timewarp-dev-tools-tests/timewarp-dev-tools-tests.csproj)
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
- Edit Directory.Packages.props in this repo only.
- Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.8 to 1.0.0-beta.9 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Implemented the dependency refresh for task 035 on 2026-12-23.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-23T03:05:58Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 85fb0027-3001-4b11-a906-40cb7396c1f8, max-turns 80, artifacts verdict.json — 2026-12-23T03:07:26Z

- Ran the seven additional runfiles sequentially for M1. All 43 tests passed without product changes.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-23T03:10:13Z

## Results

Updated all 14 requested library, CLI and test dependency pins and set the product version to 1.0.0-beta.9. Both Aspire 17.0.2 packages request YamlDotNet 18.1.0, which failed restore with NU1903 (GHSA-r5w3-c3gf-w53h). The audit removed an unreferenced transitive pin, so Directory.Packages.props now declares YamlDotNet 18.1.2 directly for hosting only. The test project and standalone runfile inherit the fix.

### How to validate

- Smoke with `./bin/dev build`. Expect a successful restore and build. Passed with 0 warnings and 0 errors after fixing NU1903.
- `ganda repo fix NU1903 --dry-run` reported no analyzer fix and no edits. Restore failed on the affected dependency, so the pin was applied manually.
- `dotnet run --file tests/timewarp-dev-tools-tests/timewarp-dev-tools-hosting.add-timewarp-dev-tools.cs` passed 3/3 with the direct hosting dependency. Expect both run-mode overloads to add the resource and publish mode to omit it.
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-state.actions.cs` passed 3/3 for inspector state updates.
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-state.loop.cs` passed 4/4 for state registration and shared pause behavior.
- `dotnet run --file tests/timewarp-dev-tools-tests/state-plugin.render.cs` passed 4/4 for State plugin rendering and routing.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-generated.render.cs` passed 13/13 for source generation and navigation in an in-memory Roslyn workspace.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs` passed 9/9 for tree rendering in an in-memory workspace.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.build.cs` passed 5/5 for catalog discovery and filtering with the folder loader.
- `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs` passed 5/5 in Chromium. The Playwright browse test picked the restored `sample-repository.slnx` fixture through the standalone host. Its default `SolutionRepositoryLoader` calls `MSBuildWorkspace.OpenSolutionAsync`. Both expected projects appeared.
- Pull request CI runs the full collection through `TimeWarp.Jaribu.TestingPlatform`. The standalone runs use Jaribu directly and leave that integration to CI.
- `ganda repo audit --fix` passed all 46 checks with 0 warnings and 0 failures.

### Review disposition

- Outcome: clean after 2 rounds, effort 1, roster `general` (reviewer-claude).
- Final counts: 0 open, 1 fixed (M1, suggestion), 0 wontfix.
- M1 asked for run-time coverage of the State, Roslyn workspace and Playwright bumps. The fix pass ran seven more test files (43 tests) and recorded them above. It changed no product files.
- `TimeWarp.Jaribu.TestingPlatform` 1.0.0-beta.25 is first exercised by pull request CI.
- Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
