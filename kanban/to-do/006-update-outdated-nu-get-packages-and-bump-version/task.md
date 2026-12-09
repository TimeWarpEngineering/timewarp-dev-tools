# Update outdated NuGet packages and bump version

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

- [ ] Update the 19 packages (central versions and `tools/dev-cli` props)
- [ ] `ganda nuget outdated` reports nothing outdated
- [ ] Bump the repo version in both `Directory.Build.props` files
- [ ] `./bin/dev build` passes
- [ ] `./bin/dev test` passes
- [ ] `ganda repo audit` passes

## Session

- Created: d00772af-5ceb-421b-86c2-026d6d0d95f2 (2026-12-09)

## Notes

Seven of the packages are library references that flow to consumers (Aspire x2, FluentUI x2,
TimeWarp.Mediator, TimeWarp.State, TimeWarp.State.Blazor). The rest are dev-only.
