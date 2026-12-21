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
