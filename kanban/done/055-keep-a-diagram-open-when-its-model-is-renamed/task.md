# Keep a diagram open when its model is renamed

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 053

## Checklist

- [x] **RR-diagrams-04:** Renaming a model while its diagram is open replaces the diagram with a "not found" note.

## What to do

Change only what happens when a new catalog arrives. A wrong URL that the user opened must still clear the selection.

## Findings

### RR-diagrams-04

- **Where:** `P-diagrams/catalog/diagram-catalog-builder.cs:95-105`;
  `P-diagrams/features/diagrams/diagrams-state.cs:91-95,103-114`;
  `P-diagrams/catalog/diagram-route.cs:31-36`
- **Fix:** in `Adopt`, keep the selection when its id is still in the catalog, and have the page replace the URL
  with the entry's new link.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T19 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
