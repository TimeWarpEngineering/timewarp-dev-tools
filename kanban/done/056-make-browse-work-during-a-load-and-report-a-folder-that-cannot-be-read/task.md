# Make Browse work during a load, and report a folder that cannot be read

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-explorer-ui-02:** Browse can do nothing when it is used while a repository is loading.
- [x] **RR-explorer-core-03:** The browse control shows a folder it cannot read as empty.

## Findings

### RR-explorer-ui-02

- **Where:** `P-repo-explorer/features/explorer/repo-explorer-state.browse-folder.cs:34`;
  `P-repo-explorer/components/pages/RepoExplorerPage.razor:322`
- **Fix:** await into a local variable, then assign, as `diagrams-state.browse-folder.cs` does.

### RR-explorer-core-03

- **Where:** `P-repo-explorer/browsing/folder-browser.cs:20,53`
- **Fix:** set `IgnoreInaccessible = false` in `FolderEnumerationOptions`. The listing is not recursive, so
  the starting folder is the only one it opens.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T20 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
