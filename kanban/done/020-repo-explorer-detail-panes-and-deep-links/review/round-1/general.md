# Round 1 — general
**Date:** 2026-12-16
**Scope reviewed:** branch `task/020-repo-explorer-detail-panes-and-deep-links` vs `master`, the code those calls reach (`NodeRoute`, `FollowRoute`, `NavigateToNode`, `RepoExplorerPage`, `RepoExplorerDetail`), the recorded `## Results` and `### How to validate`, and `evidence/repo-explorer-type-dark-1886.png`. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The change gives each project, slice, and type a pane and a slug URL under `/repo-explorer`, and the page follows that URL with `FollowRoute` after the configured repository's map is in. Breadcrumbs, the three pane shapes, unknown-node copy, Hide tests opening for a test-project node, and history updates from tree clicks match the task and the tests named in Results. The recorded build and runfiles cover this change; this review did not re-run them.

One failure path was checked with a targeted command because `NodeRoute.Match` calls `Uri.UnescapeDataString` on each segment and the Design region says a bad sub-path becomes a message and nothing throws. `dotnet run --project /tmp/unescape-check/unescape-check.csproj` on `net11.0` (the runtime this machine has): `100%`, `100%25`, and `%zz` return the decoded or original text and do not throw. That path is not a finding.

The type screenshot reads as the type pane the URL names. No issues.
