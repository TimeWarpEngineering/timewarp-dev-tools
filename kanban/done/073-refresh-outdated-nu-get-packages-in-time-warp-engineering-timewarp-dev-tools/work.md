## Session

- Implementation: Codex, task 073, wave 20261227T201055Z-924303
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T21:30:40Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 098c744b-d1ec-4d72-936c-9d00de0fdd7f, max-turns 80, artifacts verdict.json — 2026-12-27T21:33:20Z

## Goal (implementer restatement)

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-dev-tools.
Filter: TimeWarp.*
Outdated:
- TimeWarp.Amuru 3.0.0-beta.18 -> 3.0.0-beta.19 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.Amuru.Tools 3.0.0-beta.18 -> 3.0.0-beta.19 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.Terminal 2.0.0-beta.10 -> 2.0.0-beta.11 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.SourceGenerators 1.0.0-beta.23 -> 1.0.0-beta.24 (dev-only: PrivateAssets=all on Directory.Build.props)
Every outdated pin is dev-only. Bump them.
Do not change <Version> in source/Directory.Build.props: the wave merges this task and does not release this repo.
After the bump, build.
Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`.
When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff.
Hand-fix only the ids it reports with no code fix and the sites it leaves.
Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
Edit Directory.Packages.props in this repo only.

## Review

- Round 1: Done

## Notes

- Committed the four pins in 93abd8a before migrating callers. The browser test helper and dev run both use DotNet.Run. The new target emits the same --project argument. Restore and Build still use WithProject.
- `ganda repo fix CS1061 --dry-run` proposed zero changes. Updated both run targets by hand.
- `ganda repo fix CS1503 --dry-run --path tools/dev-cli` found no code fix. Passed the numeric workflow run ID directly to Download.
- The CLI's TWA0023 and TWA0053 warnings predate this wave (task 031). No suppressions changed.

## Results

Updated the development dependencies Amuru and Amuru.Tools to 3.0.0-beta.19, Terminal to 2.0.0-beta.11 and SourceGenerators to 1.0.0-beta.24. Adapted the CLI and browser test host to Amuru's project targets and numeric workflow run IDs. The package version is unchanged.

### How to validate

Smoke by installing the CLI, building and running the browser suites below sequentially. Expect each host to start on its assigned port and all 40 tests to pass. The release download path was compiled only.

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed after fixing CS1503.
- `./bin/dev build` passed with zero warnings and errors after fixing CS1061.
- BrowserHost is a support class without a standalone guard. The CLI test command takes no files. No test references RunCommand or the release download helper directly.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.browser.cs` passed (7 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-host.browser.cs` passed (7 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-layout.browser.cs` passed (3 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-deep-links.browser.cs` passed (5 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.browser.cs` passed (2 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-large-tree.browser.cs` passed (2 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-layout.browser.cs` passed (4 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-matrix.browser.cs` passed (2 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-related-links.browser.cs` passed (3 tests).
- `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs` passed (5 tests).
- `ganda repo audit --fix` passed with 48 checks, zero failures and three warnings (build-code-style, pull-request-id-token, written-paths). No files changed.

### Review disposition

- Round 1, effort 1, roster `general`, reviewed at 910c222.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: clean.
- Checked against the decompiled beta.18 and beta.19 Amuru packages: `RunTarget.Project` still emits `--project`, and `Download(long)` still emits the same run ID argument.
- One targeted probe outside the repository: beta.19 adds `CommandOutput.NotFound`, which could have bypassed the release gate's `Win32Exception` handler for a missing `gh`. With `gh` off the PATH, beta.18 and beta.19 both still throw, so the handler works.
- Files: `review/review-framework.md`, `review/round-1/`.
