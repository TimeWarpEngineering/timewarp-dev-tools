# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 046a4ca7531c375f35733d05ea368da6e0c7943c..1bdc860e1a6f9d4d8d1767f2601a7041c9726bad
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings.

## Reviewer summary

Round 1 review of task 037 at 1bdc860 is clean, with no findings.

Both recommendations are implemented as the card asks. Pushes to master and main now use `paths-ignore: ['kanban/**']` in place of the allow list. The `dotnet-quality: 'preview'` line and its comment are gone, and `SuppressNETCoreSdkPreviewMessage` is removed from the source and tests props files. No other use of either setting remains outside kanban. The ganda baseline template on its default branch already has the same push filter and no preview override, so that part of the card is met upstream.

The branch is 310 commits behind origin/master, but a read-only trial merge had no conflicts. Outside kanban, the merged result differs from master only in the workflow and the two props files. The other edits in the branch (version beta.10, the BannedSymbols text, the dev-cli NoWarn list and the suppression baseline) are already on master. The version bump and the BannedSymbols text are not mentioned in Results; since master already has both, I did not raise that as a finding.

I ran no build, tests or audit. The implementer recorded a passing `./bin/dev build` on SDK 11.0.101 and a passing audit with three warnings. No test run is recorded for this branch, so CI on the pull request has to supply that. The latest six master CI runs passed.

One limit remains by design: a push that changes only kanban still starts no CI run, and the release gate needs a successful run for the exact commit. A release must therefore be cut from a commit that has a CI run. The card asks for this exclusion.

I added the review disposition to `## Results` in work.md and left it unstaged for the host.
