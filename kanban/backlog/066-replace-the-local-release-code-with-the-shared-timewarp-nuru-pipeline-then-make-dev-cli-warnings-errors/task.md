# Replace the local release code with the shared timewarp-nuru pipeline, then make dev CLI warnings errors

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 037

This waits for the next release of `TimeWarp.Nuru.DevCli`, which has the shared release pipeline (TimeWarpEngineering/timewarp-nuru#647). Steven decides about releases.

## Checklist

- [ ] **RR-delivery-05:** The release pipeline is copied by hand into twelve repositories and has no test here.
- [ ] **RR-delivery-08:** The dev CLI compiles with 65 analyzer warnings in every CI run.
- [ ] **RR-delivery-10:** The workflow repeats the break-glass condition four times and passes the key as an argument.

## What to do

On 2026-12-26 the newest timewarp-nuru tag was v4.0.0-beta.31, and it does not contain the pipeline. Check attestation and
  publishing against this repository before deleting the local files, and keep its pull request steps. RR-delivery-10 also
  belongs in ganda's workflow template.

## Findings

### RR-delivery-05

- **Where:** `tools/dev-cli/endpoints/workflow-release-command.cs:1-262`; `workflow-release-steps.cs:1-298`
- **Fix:** Move to a `TimeWarp.Nuru.DevCli` version that contains `ReleasePipeline`, check its attestation and publishing against this repository, and replace the local release files with a call to it. Keep the pull-request handling that is specific to this repository. Checked here: the pinned 4.0.0-beta.28 does not contain the pipeline. It was added in timewarp-nuru commit `500155897` (2026-12-26), which no release tag contains yet; the newest tag is v4.0.0-beta.31. This work therefore waits for the next timewarp-nuru release.

### RR-delivery-08

- **Where:** `tools/dev-cli/Directory.Build.props:4-24`; `tools/dev-cli/endpoints/`; `tools/dev-cli/dev.cs`
- **Fix:** rename the identifiers, fix the comments, and set `TreatWarningsAsErrors` as the dev CLIs of
  timewarp-amuru and Roslynk do. RR-delivery-05 first removes 27 of the 65.

### RR-delivery-10

- **Where:** `.github/workflows/workflow.yml:132,147,149-155,158,167`;
  `tools/dev-cli/endpoints/workflow-release-steps.cs:219`
- **Fix:** define the condition once as a job-level `env` value and read that in each `if`. Set `NUGET_API_KEY` in the
  step's `env`, then delete the `--api-key` option and the branches it needs. The file follows ganda's baseline
  template, so change it there.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T30 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
