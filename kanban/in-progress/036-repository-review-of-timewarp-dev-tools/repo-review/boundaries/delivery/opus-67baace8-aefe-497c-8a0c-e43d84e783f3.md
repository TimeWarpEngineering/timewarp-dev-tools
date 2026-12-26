# Boundary review: `delivery`

- Reviewer: claude-opus-5-6 / 67baace8-aefe-497c-8a0c-e43d84e783f3, 2026-12-23
- Boundary: `tools/`, `.github/`, `msbuild/`, `.tools/`, `.vscode/`, `assets/`, `documentation/`, `skills/`,
  `source/Directory.Build.props`, and every root file (40 files)
- Snapshot: reviewed revision in `scope.md`; the source checkout was clean
- Independence: the inventory and the five earlier boundaries were reviewed by the same model in other sessions. I
  had read the findings index, the end of the `explorer-ui` file, and the `shell` file before writing this one.

No repository build, test, or audit was run. One targeted check ran in a scratch project under `/tmp`, for
RR-delivery-03. Recorded CI logs, the published `1.0.0-beta.9` packages, the .NET release metadata, and the wave
records under `~/.timewarp/ganda/waves/` were read as evidence. The shared CLI code was read from the
`TimeWarp.Nuru.DevCli` 4.0.0-beta.28 package, and sibling repositories at their `master` checkouts.

Findings are in impact order: four Violations, then eight Opportunities.

## RR-delivery-01

**Violation.** CI still builds, tests, and packs with a .NET 11 release candidate, six weeks after .NET 11 shipped.

- **Location:** `.github/workflows/workflow.yml:118,123`; `source/Directory.Build.props:19`
- **Intent:** the workflow's own comment limits the setting: ".NET 11 is at RC until GA, so the preview quality is
  needed to resolve it."
- **Trigger (produced):** every CI run. `dotnet-quality: 'preview'` makes the installer pick the newest preview build.
- **Impact:** published packages are compiled and tested with SDK `11.0.100-rc.3`. .NET 11.0.0 shipped on 2026-11-10
  and 11.0.1 on 2026-12-08. Developers here use 11.0.101, so local and CI results come from different compilers
  and runtimes, and CI misses the servicing fixes.
- **Evidence:** the logs of the `master` runs that produced beta.5 (48824136240), beta.8 (50887550538), and beta.9
  (51235996498) all say "Installed version is 11.0.100-rc.3.26522.148". Dates come from the .NET 11 `releases.json`.
  `SuppressNETCoreSdkPreviewMessage` turns off the SDK's own notice about this.
- **Fix:** delete the `dotnet-quality` line and its comment, and delete `SuppressNETCoreSdkPreviewMessage` here and in
  `tests/Directory.Build.props`. The line comes from ganda's baseline template
  (`templates/repo-baseline/github/workflows/workflow.yml.template:82`), so fix it there too. Seven other org
  repositories still carry it.
- **Recurrence:** a proposed `ganda repo audit` check that rejects `dotnet-quality: preview` when the requested
  channel has a stable release.

## RR-delivery-02

**Violation.** A merge that changes only an unlisted path starts no CI run on `master`, and the next release is refused.

- **Location:** `.github/workflows/workflow.yml:12-33`
- **Intent:** the comment says "A kanban-only push to master or main does not rebuild". The filter is an allow list, so
  it also skips every path nobody listed. `dev release` lets only `kanban/` commits go without a run
  (`release-guard.cs`, Design, in the DevCli package).
- **Trigger (produced):** task 032 merged as `d99b5e4` and changed only `.timewarp/`, `.tools/`, and `kanban/`.
- **Impact:** version `1.0.0-beta.7` was never published. The wave parked task 033 with "Release 1.0.0-beta.7 refused:
  … Commit d99b5e4… changes .timewarp/ganda.jsonc (and 3 more), outside kanban/ … no workflow.yml run was found". The
  next wave moved on to beta.8, and NuGet lists beta.6 followed by beta.8. The refusal's advice to wait for CI cannot
  work, because no run was started.
- **Same gap:** `.editorconfig`, `assets/logo.png` (packed into every package), `readme.md`, `glossary.md`,
  `documentation/`, `.gitignore`, and `.vscode/`.
