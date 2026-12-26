# RR-diagrams-12 by gpt-6.3-astra (reviewer-codex)

RR-diagrams-12 Revise

Opportunity. The two reader interfaces require `DiagramKind`, but the catalog consumes `ModelReading.DiagramKind` directly (`diagram-catalog-builder.cs:189–190`). Both workspace properties have test consumers (`diagram-catalog.reread.cs:173,197`, `diagrams-plugin.render.cs:188`).

The root comparisons encode inconsistent policies. `RepositoryExplorer` normalizes incoming paths and ignores case outside Linux (`repository-explorer.cs:71,198–206,242`). The diagram links follow that policy, while catalog refresh, explorer state and recent-root highlighting use ordinal equality. A case-only spelling change can therefore reset explorer state or prevent catalog adoption even when root deduplication considers the paths equivalent.

Delete the unread interface members and reuse `RepoExplorerOptions.RepositoryRootKey` in the plugin and its test. Centralize repository identity comparison, preserving null handling and testing case and trailing separators. Share only the `tests/` folder predicate. `TestProjectRule.IsTestPath` additionally recognizes `-tests` project names and rejects null arguments (`test-project-rule.cs:106–114`).

ORACLE_RESULT: Done

Status: complete
