# Fix keyboard focus and jump behavior in the Repo Explorer

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-explorer-ui-03:** Holding Arrow Down to the end of the tree can leave keyboard focus on the wrong row.
- [x] **RR-explorer-ui-04:** Jumping to the node that is already selected does not bring it into view.
- [x] **RR-explorer-ui-07:** Pressing `/` in the open jump box can move focus to the filter behind it.
- [x] **RR-explorer-ui-13:** The Change repository popover does not manage keyboard focus.

## Findings

### RR-explorer-ui-03

- **Where:** `P-repo-explorer/components/RepoExplorerTree.razor:237-243`
- **Fix:** when a key neither moves nor folds, leave the pending focus fields alone.

### RR-explorer-ui-04

- **Where:** `P-repo-explorer/components/RepoExplorerJumpBox.razor:219-223`;
  `P-repo-explorer/components/pages/RepoExplorerPage.razor:166-174`;
  `P-repo-explorer/components/RepoExplorerTree.razor:133`
- **Fix:** make opening a hit an explicit reveal request that always opens the ancestors and scrolls, even when
  the URL is the same.

### RR-explorer-ui-07

- **Where:** `P-repo-explorer/wwwroot/repo-explorer-tree.js:37-50`
- **Fix:** ignore `/` while an `aria-modal="true"` element is on the page. Returning focus to the query after a
  chip click would also let the text land where the user expects.

### RR-explorer-ui-13

- **Where:** `P-repo-explorer/components/pages/RepoExplorerPage.razor:236-239,307-315`
- **Fix:** focus the path box on open and the button on close, using the jump box's focus helpers.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T26 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
