# Round 1 — merged findings
**Date:** 2026-12-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: source/timewarp-dev-tools-repo-explorer/components/display-text.cs:41
- Description: Opportunity. The visible mark is the words "no slices", and the project pane labels the same hint "Slices" (`RepoExplorerDetail.razor:324`). That project still lists its types under the group "Outside slices". Trigger: a flagged project such as `timewarp-dev-tools-abstractions` in both screenshots (mark "no slices", type count 6) or `app-specs` in the render test, which asserts the mark text and the Outside slices group together. Impact: the flag reads as if the project has no slice group, while the group this task keeps is still on the project. The overview fact uses "Outside slices" for another count: projects whose slice root matched no namespace. A matched project can still contain that group. The builder test expects `app-web` to stay matched, to contain `SliceTier.Outside`, and to stay out of the count of 3. The hint sentence itself names the root and says to set `TimeWarpSliceRoot`.
- Suggestion: Rename the mark and the pane term so they describe an unmatched slice root, and keep the hint. Add glossary rows that separate the Outside slices group (types whose namespace is outside the slice root) from the overview count (projects whose `SliceRootMatched` is false). Recurrence: those glossary rows.
- Source: general
- Disposition notes:

### M2 — Severity: nit — Status: wontfix
- File: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerDetail.razor.css:199
- Description: The overview slice-root cell is a `.grid td` with `overflow-wrap: anywhere`. In both theme screenshots at 1280×800, `TimeWarp.DevTools.Features` renders as `TimeWarp.DevTool` / `s.Features`, `TimeWarp.DevTools.Diagrams.Features` renders as `TimeWarp.DevTool` / `s.Diagrams.Featu` / `res`, and the new hint (`RepoExplorerDetail.razor:455`) stacks as `matches no namespace;` / `set` / `TimeWarpSliceRoot`. Diagrams has no hint and its root still breaks, so the break comes from the existing cell rule.
- Suggestion: Give the slice-root cell a wrap that breaks on dots and a width that keeps the hint on one or two lines.
- Source: general
- Disposition notes: wontfix (review oracle). The overview fact line already reads "6 of 10 projects (slice root matches no namespace; set TimeWarpSliceRoot)" on one line in both screenshots. The mark title carries the full per-project sentence, and the render test locks that title. The mid-identifier break also hits matched projects, from the pre-existing `.grid td` rule. Restyling every grid cell sits outside this flag.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Viewed `evidence/repo-explorer-light.png` and `evidence/repo-explorer-dark.png`. Gates were not re-run. The implementer's `## Results` record the build, the named runfiles, and the measured counts (this repository 6 of 10, `timewarp-architecture` 43 of 55).

### evidence/repo-explorer-light.png

The nav item and the page heading both say "Repo explorer". The page is that tool for this worktree: the root path, "10 projects · 353 types · 0 routes · loaded in 11,082 ms", Hide tests on ("3 projects hidden"), the Projects tree "7 OF 10", and the overview. The title matches the content. The new fact reads "Outside slices 6 of 10 projects (slice root matches no namespace; set TimeWarpSliceRoot)" on one line, next to Projects 10 and Types 353. That 6 counts the full map, including the three hidden test projects, which matches the recorded Results and the Projects fact of 10. The tree marks abstractions (6), host (1), and hosting (2), and leaves diagrams (60), repo-explorer (90), shell (15), and state (73) unmarked. The projects table repeats the mark on abstractions and host and leaves diagrams unmarked; the shot crops the later rows. Placement of the marks (after the project name in the tree, before the type count, and after the project link in the table) matches the flag. The slice-root column is the cramped placement in M2. Theme reads System, on a light page.

### evidence/repo-explorer-dark.png

Same route, same counts, same marks, and the same overview sentence, on the dark surface. The dashed marks and the muted hint stay readable. The slice-root column wraps the same way as the light shot. Theme still reads System.
