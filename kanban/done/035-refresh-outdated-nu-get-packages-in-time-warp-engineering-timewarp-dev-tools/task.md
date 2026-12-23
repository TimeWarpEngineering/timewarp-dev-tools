# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-dev-tools

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-dev-tools.
Filter: (all)
Outdated:
  TimeWarp.Nuru 4.0.0-beta.27 -> 4.0.0-beta.28 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Amuru 3.0.0-beta.15 -> 3.0.0-beta.17 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Amuru.Tools 3.0.0-beta.15 -> 3.0.0-beta.17 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Nuru.DevCli 4.0.0-beta.27 -> 4.0.0-beta.28 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.State 12.0.0-beta.25 -> 12.0.0-beta.26 (library: source/timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj has no PrivateAssets=all)
  TimeWarp.State.Blazor 12.0.0-beta.25 -> 12.0.0-beta.26 (library: source/timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj has no PrivateAssets=all)
  TimeWarp.State.DevTools.Export 12.0.0-beta.25 -> 12.0.0-beta.26 (library: source/timewarp-dev-tools-state/timewarp-dev-tools-state.csproj has no PrivateAssets=all)
  Microsoft.CodeAnalysis.CSharp.Workspaces 5.12.0 -> 5.13.0 (library: source/timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj has no PrivateAssets=all)
  Microsoft.CodeAnalysis.Workspaces.MSBuild 5.12.0 -> 5.13.0 (library: source/timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj has no PrivateAssets=all)
  Aspire.Hosting 17.0.1 -> 17.0.2 (library: source/timewarp-dev-tools-hosting/timewarp-dev-tools-hosting.csproj has no PrivateAssets=all)
  Aspire.Hosting.Dotnet 17.0.1 -> 17.0.2 (library: source/timewarp-dev-tools-hosting/timewarp-dev-tools-hosting.csproj has no PrivateAssets=all)
  TimeWarp.Jaribu 1.0.0-beta.23 -> 1.0.0-beta.25 (dev-only: tests/timewarp-dev-tools-tests/timewarp-dev-tools-tests.csproj)
  TimeWarp.Jaribu.TestingPlatform 1.0.0-beta.23 -> 1.0.0-beta.25 (dev-only: tests/timewarp-dev-tools-tests/timewarp-dev-tools-tests.csproj)
  Microsoft.Playwright 1.65.2 -> 1.66.1 (dev-only: tests/timewarp-dev-tools-tests/timewarp-dev-tools-tests.csproj)
Bump the dev-only pins in this same task, so one release carries them.
After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
Edit Directory.Packages.props in this repo only.

Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.8 to 1.0.0-beta.9 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Minted by ganda task wave run 20261223T000515Z-1aec6b
- Wave plan: release 1.0.0-beta.9
