# Disposition — task 026

**Date:** 2026-12-17
**Outcome:** accepted-exceptions
**Rounds:** 2
**Final open count:** 0

## Summary

Round 1 raised M1 (suggestion, the flag read as "no slices") and M2 (nit, slice-root cells wrap mid-identifier). The fix pass renamed the mark, the overview fact, and the pane fact, and added glossary rows that separate an unmatched slice root from the Outside slices group. Round 2 verified that delta and the light screenshot. M1 is fixed. M2 stays wontfix: the overview sentence is already one line, and the wrap comes from the existing grid rule.

## Exception log (if accepted-exceptions)

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M2 | nit | The overview fact already states the unmatched count and the hint on one line. The mark title carries the full per-project sentence. The mid-identifier break comes from the pre-existing `.grid td` rule and also hits matched projects. Restyling every grid cell is outside this flag. | review oracle (round 1, kept in round 2) |

## Escalations

- none
