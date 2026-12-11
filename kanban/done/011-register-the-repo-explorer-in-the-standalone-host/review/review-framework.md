# Review framework — task 011

**Date:** 2026-12-11
**Host task:** kanban/in-progress/011-register-the-repo-explorer-in-the-standalone-host/
**Diff scope:** branch `task/011-register-the-repo-explorer-in-the-standalone-host` vs merge-base `eb56c60` (`master`). Product files: `readme.md`, `source/timewarp-dev-tools-host/global-usings.cs`, `source/timewarp-dev-tools-host/program.cs`, `source/timewarp-dev-tools-host/timewarp-dev-tools-host.csproj`, `tools/dev-cli/endpoints/run-command.cs`, `tests/timewarp-dev-tools-tests/standalone-host.browser.cs`, `tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs`, `tests/timewarp-dev-tools-tests/state-plugin.render.cs`. The rest of the diff is the kanban move and the implementer kitchen. The branch is one commit behind `master` (`727c0e8` land kanban 011, a content-identical task-file rename).
**Plan / brief:** Register the Repo Explorer in the unpacked standalone host, ahead of About, and let `./bin/dev run [path]` map a repository (default: this one) through `RepoExplorer:RepositoryRoot`. No State plugin, no version bump, no release, no host package.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle grok `01a263cc-6145-7253-9a7a-f4d47893cbfc`; implementer claude `1de87712-9301-4dbb-a8e3-123b4cf27138`

## Budget (by-diff)

- Lines changed: 281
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
