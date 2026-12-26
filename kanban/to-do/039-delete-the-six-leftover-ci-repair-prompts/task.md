# Delete the six leftover CI repair prompts

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-delivery-07:** Six leftover files from automated CI repairs are tracked at the root.

## What to do

- Delete the six files. ganda no longer writes such prompts into repositories, as the review of timewarp-multiavatar found. Check that before deleting them, because an older ganda would bring them back.

## Findings

### RR-delivery-07

- **Where:** `oracle-ci-fix-1-20261209t155212966z.prompt.md`, `oracle-ci-fix-1-20261211t075354199z.prompt.md`,
  `oracle-ci-fix-1-20261214t004248887z.prompt.md`, `oracle-ci-fix-1-20261214t015813933z.prompt.md`,
  `oracle-ci-fix-2-20261214t020313556z.prompt.md`, `read-oracle-logs.txt`; `.gitignore:438`
- **Fix:** delete the six files. In ganda, write the prompt under the walk folder, outside the worktree.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T3 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
