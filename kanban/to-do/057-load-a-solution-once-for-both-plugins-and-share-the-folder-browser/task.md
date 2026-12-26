# Load a solution once for both plugins, and share the folder browser

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 053
- 054
- 056

## Checklist

- [ ] **RR-diagrams-08:** Diagrams repeats the Repo Explorer's load and repository chooser.

## What to do

The shared load needs one owner that disposes of it and drops it on Open or Reload. A cache keyed only by path is not
  safe. Each plugin keeps its own choice of repository.

## Findings

### RR-diagrams-08

- **Where:** `P-diagrams/catalog/diagram-workspace.cs:91-138,182-221`;
  `P-diagrams/components/pages/DiagramsPage.razor:237-286`;
  `P-diagrams/features/diagrams/diagrams-state.load-type-map.cs:32-39`
- **Fix:** Share the load through one owner that manages the workspace's lifetime and drops it on Open or Reload. A cache keyed only by root is not safe, because the result is disposable and can go stale. Share the folder browser, and keep each plugin's own choice of repository.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T21 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
