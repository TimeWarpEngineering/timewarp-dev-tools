# Stop copying the map and catalog on every action, and look up the selected type once

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-diagrams-09:** Every page action copies the whole catalog, and in the Repo Explorer the whole map.
- [ ] **RR-explorer-ui-11:** A project's pane draws every type it holds, and redraws them on each page action.

## What to do

Mark `DiagramCatalogResult`, `CollapsedKinds`, and `RepositoryExplorerResult` `[CloneShared]`. Limit how many types the
  pane draws only if a timed keystroke is still slow afterwards.

## Findings

### RR-diagrams-09

- **Where:** `P-diagrams/features/diagrams/diagrams-state.cs:36,50`;
  `P-diagrams/catalog/diagram-kind.cs:14-16`
- **Fix:** Mark `DiagramCatalogResult`, `CollapsedKinds`, and `RepositoryExplorerResult` `[CloneShared]`.

### RR-explorer-ui-11

- **Where:** `P-repo-explorer/components/RepoExplorerDetail.razor:104-125,195-197,536`;
  `P-repo-explorer/components/pages/RepoExplorerPage.razor:127,416`
- **Fix:** look the node up once per render and pass it down. Skip rendering the pane when its inputs are
  unchanged, which becomes possible once the map object is shared (RR-explorer-ui-09). Virtualize the table.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T27 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
