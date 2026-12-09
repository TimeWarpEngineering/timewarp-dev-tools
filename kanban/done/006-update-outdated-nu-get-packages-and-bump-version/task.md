# Update outdated NuGet packages and bump version

## Goal (implementer restatement)

Nineteen of the twenty-three NuGet pins are behind the newest version on the same line.
I will move each one to the version `ganda nuget outdated` names at implementation time:
prerelease packages stay on the newer prerelease, and stable packages stay on the newer
stable. I will not drop a beta back to an older stable. The four packages that are already
current stay put.

In the same change I will raise this repo's own package version from `1.0.0-beta.1` to the
next beta, `1.0.0-beta.2`, in both `source/Directory.Build.props` and
`tools/dev-cli/source/Directory.Build.props`. That version is ahead of the last release,
`v1.0.0-beta.1`. The point of the bump is so the updated dependencies can be released later.
I will not cut that release here.

The audit pass removes the CS1591 severity downgrade. TimeWarp.SourceGenerators TWA0053
rejects a member XML comment, and that comment is the only text CS1591 accepts, so the
product projects stop generating a documentation file. No new suppression replaces it.
The public contract stays in the package readmes and `documentation/writing-a-plugin.md`.

The CI pass compiles `tools/dev-cli/dev.cs` before the pipeline starts. TimeWarp.Nuru.DevCli
`4.0.0-beta.21` names `PackagesArtifactOutcome` members `PackagesArtifactStatus` and
`RunArtifact`. The release download step still read `Status` and `Artifact`, so that
compile failed and the workflow command never ran. This pass uses the new member names.

Acceptance criteria:

- Every package `ganda nuget outdated` marks outdated is on the version that report names.
- A second `ganda nuget outdated` run reports nothing outdated.
- Both `Directory.Build.props` files say `1.0.0-beta.2`, and `./bin/dev check-version` accepts it as unpublished.
- `./bin/dev build` succeeds, and any build, analyzer, or test failure the updates cause is fixed.
- The test files that cover the updated code pass. `./bin/dev deps check` runs when this repo's dev CLI has that command.
- No NuGet release is published from this task.

## Description

`ganda nuget outdated` on 2026-12-09 reported 19 of 23 packages behind (17 patch, 2 minor).
Bring every one to the latest version on its current line, and bump this repo's package
version in the same pull request so the updated dependencies can be released.

## Requirements

Update to the version `ganda nuget outdated` reports at implementation time. On 2026-12-09:

| Package | From | To |
|---|---|---|
| Aspire.Hosting | 17.0.0 | 17.0.1 |
| Aspire.Hosting.Dotnet | 17.0.0 | 17.0.1 |
| Microsoft.AspNetCore.TestHost | 11.0.0 | 11.0.1 |
| Microsoft.FluentUI.AspNetCore.Components | 5.0.1 | 5.1.0 |
| Microsoft.FluentUI.AspNetCore.Components.Icons | 5.0.1 | 5.1.0 |
| Microsoft.Playwright | 1.65.1 | 1.65.2 |
| TimeWarp.Amuru | 3.0.0-beta.10 | 3.0.0-beta.12 |
| TimeWarp.Amuru.Tools | 3.0.0-beta.10 | 3.0.0-beta.12 |
| TimeWarp.Build.Tasks | 2.0.1-beta.1 | 2.0.1-beta.3 |
| TimeWarp.Jaribu | 1.0.0-beta.18 | 1.0.0-beta.20 |
| TimeWarp.Jaribu.TestingPlatform | 1.0.0-beta.18 | 1.0.0-beta.20 |
| TimeWarp.Mediator | 15.0.0-beta.10 | 15.0.0-beta.12 |
| TimeWarp.Mediator.Generators | 15.0.0-beta.10 | 15.0.0-beta.12 |
| TimeWarp.Nuru | 4.0.0-beta.17 | 4.0.0-beta.21 |
| TimeWarp.Nuru.DevCli | 4.0.0-beta.17 | 4.0.0-beta.21 |
| TimeWarp.SourceGenerators | 1.0.0-beta.17 | 1.0.0-beta.22 |
| TimeWarp.State | 12.0.0-beta.19 | 12.0.0-beta.22 |
| TimeWarp.State.Blazor | 12.0.0-beta.19 | 12.0.0-beta.22 |
| TimeWarp.Terminal | 2.0.0-beta.2 | 2.0.0-beta.8 |