- **Fix:** replace the `paths` list with `paths-ignore: ['kanban/**']`. The filter then matches the release guard's
  one exemption, and 17 list entries go away. The cost is one CI run, about five minutes, for a merge that changes only
  documents. The list names `install-ganda.cs` and `nuget.config`, which do not exist here.
- **Recurrence:** a proposed `ganda repo audit` check that the push filter excludes only what the release guard exempts.

## RR-delivery-03

**Violation.** `dev build --clean` cleans the Debug output and then builds Release.

- **Location:** `tools/dev-cli/endpoints/build-command.cs:65-68,76-80`
- **Trigger (produced by the option):** `./bin/dev build --clean`.
- **Impact:** old Release output stays in place, so the build is incremental. The option exists to rule that out.
- **Evidence:** `BuildAsync` passes `WithConfiguration("Release")` and `CleanAsync` passes none. Amuru's
  `DotNetCleanBuilder` adds a configuration only when one is set, and `dotnet clean` defaults to Debug. In a scratch
  project, `bin/Release/net11.0/c.dll` was still there after a plain `dotnet clean`.
- **Fix:** delete the private clean step and call `CleanCommand.Handler`, as `workflow-command.cs:124` does. It removes
  the `bin` and `obj` folders. Or delete the option, since `dev clean` exists.
- **Recurrence:** one clean implementation, in the shared package.

## RR-delivery-04

**Violation.** `verify-samples` reports success without checking anything.

- **Location:** `tools/dev-cli/endpoints/verify-samples-command.cs:22-28`
- **Trigger (produced):** `./bin/dev verify-samples`.
- **Impact:** it prints "Samples verified successfully!" and exits 0. The body is a `TODO`, and the repository has no
  `samples/` folder. Nothing in CI calls it, so the harm is limited to a person or agent who trusts the output.
- **Why it exists:** `ganda repo audit` requires the command name (`dev-cli-capabilities-check.cs:20-28` in
  timewarp-ganda). Four other org repositories have the same `TODO` stub.
- **Fix:** delete the command, and have the audit require it only where `samples/` exists. Until then, print
  "No samples in this repository".
- **Recurrence:** the audit condition above.

## RR-delivery-05

**Opportunity.** The release pipeline is copied by hand into twelve repositories and has no test here.

- **Location:** `tools/dev-cli/endpoints/workflow-release-command.cs:1-262`; `workflow-release-steps.cs:1-298`
- **Evidence:** `CheckTagPinAsync` appears in the dev CLIs of twelve org repositories. The Contracts copy of the
  steps file has the same 298 lines, and the differences found are names and one comment. The decisions
  (tag, run order, artifact choice, package set) already live in `TimeWarp.Nuru.DevCli`; only the git, gh, and push steps are copied.
- **Trigger (produced):** a rename in the shared package broke this copy and turned CI red. Commit `55ff456` is
  "read the renamed PackagesArtifactOutcome members".
- **Impact:** a fix to a release gate needs twelve edits. The copies have drifted in file layout and naming.
- **Fix:** move the release steps into `TimeWarp.Nuru.DevCli` beside `release` and `check-version`, and delete these
  560 lines. This repository keeps its pull request steps.
- **Recurrence:** one owner, with its tests in the Nuru repository.

## RR-delivery-06

**Opportunity.** `tools/dev-cli/source/Directory.Build.props` does nothing and holds a second version number.

- **Location:** `tools/dev-cli/source/Directory.Build.props:1-20`
- **Evidence:** it is the only file in its folder, and MSBuild applies such a file only to projects at or below it.
  `PropsVersionReader` reads `source/Directory.Build.props` from the repository root. The file says `1.0.0-beta.5`
  while the packages are at beta.9.
- **Trigger (produced):** tasks 006, 008, 010, and 013 each edited it as part of a version bump, and later bumps did not.
- **Impact:** wasted edits, and a wrong version for anyone who searches for it. Twelve other org repositories have the
  same folder.
- **Fix:** delete the file.
- **Recurrence:** none needed once it is gone.

## RR-delivery-07

**Opportunity.** Six leftover files from automated CI repairs are tracked at the root.

- **Location:** `oracle-ci-fix-1-20261209t155212966z.prompt.md`, `oracle-ci-fix-1-20261211t075354199z.prompt.md`,
  `oracle-ci-fix-1-20261214t004248887z.prompt.md`, `oracle-ci-fix-1-20261214t015813933z.prompt.md`,
  `oracle-ci-fix-2-20261214t020313556z.prompt.md`, `read-oracle-logs.txt`; `.gitignore:438`
