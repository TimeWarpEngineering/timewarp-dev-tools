# Highlight the right participant box and the right source line

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-diagrams-06:** Selecting a participant in a sequence diagram highlights its lifeline, not its box.
- [ ] **RR-diagrams-10:** The source pane ignores which file a diagnostic points at.

## Findings

### RR-diagrams-06

- **Where:** `P-diagrams/wwwroot/diagrams-viewport.js:181-190`;
  `P-diagrams/components/DiagramViewport.razor.css:90-98`
- **Fix:** look for an exact `data-id` on a `.pele-node` first, mark every match, and fall back to the looser
  rule only when there is none. That also stops an edge label that contains the name from winning, since labels
  come before nodes.

### RR-diagrams-10

- **Where:** `P-diagrams/components/DiagramSourcePane.razor:19,58-61`
- **Fix:** highlight only diagnostics whose `RelativePath` is the entry's. Muundo can then drop its workaround.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T24 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
