# Correct the Diff tab's "no change" message, the selected tab for screen readers, and out-of-range times

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 044

## Checklist

- [ ] **RR-state-06:** An action that changed nothing is reported as snapshots not enabled.
- [ ] **RR-state-07:** The tab strips never expose the selected tab to assistive technology.
- [ ] **RR-state-14:** Constructed: an out-of-range span start time answers 500 after a partial store.

## What to do

Write `"true"` or `"false"` for `aria-selected`. Arrow keys and tab panels are not part of it.

## Findings

### RR-state-06

- **Where:** `P-state/components/inspector/DiffPanel.razor:18-21`;
  `P-state/features/inspector/inspector-view.cs:114-126`
- **Fix:** when the row has no snapshot but the store has an earlier one for that state, say that no
  change was recorded. Keep the current hint for a state with no snapshot at all. A cleaner answer is a
  tag from the exporter that says "unchanged"; that change belongs to timewarp-state.

### RR-state-07

- **Where:** `P-state/components/inspector/TabStrip.razor:18`
- **Fix:** Write `"true"` or `"false"` on every tab. Arrow keys, a tab panel, and `aria-pressed` are not part of this finding.

### RR-state-14

- **Where:** `P-state/span-ingest-endpoint.cs:114-116`
- **Fix:** treat an out-of-range value like zero.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T9 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
