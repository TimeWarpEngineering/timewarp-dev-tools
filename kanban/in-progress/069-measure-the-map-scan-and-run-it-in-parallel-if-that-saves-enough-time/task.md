# Measure the map scan, and run it in parallel if that saves enough time

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 050
- 051

## Checklist

- [ ] **RR-explorer-core-06:** Projects are compiled and scanned one at a time.

## What to do

If the measured gain is small, close the task without a code change.

## Findings

### RR-explorer-core-06

- **Where:** `P-repo-explorer/map/repository-map-builder.cs:74-80`
- **Fix:** scan projects in parallel with a limit, and keep the results in project order. Each scan would
  return its own generated sources instead of writing to the shared dictionary. Anchors and slugs are
  already assigned after the loop.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T33 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
