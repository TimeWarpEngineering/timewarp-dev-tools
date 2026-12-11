# Review framework — task 013

**Date:** 2026-12-11
**Host task:** kanban/in-progress/013-bump-version-to-1-0-0-beta-5-to-release-the-shell-scroll-fix-and-repository-chooser/
**Diff scope:** branch `task/013-bump-version-to-1-0-0-beta-5-to-release-the-shell` vs merge-base `738d177` (`master`). Product change is the `<Version>` line in `source/Directory.Build.props` and `tools/dev-cli/source/Directory.Build.props`. The rest of the diff is the kanban move and the implementer kitchen. The branch is one commit behind `master` (`9d63862`, `land kanban 013`, a content-identical rename).
**Plan / brief:** Raise this repo's package version from `1.0.0-beta.4` to `1.0.0-beta.5` so the next release can publish task 012's Shell scroll fix and RepoExplorer repository chooser. No pin changes, no code changes, and no release.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle grok `01a265e2-c0fb-7562-abff-66f3bbe86285`; implementer claude `bc3b321e-d17e-4d25-83ad-8c718566e5e2`

## Budget (by-diff)

- Lines changed: 100
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
