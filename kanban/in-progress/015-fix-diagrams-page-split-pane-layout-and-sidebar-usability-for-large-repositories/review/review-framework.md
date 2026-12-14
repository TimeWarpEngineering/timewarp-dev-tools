# Review framework — task 015

**Date:** 2026-12-14
**Host task:** kanban/in-progress/015-fix-diagrams-page-split-pane-layout-and-sidebar-usability-for-large-repositories/
**Diff scope:** branch `task/015-fix-diagrams-page-split-pane-layout-and-sidebar` vs `master` (commits through `dc47aa4`), plus the untracked `review/` kitchen
**Plan / brief:** task.md — bound `/diagrams` to the shell viewport, scroll the sidebar on its own, stack Show source full width, and make a long list filterable
**Effort:** 3 (by diff size; roster is general only)
**Reviewer roster:** general
**Session IDs:** grok review session 01a27277-6d58-72b2-92c5-abd0851684fc (2026-12-14). Implementer sessions are on task.md.

## Budget (by-diff)

- Lines changed: 3057
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
- Judge the listed evidence screenshots as product pages (title, placement, copy), not only the diff
