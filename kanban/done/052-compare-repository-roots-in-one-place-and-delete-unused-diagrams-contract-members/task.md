# Compare repository roots in one place, and delete unused Diagrams contract members

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-diagrams-12:** Some contract members are unused, and some facts are written more than once.

## What to do

Keep `IsWatching` and `DiagramWorkspace.RepositoryRoot`, which tests use.

## Findings

### RR-diagrams-12

- **Where:** (text search of `source/` and `tests/`, plus the three org providers):

| Item | State |
|------|-------|
| `IDiagramModelReader.DiagramKind`, `ISolutionDiagramReader.DiagramKind` | every provider must implement them; the platform never reads them, because each `ModelReading` names its kind |
| `DiagramWorkspace.IsWatching`, `DiagramWorkspace.RepositoryRoot` | used by tests only |
| `DiagramsOptions.RepoExplorerRepositoryRootKey` | repeats `RepoExplorerOptions.RepositoryRootKey`, which this project already references |
| Comparing two repository roots | a comparer in `diagram-type-link.cs:31`, another in `diagrams-related-link-contributor.cs:31`, a third in `repository-explorer.cs:71`, and a plain ordinal compare in `diagrams-state.refresh-catalog.cs:25` |
- **Fix:** Delete the two interface members, and use `RepoExplorerOptions.RepositoryRootKey` in the plugin and its test. Use one comparer with the trimming rule, including for null. Share only the `tests/` folder check, because `TestProjectRule.IsTestPath` also covers project names that end in `-tests`. `IsWatching` and `DiagramWorkspace.RepositoryRoot` have test users and stay.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T16 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