- Stay on the current line: prerelease packages move to the newer prerelease, stable packages to
  the newer stable. Do not downgrade a beta to an older stable.
- Bump this repo's version from `1.0.0-beta.1` to the next beta in both
  `source/Directory.Build.props` and `tools/dev-cli/source/Directory.Build.props`. The new
  version must be greater than the last release (`dev check-version` / `gh release list`).
- Fix any build errors, analyzer errors, or test failures the updates cause.
- Do not cut a release. That waits for an explicit ask.

## Checklist

- [x] Update the 19 packages (central versions and `tools/dev-cli` props)
- [x] `ganda nuget outdated` reports nothing outdated
- [x] Bump the repo version in both `Directory.Build.props` files
- [x] `./bin/dev build` passes
- [ ] `./bin/dev test` passes
- [ ] `ganda repo audit` passes
- [x] Remove the CS1591 severity downgrade without adding a suppression

## Session

- Created: d00772af-5ceb-421b-86c2-026d6d0d95f2 (2026-12-09)
- Implementation: 01a25b59-4fbb-7103-afea-44f7faeeb429 (2026-12-09)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25b59-4fbb-7103-afea-44f7faeeb429, max-turns 500, Done — 2026-12-09T15:33:26Z
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25b70-29bd-7ef2-823d-ab3b64eabf94, max-turns 500, Done — 2026-12-09T15:38:01Z
- Review oracle: tw-implementation-review round 1, general reviewer, effort 3, Claude Opus 5.5 (claude-opus-5-5), turn cap 200, disposition clean — 2026-12-09
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 14b94652-d478-4a4e-aebc-741346593bb8, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-09T15:40:53Z
- Audit-fix oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 01a25b78-0620-7ff0-b49e-2e8ef5053b93 — 2026-12-09
- CI-fix oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25b81-5833-7dc2-ab05-a6b1140a1595 — 2026-12-09

## Review

- Round 1: Done

## Notes

Seven of the packages are library references that flow to consumers (Aspire x2, FluentUI x2,
TimeWarp.Mediator, TimeWarp.State, TimeWarp.State.Blazor). The rest are dev-only.

## Results

Nineteen NuGet pins move to the newest version on the same line, and this repo's packages move from `1.0.0-beta.1` to `1.0.0-beta.2` so those dependencies can be released later. The CI runfile compiles again: TimeWarp.Nuru.DevCli `4.0.0-beta.21` names `PackagesArtifactOutcome` members `PackagesArtifactStatus` and `RunArtifact`, and the release download step reads those names. TWA0023 and TWA0053 on the dev CLI stay warnings and do not fail `dotnet run --file`. TimeWarp.SourceGenerators `1.0.0-beta.22` rejects member XML docs and identifiers that do not end with the type stem, so the public contract uses those names: `RootComponentType`, `DefaultDevToolsPlugin`, `ServiceCollection`, `DevToolsPlugin` on the plugin context, and `ActiveThemeMode` on the shell state. Overrides of the empty plugin hooks call the base method. Product projects leave `GenerateDocumentationFile` off, so the compiler does not require a member summary that TWA0053 would reject. The package readmes and `documentation/writing-a-plugin.md` carry the public contract. No release was cut. Screenshots after the rename, shell version `1.0.0-beta.2`, theme switch reading Theme: System: [evidence/page.png](evidence/page.png) (route `/`), [evidence/plugin-id.png](evidence/plugin-id.png) (route `/{PluginId}`, opened as `/about`), [evidence/plugin-id-sub-path-nonfile.png](evidence/plugin-id-sub-path-nonfile.png) (route `/{PluginId}/{*SubPath:nonfile}`, opened as `/about/details`), [evidence/plugin-host.png](evidence/plugin-host.png) (plugin host on `/`), [evidence/theme-switch.png](evidence/theme-switch.png) (theme switch on `/`), and [evidence/root.png](evidence/root.png) (route `/`).

