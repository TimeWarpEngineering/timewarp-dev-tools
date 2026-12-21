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

## Notes

- Before the bump `./bin/dev build` gave 0 warnings and 0 errors.
- After the bump (with the beta.25 correction) the build failed on one new diagnostic id, TWA0023 (identifier must end with its type stem). TimeWarp.Build.Tasks 2.0.1-beta.4 now also checks lambda parameters, foreach variables and locals. A survey build with `-p:TreatWarningsAsErrors=false` found 139 sites: 34 under `source/` and 105 under `tests/`. No other id was new.
- `ganda repo fix TWA0023 --dry-run`: "no code fix in the project's analyzer packages; 171 remain" (the 171 include the dev-cli runfiles, which already reported TWA0023 as warnings before the bump and do not treat warnings as errors). So every site in `source/` and `tests/` was hand-fixed by renaming the identifier to end with its type stem. The dev-cli runfile warnings were already there before this change and stay as they were.
