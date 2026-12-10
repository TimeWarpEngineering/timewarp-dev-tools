# Review framework

## Budget (by-diff)

- Lines changed: 107
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Round 1 scope

**Date:** 2026-12-11
**Host task:** kanban/in-progress/008-bump-version-to-1-0-0-beta-3-to-release-time-warp-dev-tools-state/
**Diff scope:** branch `task/008-bump-version-to-1-0-0-beta-3-to-release-time-warp` vs `master` (merge base `04df87b`; commits `50e206f`, `91fb37e`, `459b5cb`). Product diff is `source/Directory.Build.props` and `tools/dev-cli/source/Directory.Build.props` (+2 / −2). With the kanban move, 4 files, +71 / −36 (107 lines).
**Plan / brief:** Raise this repo's package version from `1.0.0-beta.2` to `1.0.0-beta.3` so the next release can publish `TimeWarp.DevTools.State`. No pin changes, no code changes, and no release.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle Grok 4.7, session `01a26205-4e13-7913-bff9-7779451893a6`, turn cap 80. Implementer session `ec42c5e5-72b4-4598-8322-915d5dc76fc5`.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
