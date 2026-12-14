# Review framework — task 016

**Date:** 2026-12-14
**Host task:** kanban/in-progress/016-use-the-time-warp-software-favicon-in-the-dev-tools-shell/
**Diff scope:** branch `task/016-use-the-time-warp-software-favicon-in-the-dev` vs merge-base `a2e643a` (`master`). Product files: `source/timewarp-dev-tools-shell/components/App.razor`, `source/timewarp-dev-tools-shell/wwwroot/favicon.png`, `tests/timewarp-dev-tools-tests/dev-tools-shell.favicon.cs`. The rest of the diff is the kanban move and the evidence kitchen. The branch is one commit behind `master` (`a303392` land kanban 016, a content-identical task-file rename, 0 lines).
**Plan / brief:** Put the TimeWarp Software logo (`public/assets/logos/logo.png`, SHA-256 `1b48c88c93c4d7dcf2944556884a17ba41fe4acfa6f6c68680019a5429da1bd8`) in the shell as `wwwroot/favicon.png`, link it from `App.razor` `<head>` through `@Assets`, and prove the prerendered page serves that PNG. No version bump and no release.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle grok `01a27239-93b5-7842-8acc-188d1b7e1783`; implementer claude `27c81da4-b8a4-4708-b224-351f8d19bbea`, `ce1b66eb-ee39-40f0-91d9-81478529ae11`

## Budget (by-diff)

- Lines changed: 259
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
