# Review framework

## Budget (by-diff)

- Lines changed: 1039
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Round 1 scope

**Date:** 2026-12-09
**Host task:** kanban/in-progress/006-update-outdated-nu-get-packages-and-bump-version/
**Diff scope:** branch `task/006-update-outdated-nu-get-packages-and-bump-version` vs `master`
(merge base; commits 650ad2a, 4a5ac79, ca1fc02). 43 files, +490 / -549.
**Plan / brief:** move 19 NuGet pins to the newest version on their line, bump the repo version
to `1.0.0-beta.2`, and fix what the updates break. TimeWarp.SourceGenerators `1.0.0-beta.22`
turned on TWA0023 (type-stem identifiers) and TWA0053 (comments only in Purpose, Design, Open
Questions), which drove public renames and removal of XML doc comments.
**Effort:** 3, roster axis general (one general reviewer, run by the review oracle)
**Reviewer roster:** general
**Session IDs:** review oracle, Claude Opus 5.5 (claude-opus-5-5), headless `ganda task work`

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
