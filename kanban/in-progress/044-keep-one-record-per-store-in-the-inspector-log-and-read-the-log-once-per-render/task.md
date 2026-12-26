# Keep one record per store in the inspector log, and read the log once per render

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 043

## Checklist

- [ ] **RR-state-02:** Once the log is full, "Follow live" can switch stores on every span.
- [ ] **RR-state-03:** The snapshot index grows until someone presses Clear.
- [ ] **RR-state-04:** Spans that overflow the pause buffer leave the State panel out of date after Resume.
- [ ] **RR-state-05:** The Diff tab says "No earlier snapshot" when the earlier row was trimmed.
- [ ] **RR-state-08:** One render can mix several versions of the log.

## What to do

Record each store's first sequence when its first span arrives. The snapshot index, the pause buffer, and the previous
  snapshot need the same record, which is why these five findings are one task.

## Findings

### RR-state-02

- **Where:** `P-state/inspector-log.cs:298-347`; `P-state/features/inspector/store-selection.cs:33-45`
- **Fix:** Record each store's first sequence when its first span arrives, sort on that, and reset it on Clear. Rewriting the collectors is optional.

### RR-state-03

- **Where:** `P-state/inspector-log.cs:44,368-376`
- **Fix:** cap the number of stores in the per-store record of RR-state-02 and drop the oldest store
  that has no visible rows, prerender stores first.

### RR-state-04

- **Where:** `P-state/inspector-log.cs:191-195,217-227`
- **Fix:** when `Pending` overflows, apply the snapshot of each dropped span on Resume. Keeping a second
  "latest while paused" map, merged on Resume, does that and keeps the fold still during the pause.

### RR-state-05

- **Where:** `P-state/inspector-log.cs:138-182`; `P-state/components/inspector/DiffPanel.razor:38-41`
- **Fix:** when a span is appended, store the index's current snapshot for that state on the row as its
  previous snapshot. The diff then needs no search.

### RR-state-08

- **Where:** `P-state/features/inspector/inspector-view.cs:40-66`; `P-state/inspector-log.cs:95-118`
- **Fix:** one `InspectorLog` method that returns rows, stores, fold, selected row, and previous snapshot
  under one lock. `FoldThrough` returns nothing for an unknown sequence.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T8 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
