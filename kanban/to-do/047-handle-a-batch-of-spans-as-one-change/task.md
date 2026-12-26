# Handle a batch of spans as one change

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 044

## Checklist

- [ ] **RR-state-09:** Work repeats for every span in a batch.

## What to do

The repeated work is in the code, but nobody has measured whether it is noticeable. Time one large batch first.

## Findings

### RR-state-09

- **Where:** `P-state/span-ingest-endpoint.cs:72-84`; `P-state/inspector-log.cs:184-204`;
  `P-state/features/inspector/inspector-view.cs:59`;
  `P-state/components/inspector/ActionLogList.razor:33-35`
- **Fix:** an `AddRange` that stores the batch under one lock and raises `Changed` once; build the diff in
  the Diff panel only; add `@key="entry.Sequence"`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T11 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
