# Store the Repo Explorer's current pane as one value, with a component for each pane

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 051
- 062
- 063

## Checklist

- [ ] **RR-explorer-ui-12:** Which pane is on screen is spread over four state members, and one component draws seven panes.
- [ ] **RR-explorer-ui-14:** Some actions and helpers exist more than once.

## What to do

This is a refactoring with no known fault behind it. It comes after the page fixes so that they are not written twice.

## Findings

### RR-explorer-ui-12

- **Where:** `P-repo-explorer/features/explorer/repo-explorer-state.cs:82-90`;
  `P-repo-explorer/components/pages/RepoExplorerPage.razor:126,262,292,415,423`;
  `P-repo-explorer/components/RepoExplorerDetail.razor:95-102,194-196`
- **Fix:** have `NodeRoute.Match` return a closed set of cases (overview, unknown with its message, matrix, label,
  node, route), store that one value, and give each case its own component. Keep the tree's selection separate,
  because the matrix keeps it.

### RR-explorer-ui-14

- **Where:** (text search of `components/` and `features/`):

| Item | Repeated in |
|------|-------------|
| `ToggleArea` | does what `FoldNode` does; the row already knows its open state and `AutoOpen` |
| `Flip` | `toggle-area.cs:47` and `toggle-node.cs:50`; `SetOpen` in the state class covers both |
| "Site path only" check | `navigate-to-node.cs:35` and `load-related-links.cs:130` |
| Building a node's link | the page, the detail pane, the matrix, and the jump box |
| `Bool(value)` | the tree, the tree row, and the jump box |
- **Fix:** delete `ToggleArea` and use `FoldNode`. Have `ToggleNode` use `SetOpen`. Keep one path check and one
  link helper.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T29 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
