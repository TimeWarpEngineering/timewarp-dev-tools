# Review framework

## Budget (by-diff)

- Lines changed: 154
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Framework — task 003

**Date:** 2026-12-11
**Host task:** kanban/in-progress/003-repo-explorer-plugin-slice-1-c-solution-map-with-routes-linked-to-handlers/
**Diff scope (round 1):** branch `task/003-repo-explorer-plugin-slice-1-c-solution-map-with` vs merge-base `583921c` (48e9fa9 move, 61f384b plugin, d024298 evidence, 226f8cc land). The branch was one commit behind `master` (`1e2df7e` land kanban 003). That commit is the host land, not part of this diff.
**Diff scope (round 2):** `226f8cc..HEAD` — `677aeec` (Platform only for the whole `Applications` id; drop `evidence/repo-explorer.png`) and `da1d772` (kitchen land). The budget header above is this round: 154 lines, effort 1, turn cap 80.
**Plan / brief:** `TimeWarp.DevTools.RepoExplorer` (plugin id `repo-explorer`) loads the `.slnx` at one repository root through Roslyn's MSBuild workspace and renders projects, TWA0009 slices, types, and `[ApiRoute]` routes linked to `IRequestHandler<TRequest, TResponse>`.
**Effort:** round 1 was 3 (by-diff, 1968 lines, turn cap 200). Round 2 is 1 (general only).
**Reviewer roster:** general
**Session IDs:** round 1 reviewer grok 01a26336-6bd7-77d3-b036-0f31c605b158 (ganda task work review oracle, headless, max-turns 200). Round 2 reviewer grok 01a26342-c832-76c0-a66f-06ea13c45427 (ganda task work review oracle, headless, max-turns 80).

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