- **Evidence:** each prompt holds instructions to an agent plus a CI log excerpt. `read-oracle-logs.txt` lists five log
  names. All six arrived in commits titled "apply ganda repo audit fixes". `.gitignore` covers `oracle-*.log` but not
  the prompts.
- **Trigger (produced):** a walk writes the prompt into the worktree, and the next broad commit picks it up.
- **Impact:** noise at the root, and stale instructions ("Commit and push the fix") that an agent may read as current.
  At least seven other org repositories track the same kind of file.
- **Fix:** delete the six files. In ganda, write the prompt under the walk folder, outside the worktree.
- **Recurrence:** that ganda change. An ignore rule for `oracle-*.prompt.md` helps until it lands.

## RR-delivery-08

**Opportunity.** The dev CLI compiles with 65 analyzer warnings in every CI run.

- **Location:** `tools/dev-cli/Directory.Build.props:4-24`; `tools/dev-cli/endpoints/`; `tools/dev-cli/dev.cs`
- **Evidence:** run 51235996498 prints 47 TWA0023 and 18 TWA0053 warnings, all from `tools/dev-cli`. Product and test
  projects treat warnings as errors, and the dev CLI does not. It is outside the solution, so `dev build` never shows them.
- **Trigger (produced):** the CI failure of 2026-12-09. The excerpt handed to the repair agent has 37 of these warnings
  and no compiler error line (`oracle-ci-fix-1-20261209t155212966z.prompt.md`).
- **Impact:** real errors are hard to find, and the naming and comment rules are not enforced in 1,300 lines.
- **Fix:** rename the identifiers, fix the comments, and set `TreatWarningsAsErrors` as the dev CLIs of
  timewarp-amuru and Roslynk do. RR-delivery-05 first removes 27 of the 65.
- **Recurrence:** `TreatWarningsAsErrors`.

## RR-delivery-09

**Opportunity.** The published packages carry no debug symbols.

- **Location:** `source/Directory.Build.props:23-32`
- **Evidence:** none of the six beta.9 packages contains a `.pdb`, and the build publishes no symbol package. Several
  sibling repositories, among them Nuru and State, set `DebugType` or a symbol option.
- **Trigger (produced):** a plugin or the shell throws in a host that uses the packages, such as timewarp-ganda's.
- **Impact:** stack frames from these packages have no file or line, and a debugger cannot step into them. The assembly
  still names a build path on the CI machine.
- **Fix:** add `<DebugType>embedded</DebugType>`. The SDK then adds source links by default; confirm that on one pack.
- **Recurrence:** a `.pdb` check does not apply to embedded symbols. A proposed audit check on the property would.

## RR-delivery-10

**Opportunity.** The workflow repeats the break-glass condition four times and passes the key as an argument.

- **Location:** `.github/workflows/workflow.yml:132,147,149-155,158,167`;
  `tools/dev-cli/endpoints/workflow-release-steps.cs:219`
- **Evidence:** the three-part test for a confirmed manual release appears on four lines. The run step has three branches
  that differ only in `--mode release` and `--api-key`. `PushPackagesAsync` already falls back to `NUGET_API_KEY`.
- **Trigger:** a change to the confirmation rule that misses one copy. This has not happened.
- **Impact:** a missed copy could upload a rebuilt package set or skip the login.
- **Fix:** define the condition once as a job-level `env` value and read that in each `if`. Set `NUGET_API_KEY` in the
  step's `env`, then delete the `--api-key` option and the branches it needs. The file follows ganda's baseline
  template, so change it there.
- **Recurrence:** one definition.

## RR-delivery-11

**Opportunity.** One project's package reference is hidden in the central version file.

- **Location:** `Directory.Packages.props:27-30`
- **Evidence:** the file adds `YamlDotNet` to `timewarp-dev-tools-hosting` by matching the project name.
  `timewarp-dev-tools-hosting.csproj` does not mention it. The published package does depend on it, so consumers get
  the fixed version; that part works.
- **Trigger:** a rename of the project, which would drop the security override silently. This has not happened.
- **Impact:** a reader of the project file misses a published dependency, and the condition can fail without an error.
- **Fix:** add a `PackageVersion` for 18.1.2 here and a plain `PackageReference` in the Hosting project, with the
  advisory comment. Delete both when Aspire ships a fixed version.
