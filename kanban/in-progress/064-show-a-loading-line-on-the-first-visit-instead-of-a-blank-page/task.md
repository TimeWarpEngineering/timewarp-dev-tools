# Show a loading line on the first visit instead of a blank page

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-explorer-ui-10:** The first visit to a large repository shows a blank page until the whole load ends.

## Findings

### RR-explorer-ui-10

- **Where:** `P-repo-explorer/components/pages/RepoExplorerPage.razor:80-98`
- **Fix:** while prerendering, use the result only if the load has already finished. Otherwise render the loading
  line and let the interactive page wait. The tests that read the map from the first response need a loaded host.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T28 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
