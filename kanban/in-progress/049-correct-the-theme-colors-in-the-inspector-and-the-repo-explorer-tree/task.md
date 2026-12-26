# Correct the theme colors in the inspector and the Repo Explorer tree

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-state-01:** With a dark OS and the Light theme chosen, the inspector stays dark.
- [ ] **RR-state-13:** Hint text has 3.19 to 1 contrast in the light theme.
- [ ] **RR-explorer-ui-08:** The verb colors in the tree's route rows are hard to read, most of all in the dark theme.

## What to do

Follow the shell: light by default, dark by attribute. Add one contrast test over all the color tokens.

## Findings

### RR-state-01

- **Where:** `P-state/wwwroot/tokens.css:8-9,66-68,101-103`
- **Fix:** follow the shell: put the light palette on `:root` and the dark one on
  `body[data-theme="dark"]`. Delete the `prefers-color-scheme` block, which repeats the light palette
  line for line.

### RR-state-13

- **Where:** `P-state/wwwroot/tokens.css:25`; used by `.hint` in `DiffPanel.razor.css:27`,
  `FoldedStateNode.razor.css:18`, and `StatePanel.razor.css:34`
- **Fix:** give the token a darker light-theme value; `--twe-json-bool` already has one (`#8a4e08`).

### RR-explorer-ui-08

- **Where:** `P-repo-explorer/components/RepoExplorerTreeRow.razor.css:128-162`;
  `P-repo-explorer/components/RepoExplorerDetail.razor.css:238-271`
- **Fix:** define the four verb colors once as custom properties with a value per theme, darken the light ones,
  and use them in both files.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T13 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
