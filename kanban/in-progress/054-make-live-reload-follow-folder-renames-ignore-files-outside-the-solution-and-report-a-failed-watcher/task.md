# Make live reload follow folder renames, ignore files outside the solution, and report a failed watcher

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 053

## Checklist

- [x] **RR-diagrams-01:** Live reload misses a renamed folder, and then lists its models twice.
- [x] **RR-diagrams-02:** When the file watcher fails, the page still says "Live".
- [x] **RR-diagrams-05:** Live reload adds models that are not in the solution.

## What to do

A watcher failure must publish a catalog with a higher version, because the page ignores any other. Setting the message
  alone does nothing.

## Findings

### RR-diagrams-01

- **Where:** `P-diagrams/catalog/diagram-workspace.cs:227-239,264-289`
- **Fix:** Ask for folder events, remove the entries under the old folder, and read the model files under the new one.

### RR-diagrams-02

- **Where:** `P-diagrams/catalog/diagram-workspace.cs:157-180,240-251`;
  `P-diagrams/components/pages/DiagramsPage.razor:230-233`
- **Fix:** Publish a catalog with a higher version that carries the warning, including for errors during startup. Reload after an overflow, and queue changes that arrive during the first read. Setting the message and raising `CatalogChanged` is not enough.

### RR-diagrams-05

- **Where:** `P-diagrams/catalog/diagram-workspace.cs:273-276`;
  `P-diagrams/catalog/diagram-catalog-builder.cs:58-67,84-124`
- **Fix:** accept a live file only when it sits under the folder of one of `DiagramCatalog.ProjectPaths`. New
  files in a project still appear.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T18 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
