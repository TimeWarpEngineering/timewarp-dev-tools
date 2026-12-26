# Store the test-project result on the project map, and remove the repeated node lookup

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 050

## Checklist

- [ ] **RR-explorer-core-07:** The test-project fact is kept beside the map, with the project selection repeated.
- [ ] **RR-explorer-core-08:** `NodeSummary` repeats a lookup, and some members have no use in the product.

## Findings

### RR-explorer-core-07

- **Where:** `P-repo-explorer/map/test-project-rule.cs:34-59,116-125`;
  `P-repo-explorer/repository-explorer.cs:18-20,264-267`
- **Fix:** have `ScanProjectAsync` read the frameworks and store a `TestProjectVerdict` on `ProjectMap`.
  `ReadFrameworks`, `RepositoryExplorerResult.TestFrameworks`, three component parameters, and the extra
  argument on two views can then be deleted.

### RR-explorer-core-08

- **Where:** (text search of `source/` and `tests/`):

| Member | Used by |
|--------|---------|
| `NodeSummary.PathOf` (`repository-tree-view.cs:187-206`) | nothing |
| `SidebarTree.FocusableCount` (`sidebar-tree.cs:43`) | nothing |
| `NodeRouteMatch.IsOverview` (`node-route.cs:212`) | tests only |
| `TestProjectVerdict.Disagrees` (`test-project-rule.cs:134`) | tests only; the Design region says it was for measuring decision D4 |
| `NodeSummary.Find` (`repository-tree-view.cs:153-185`) | one call, `RepoExplorerDetail.razor:197`, which already holds the `NodePath` for the same key |
- **Fix:** Delete those two members and build the header from the `NodePath` already found. Keep `IsOverview` and `Disagrees`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T15 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
