# Tell every tab when a repository load ends, in both plugins

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 052

## Checklist

- [x] **RR-diagrams-03:** Opening or reloading a repository in one tab leaves other tabs on the old one, in both plugins.
- [x] **RR-explorer-core-05:** A replaced load runs to the end, and another tab keeps waiting for it.
- [x] **RR-explorer-ui-06:** One failed load clears the filter and the open nodes of an unchanged repository.

## What to do

After a success, idle tabs show the new repository. After a failure, they keep their view and mark it as out of date.
  Keep the tested rule that a failed path stays chosen for Reload. A waiting tab moves on when a newer load starts, and the old
  load still finishes, so that it still enters the recent list.

## Findings

### RR-diagrams-03

- **Where:** `P-diagrams/catalog/diagram-workspace.cs:149-180,353`;
  `P-diagrams/features/diagrams/diagrams-state.refresh-catalog.cs:23-29`;
  `P-diagrams/diagrams-related-link-contributor.cs:40,88`
- **Fix:** Raise a completion event in each plugin for every load, including failures, and check its generation. After a success, idle tabs adopt the result. After a failure, they keep their view and mark it as out of date; round 2 allows this or adopting the failure, and round 1 argues against adopting it. Keep the tested rule that a failed path stays chosen.

### RR-explorer-core-05

- **Where:** `P-repo-explorer/repository-explorer.cs:133-153,167-174,257,263`
- **Fix:** give each `LoadRun` a cancellation source and cancel it in `StartLocked`. `LatestAsync` then
  moves on at once. This changes one recorded decision: task 022 lists a replaced load among the recent
  repositories when it finishes, and `ReplacedLoad_Should_BeListedBehindTheLaterChoice` tests that. To keep
  it, leave the load running and let `LatestAsync` stop waiting when `Current` changes.

### RR-explorer-ui-06

- **Where:** `P-repo-explorer/features/explorer/repo-explorer-state.cs:150,164`;
  `P-repo-explorer/components/pages/RepoExplorerPage.razor:187-190`
- **Fix:** remember the root of the last map in its own property and compare with that. Navigate to the overview
  only when the open succeeded and the root changed.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T17 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