- **Recurrence:** none proposed.

## RR-delivery-12

**Opportunity (documentation drift).** Several documents and comments describe an earlier state.

- **Locations and corrections:**
  - `readme.md:42-45` and `documentation/writing-a-plugin.md:171-173` say timewarp-architecture task 595 "adds" the
    template host, and that the old State app and hosting packages stay until it composes `TimeWarp.DevTools.State`.
    Task 595 is done and that host calls `AddState()`. The readme also says task 422 registers the run graph there; it is
    archived, and the host does not register it.
  - `documentation/writing-a-plugin.md:119-121` does not say that the shell registers the plugin assembly's states
    (`P-shell/dev-tools-application-extensions.cs:45-52`). The `shell` review found that both ganda plugins repeat that call.
  - `tools/dev-cli/endpoints/workflow-command.cs:7` lists four packages; six are packed. Line 22 names
    `.timewarp/dev.jsonc`, which is now the last fallback after `.tools/timewarp/dev-cli/dev.jsonc`.
  - `tools/dev-cli/global-usings.cs:19` points to a Design note in `dev.cs` that is not there.
- **Trigger:** a reader follows one of them.
- **Impact:** small. The first item hides that the retirement of the old State packages is no longer blocked by the
  template host. The guide states a second condition, that the inspected app still reaches an inspector; it was not checked.
- **Fix:** edit the text. Remove the package list from the Design region, because the command prints the real set.
- **Recurrence:** none proposed.

## Intended rules in this boundary

No rule from `architecture.md` is broken here. The dev CLI references only Nuru, Amuru, and Terminal packages. I4 and
I6 still have no check, and no workflow step covers them.

## Checked and dropped

- **A release that stops part way through the push.** A rerun continues: `check-version` accepts a partial publish, the
  tag check requires the same commit, and the push skips packages that exist.
- **Publishing a rebuilt or stale package.** Release mode downloads the artifact of a successful run for the same
  commit, excludes pull request runs, and compares the exact file names.
- **A probe run mistaken for a tested build.** It uploads no `Packages-*` artifact, so the search moves on.
- **Cleaning a fresh checkout in CI.** It takes about 0.01 seconds.
- **Unused folder properties in `msbuild/repository.props`.** They come from ganda's baseline and cost nothing.
- **The placeholder row in `glossary.md`.** It says that it is a placeholder.
- **The guide's code examples.** The registration names, the `RelatedLink` order, and the `Flowchart` icon match the code.
- **Pull requests that skip the build.** The shared classifier decides that. It treats `assets/` as non-build although
  the logo is packed; `dev pack` checks that the logo is present.

## Leads for other units

Observations, not findings.

| Unit | Lead |
|------|------|
| `tests` | 11 of the last 60 CI runs failed, three of them on `master`. The five read each had one failing test after a wait of 30 to 41 seconds: `SidebarClick_Should_PutTheDiagramInTheUrlAndBackAndForwardRestoreIt`, `SupersededLoad_Should_ShowTheNewLoadsStageOnly` (twice), `LargeTree_Should_VirtualizeAndMoveAVisibleFocusFromTheKeyboard`, and `Selection_Should_SwapTheViewportDiagram` |
| `tests` | `tests/Directory.Build.props` also sets `SuppressNETCoreSdkPreviewMessage` (RR-delivery-01) |
| `synthesis` | RR-delivery-01, 04, 05, 07, and 10 need a change in timewarp-ganda or timewarp-nuru as well as here |
| `synthesis` | `documentation/writing-a-plugin.md:110-111` documents the limit in RR-shell-01 and must change with it. Line 72 documents the icon fallback in RR-shell-03 |

## Coverage

| Area | Status | Reason |
|------|--------|--------|
| `tools/` | examined | read all 12 files |
| `.github/`, `msbuild/`, `.tools/`, `.vscode/`, `source/Directory.Build.props` | examined | read all 6 files |
| `documentation/`, `skills/` | examined | read the plugin guide; the two `.gitkeep` files are empty |
| `assets/` | skipped | one PNG and two generated SVG images; only type and size were checked |
| Root files, except the row below | examined | read all 11 files |
| `oracle-ci-fix-*.prompt.md` (5 files) | sampled | read the headers and searched the log excerpts |

Status: complete
