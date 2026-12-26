# Show when a span batch is refused for its size

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-state-10:** A span batch over 1 MiB is refused whole, with no sign in the inspector.

## What to do

First check whether any org app sends a batch over 1 MiB. If none does, only add the refused count to the toolbar. If one
  does, splitting batches is a change to the export package in timewarp-state.

## Findings

### RR-state-10

- **Where:** `P-state/span-ingest-endpoint.cs:22-26`
- **Fix:** put the body limit in the Export package beside `IngestSchema`, and have the exporters split a
  batch that exceeds it. In this repository, count refused posts and show the count in the toolbar.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T12 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
