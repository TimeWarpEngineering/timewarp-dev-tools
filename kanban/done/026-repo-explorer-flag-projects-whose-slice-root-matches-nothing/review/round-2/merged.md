# Round 2 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 1 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/timewarp-dev-tools-repo-explorer/components/display-text.cs:41
- Description: Round 1 asked for a name that describes an unmatched slice root. The mark is now "unmatched root" (`DisplayText.SliceRootMark`). The overview fact is "Unmatched slice roots" with `RepositoryMap.UnmatchedSliceRootProjectCount` (`RepoExplorerDetail.razor:386`, data-qa `repo-explorer-overview-unmatched-slice-roots`). The project pane fact is "Slice root match" (`RepoExplorerDetail.razor:324`). The hint still names the root and says to set `TimeWarpSliceRoot`. The render test still expects a matched project to contain `SliceTier.Outside` and an unmatched project to list the Outside slices group, and it asserts the three new labels. `glossary.md` defines Outside slices and unmatched slice root as separate terms. The light screenshot shows the new mark and the new overview sentence.
- Suggestion: none.
- Source: general
- Disposition notes: fixed in `0ddfb49`. Verified on the fix delta and on `evidence/repo-explorer-light.png`.

### M2 — Severity: nit — Status: wontfix
- File: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerDetail.razor.css:199
- Description: The overview slice-root cell is a `.grid td` with `overflow-wrap: anywhere`. The light screenshot at 1280×800 still breaks `TimeWarp.DevTools.Features`, `TimeWarp.DevTools.Diagrams.Features`, and `TimeWarp.DevTools.Host.Features` mid-token, and the hint under a flagged root still stacks. The fix pass renamed `.outside-hint` to `.unmatched-hint` and did not change this rule. Diagrams has no hint and its root still breaks, so the break remains the existing cell rule.
- Suggestion: Give the slice-root cell a wrap that breaks on dots and a width that keeps the hint on one or two lines.
- Source: general
- Disposition notes: wontfix (review oracle, round 1, kept in round 2). The overview fact line already reads "Unmatched slice roots 6 of 10 projects (slice root matches no namespace; set TimeWarpSliceRoot)" on one line. The mark title carries the full per-project sentence, and the render test locks that title. The mid-identifier break also hits matched projects, from the pre-existing `.grid td` rule. Restyling every grid cell sits outside this flag.

## Duplicates / conflicts

- One reviewer. Prior M1 and M2 carried forward. No new findings.

## Evidence

Viewed `evidence/repo-explorer-light.png`. Gates were not re-run. The implementer's fix-pass record covers `./bin/dev build` (0 warnings, 0 errors) and `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs` (9/9, including the renamed mark, the "Unmatched slice roots" label, and the "Slice root match" pane label).

### evidence/repo-explorer-light.png

The nav item and the page heading both say "Repo explorer". The page is that tool for this worktree: the root path, "10 projects · 353 types · 0 routes · loaded in 9,578 ms", Hide tests on ("3 projects hidden"), the Projects tree "7 OF 10", and the overview. The title matches the content. The overview fact reads "Unmatched slice roots 6 of 10 projects (slice root matches no namespace; set TimeWarpSliceRoot)" on one line, between Types 353 and Routes 0. That 6 counts the full map, including the three hidden test projects, which matches the recorded Results and the Projects fact of 10. The tree shows a dashed "unmatched root" mark on abstractions (6), host (1), and hosting (2), and leaves diagrams (60), repo-explorer (90), shell (15), and state (73) unmarked. The projects table repeats the mark on abstractions and host and leaves diagrams unmarked; the shot crops the later rows. Under the flagged slice roots the hint reads "matches no namespace; set TimeWarpSliceRoot". Placement of the marks (after the project name in the tree, before the type count, and after the project link in the table) matches the flag. The slice-root column is the cramped placement kept as M2. Theme reads System, on a light page.
