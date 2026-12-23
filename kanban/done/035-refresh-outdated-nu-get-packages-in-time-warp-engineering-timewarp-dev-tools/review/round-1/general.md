# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f36954cc1db450ac7279918530fa7d650bc6d5b9..15a50eab48665db93f580cdc3abfdb7f91362276
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: kanban/in-progress/035-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-dev-tools/work.md:38

Opportunity. The recorded validation does not cover most of the change. Trigger (produced): the only test file recorded is timewarp-dev-tools-hosting.add-timewarp-dev-tools.cs, which covers the Aspire and YamlDotNet bumps. The diff also bumps shipped library dependencies TimeWarp.State, State.Blazor and State.DevTools.Export (beta.26) and the Roslyn workspace packages (5.13.0), plus test-side Playwright 1.66.1 and Jaribu.TestingPlatform beta.25. For those the record shows only that they compile. It does not say the remaining tests are left to CI. Impact: a run-time break, such as MSBuildWorkspace failing to load a solution or a State pipeline change, would first appear in pull request CI, and the PR test plan would not mention the gap. The previous refresh, task 034, recorded 33 test files. Fix: run these existing runfiles one after another with `dotnet run --file` and record one result line each under How to validate: inspector-state.actions.cs, inspector-state.loop.cs and state-plugin.render.cs (State); repo-explorer-generated.render.cs, repo-explorer-tree.render.cs and diagram-catalog.build.cs (repo explorer and diagrams on Roslyn; confirm at least one loads a real solution through MSBuildWorkspace); standalone-host.browser.cs (Playwright). Also state that CI runs the full collection, which is what exercises Jaribu.TestingPlatform. Do not run the full ./bin/dev test. No product edit is needed unless one of these fails. Recurrence: the implementer gate rule could say that a package pin change counts as a production change and needs the tests covering each bumped library.

## Reviewer notes

Reviewed origin/master...15a50ea: Directory.Packages.props, source/Directory.Build.props, and the task kitchen. Read the hosting and test project files, the CI workflow, the restored project.assets.json files, the nuspecs of the main bumped packages, and the implementer's saved gate logs.

Pins and version: all 14 requested pins are at the versions the task names, and the product version is 1.0.0-beta.9 with the correct suffix. The three TimeWarp.State packages agree with each other and with Mediator beta.13, so the version mismatch that task 034 hit does not recur. No stale copy of an old pin was found outside the kanban folders.

YamlDotNet: the direct reference is a real fix for the advisory and does not suppress NU1903. It is limited to timewarp-dev-tools-hosting, and the test project resolves 18.1.2 through its project reference. A PackageReference inside Directory.Packages.props is unusual, but the task limits package edits to that file, and the comment beside it gives the reason.

Goal: the restatement matches the original task, with no misread.

Record: the final build, the hosting tests and the audit are recorded and agree with the saved logs. Run-time coverage of the other bumped libraries is missing (M1). No targeted command was run, because no specific bug was suspected.

Conclusion: no product defect found; one open suggestion on the validation record.