### How to validate

Smoke: from the repo root, `./bin/dev run`, then open http://localhost:5290/.

Expect: the page title is About · TimeWarp DevTools, the header reads TimeWarp DevTools, the theme switch reads Theme: System, and the About table lists the about plugin at shell version `1.0.0-beta.2`. `GET /_devtools/plugins` returns that same shell version. `./bin/dev check-version` reports source `1.0.0-beta.2`, one prerelease increment ahead of `v1.0.0-beta.1`. `ganda nuget outdated` reports every pin up to date.

- `./bin/dev build`: succeeded, 0 Warning(s), 0 Error(s). Re-run after removing the CS1591 severity downgrade and setting `GenerateDocumentationFile` to false. Re-run after the `PackagesArtifactOutcome` member rename: succeeded, 0 Warning(s), 0 Error(s).
- `dotnet run --file tools/dev-cli/dev.cs -- --help`: exit 0. The three CS1061 errors (`Status` and `Artifact` on `PackagesArtifactOutcome`) are gone. TWA0023 and TWA0053 still print as warnings. No test file covers the dev CLI release download step.
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-builder.add-plugin.cs`: Total 11, Passed 11.
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-contract.references.cs`: Total 2, Passed 2.
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-page.navigation.cs`: Total 5, Passed 5.
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-shell.test-host.cs`: Total 7, Passed 7.
- `dotnet run --file tests/timewarp-dev-tools-tests/plugin-host.error-boundary.cs`: Total 3, Passed 3.
- `dotnet run --file tests/timewarp-dev-tools-tests/timewarp-dev-tools-hosting.add-timewarp-dev-tools.cs`: Total 3, Passed 3.
- `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs`: Total 2, Passed 2.
- `./bin/dev test` (no file argument): not run; CI runs the full suite. The checklist box stays open. `./bin/dev test` does not accept file arguments, so the runfiles above are the same run.
- `./bin/dev deps check`: not run. This CLI has no `deps` command (`build`, `pack`, `run`, `test`, `verify-samples`, `workflow`, `audit`, `benchmark`, `check-version`, `clean`, `release`, `self-install`).
- `./bin/dev check-version`: Version in source `1.0.0-beta.2`, latest NuGet `1.0.0-beta.1`, one prerelease increment ahead, safe to release.
- `ganda nuget outdated`: all 23 packages up to date.
- `ganda repo audit`: not run. The host audit step audits the pushed head.

Breaking for consumers: `1.0.0-beta.2` renames public contract members, `DevToolsPlugin.RootComponent` to `RootComponentType`, `IDevToolsBuilder.Services` to `ServiceCollection`, `IDevToolsPluginRegistry.Default` to `DefaultDevToolsPlugin`, `DevToolsPluginContext.Plugin` to `DevToolsPlugin`, and `ShellState.Theme` to `ActiveThemeMode`, plus parameter names. The org consumer is timewarp-ganda (pins `1.0.0-beta.1`): `source/timewarp-ganda-board-plugin/board-plugin.cs` and `source/timewarp-ganda-intake-plugin/intake-plugin.cs` override `RootComponent` and need the rename when ganda bumps.

### Review disposition

- Rounds: 1. Roster: general, effort 3 (review oracle, Claude Opus 5.5).
- Final counts: bug 0, suggestion 0, nit 1 fixed (M1, breaking renames and the timewarp-ganda consumer were not named; recorded above). Open 0, wontfix 0.
- Disposition: clean.
- Evidence viewed: `evidence/page.png`, `evidence/plugin-id.png`, `evidence/plugin-id-sub-path-nonfile.png`, `evidence/plugin-host.png`, `evidence/theme-switch.png`.
- Paths: [review/review-framework.md](review/review-framework.md), [review/round-1/merged.md](review/round-1/merged.md), [review/disposition.md](review/disposition.md).
