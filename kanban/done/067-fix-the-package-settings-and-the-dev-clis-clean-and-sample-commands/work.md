## Session

- Implementation under ganda task work 067, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T21:45:16Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 73d9b309-3373-4e0c-bcde-4653ef9ef205, max-turns 80, artifacts verdict.json — 2026-12-26T21:47:00Z

## Goal (implementer restatement)

Fix the package settings and the dev CLI's clean and sample commands.

- RR-delivery-03 — Delete the private clean step and call `CleanCommand.Handler`, as `workflow-command.cs` does. It removes the `bin` and `obj` folders.
- RR-delivery-04 — Keep `verify-samples` for the audit and print "No samples in this repository".
- RR-delivery-06 — Delete `tools/dev-cli/source/Directory.Build.props`.
- RR-delivery-09 — Add `<DebugType>embedded</DebugType>` and confirm on one pack that source links work.
- RR-delivery-11 — Add a `PackageVersion` for 18.1.2 and a plain `PackageReference` in the Hosting project, with the advisory comment. Delete both when Aspire ships a fixed version.
- Check that each place still looks as described before changing it. Change only what this card names. Stop before a release.

## Results

`build --clean` now uses the workflow's repository cleaner before building Release. `verify-samples` explains that the repository has no samples. Product assemblies embed portable PDBs with Source Link, and the unused CLI props file is gone. Hosting declares its YamlDotNet workaround directly, with version 18.1.2 managed centrally.

### How to validate

- `./bin/dev build` passed with zero warnings and errors after CLI self-install.
- No test files reference BuildCommand, WorkflowCommand or VerifySamplesCommand. The smoke checks below exercise the changed CLI routes.
- Smoke with `./bin/dev verify-samples`. Expect only `No samples in this repository`. Passed.
- Place markers under Hosting's bin/Release and obj/Release and run `./bin/dev build --clean`. Expect both markers to disappear and the Release DLL to be rebuilt. Passed.
- `./bin/dev pack` passed package set and layout checks for all six packages. Expect the Hosting nuspec to list YamlDotNet 18.1.2.
- Inspect the Abstractions DLL from the nupkg. Its embedded portable PDB contained the SDK Source Link map to GitHub at 85f47c8d2698611c599168dd3ec5e461059caa53. SHA-256 checksums matched Git contents for all nine top-level C# files.
- `ganda repo audit --fix` passed with 47 checks passed, zero failures and four warnings. The build also passed after the audit updated central package versions.

### Review

- Round 1, effort 1, roster `general`, reviewed commit 57e4a57.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: `clean`.
- Records: `review/review-framework.md` and `review/round-1/merged.md`.

## Review

- Round 1: Done
