# Say when the two plugins show different repositories, and refresh their links

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 053

## Checklist

- [ ] **RR-x-01:** Repo Explorer and Diagrams remember separate repositories, and their links disappear without a message.

## Findings

### RR-x-01

- **Where:** `P-diagrams/catalog/diagram-workspace.cs:37,107-114`; `P-repo-explorer/repository-explorer.cs:53,124-131`;
  `P-diagrams/features/diagrams/diagrams-state.load-type-map.cs:38-39`;
  `P-diagrams/diagrams-related-link-contributor.cs:64-67`; `P-diagrams/components/pages/DiagramsPage.razor:79,405`
- **Fix:** Keep the choices separate. Name the other plugin's repository when they differ, compare the roots before loading the map, and check the links again when either repository changes.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T22 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
