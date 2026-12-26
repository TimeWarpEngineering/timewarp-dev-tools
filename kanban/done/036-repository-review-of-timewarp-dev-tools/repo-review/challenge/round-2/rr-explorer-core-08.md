# RR-explorer-core-08 by gpt-6.3-astra (reviewer-codex)

RR-explorer-core-08 Uphold

The round-one correction holds. `RepoExplorerDetail.razor:195–197` resolves a selected project, slice or type through `NodePath.Find`, then repeats the traversal through `NodeSummary.Find`. Both searches follow the same order (`node-route.cs:229–258`, `repository-tree-view.cs:153–185`). The second lookup adds unnecessary work and duplicates selection logic. Unresolved selections skip it.

Delete `NodeSummary.PathOf` and `SidebarTree.FocusableCount`, which have no callers in `source/` or `tests/`. Derive the header from the resolved `NodePath`. Retain `IsOverview` and `Disagrees`, which have explicit test consumers in `node-route.match.cs:105–106,208` and `test-project-rule.classify.cs:102–118`.

ORACLE_RESULT: Done

Status: complete
