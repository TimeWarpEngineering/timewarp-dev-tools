# Review framework — task 010

**Date:** 2026-12-11
**Host task:** kanban/in-progress/010-bump-version-to-1-0-0-beta-4-to-release-time-warp-dev-tools-repo-explorer/
**Diff scope:** branch `task/010-bump-version-to-1-0-0-beta-4-to-release-time-warp` vs merge-base `cb923e96` (`master`). Product change is the `<Version>` line in `source/Directory.Build.props` and `tools/dev-cli/source/Directory.Build.props`. The rest of the diff is the kanban move and the implementer kitchen. The branch is one commit behind `master` (`land kanban 010`, a content-identical rename).
**Plan / brief:** Raise this repo's package version from `1.0.0-beta.3` to `1.0.0-beta.4` so the next release can publish `TimeWarp.DevTools.RepoExplorer`. No pin changes, no code changes, and no release.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle grok `01a26364-6d69-7300-8a92-b1baac83c931`; implementer claude `d9c4e0f1-cc0a-4b5a-9d1c-9f769f3ce24b`

## Budget (by-diff)

- Lines changed: 94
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
