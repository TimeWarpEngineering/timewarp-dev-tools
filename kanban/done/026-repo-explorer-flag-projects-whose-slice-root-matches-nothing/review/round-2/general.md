# Round 2 — general
**Date:** 2026-12-17
**Scope reviewed:** delta since round 1, commit `0ddfb49` (mark, overview fact, pane fact, property rename, glossary, readme, render test, evidence). Rubric: `tw-review-standards` Evidence policy and Review rubric. Screenshot: `evidence/repo-explorer-light.png`.

## Summary

The fix pass renames the flag so it names an unmatched slice root. The mark is "unmatched root", the overview fact is "Unmatched slice roots", and the project pane fact is "Slice root match". The Outside slices group, the hint sentence, and the match rule are unchanged. The recorded fix-pass build and `repo-explorer-tree.render.cs` (9/9) cover that rename. No new issues.

## Issues

### Issue 1 — Severity: suggestion
- File: source/timewarp-dev-tools-repo-explorer/components/display-text.cs:41
- Description: Round 1 M1. Resolved on this delta. `SliceRootMark` is "unmatched root". The overview label is "Unmatched slice roots" and the count is `RepositoryMap.UnmatchedSliceRootProjectCount` (`RepoExplorerDetail.razor:386`). The pane label is "Slice root match" (`RepoExplorerDetail.razor:324`). The render test asserts those three strings and still expects `app-web` to stay matched while containing `SliceTier.Outside`, and `app-specs` to stay the Outside slices group. `glossary.md` separates the two terms. The light screenshot shows the new mark and the new overview sentence.
- Suggestion: none. The rename is in place.
- Status: fixed

### Issue 2 — Severity: nit
- File: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerDetail.razor.css:199
- Description: Round 1 M2, kept wontfix. `.grid td` still sets `overflow-wrap: anywhere`. The fix pass only renamed `.outside-hint` to `.unmatched-hint`. The light screenshot at 1280×800 still breaks slice-root identifiers mid-token (`TimeWarp.DevTools.Features` as `TimeWarp.DevToo` / `ls.Features`, and the same break on Diagrams and Host) and stacks the hint under the flagged roots.
- Suggestion: unchanged from round 1. Leave the grid rule alone on this task.
- Status: wontfix

## Evidence

Viewed `evidence/repo-explorer-light.png`. Gates were not re-run. The fix-pass record in `work.md` covers `./bin/dev build` (0 warnings, 0 errors) and `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs` (9/9).

### evidence/repo-explorer-light.png

The nav item and the page heading both say "Repo explorer". The page is that tool for this worktree: the root path, "10 projects · 353 types · 0 routes · loaded in 9,578 ms", Hide tests on ("3 projects hidden"), the Projects tree "7 OF 10", and the overview. The title matches the content. The overview fact reads "Unmatched slice roots 6 of 10 projects (slice root matches no namespace; set TimeWarpSliceRoot)" on one line, between Types 353 and Routes 0. That 6 is the full map, including the three hidden test projects, and it matches the Projects fact of 10 and the recorded Results. The tree shows a dashed "unmatched root" mark on abstractions (6), host (1), and hosting (2), and no mark on diagrams (60), repo-explorer (90), shell (15), or state (73). The projects table repeats the mark on abstractions and host, leaves diagrams unmarked, and puts "matches no namespace; set TimeWarpSliceRoot" under the flagged slice roots. The shot crops the later table rows. The slice-root column is the cramped wrap carried as M2. Theme reads System, on a light page.
