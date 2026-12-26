# Run CI for every merge except `kanban/`, and use the released .NET 11 SDK

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-delivery-01:** CI still builds, tests, and packs with a .NET 11 release candidate.
- [x] **RR-delivery-02:** A merge that changes only an unlisted path starts no CI run, and the next release is refused.

## What to do

Replace the `paths` list with `paths-ignore: ['kanban/**']`. Also remove the preview message setting from
  `tests/Directory.Build.props`. ganda's baseline template has the same preview line, so correct it there as well, or an audit
  can bring it back.

## Findings

### RR-delivery-01

- **Where:** `.github/workflows/workflow.yml:118,123`; `source/Directory.Build.props:19`
- **Fix:** delete the `dotnet-quality` line and its comment, and delete `SuppressNETCoreSdkPreviewMessage` here and in
  `tests/Directory.Build.props`. The line comes from ganda's baseline template
  (`templates/repo-baseline/github/workflows/workflow.yml.template:82`), so fix it there too. Seven other org
  repositories still carry it.

### RR-delivery-02

- **Where:** `.github/workflows/workflow.yml:12-33`
- **Fix:** Replace the allow list with `paths-ignore: ['kanban/**']`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T1 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-26

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
```
