# Round 1 — merged findings
**Date:** 2026-12-11
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/timewarp-dev-tools-repo-explorer/map/slice-rule.cs:53
- Description: TWA0009 marks Platform only when the slice id is exactly `Applications`. `SliceRule.Assign` marks Platform whenever the first segment is `Applications`, so a namespace such as `MyApp.Features.Applications.Widgets` is tier Platform here and tier Product in `SliceIsolationAnalyzer.SliceOf`. The fixture only covers the exact id, where both agree. Checked by reading `source/analyzers/timewarp-architecture-convention-analyzers/slice-isolation-analyzer.cs` in timewarp-architecture `master` (the `id == PlatformSliceId` test near the end of `SliceOf`). No command was run.
- Suggestion: Compare the whole id to `Applications` after stripping `Pages`, `Components`, and `Application`. Cover `MyApp.Features.Applications.Widgets` as Product id `Applications.Widgets` in `tests/timewarp-dev-tools-tests/slice-rule.assign.cs`.
- Source: general
- Disposition notes:

### M2 — Severity: nit — Status: open
- File: kanban/in-progress/003-repo-explorer-plugin-slice-1-c-solution-map-with-routes-linked-to-handlers/evidence/repo-explorer.png:1
- Description: `evidence/repo-explorer.png` does not match the current page. It shows 2,465 ms and pre-region line numbers (GetRoleHandler at `roles-handlers.cs:6`; the class is now line 14). The other two shots show 2,547 ms and the current lines. Results cite all three as one render.
- Suggestion: Replace that file with a current capture, or drop it from Results and keep the two shots that match the source.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Viewed as product pages. Both required shots are the fixture repository at `/repo-explorer` in the DevTools shell (Repo explorer selected, About under it, Theme: System).

- `evidence/imports.png` — first viewport. Title "Repo explorer" matches the nav label and the body (routes, then projects and slices). The repository path sits beside the title and wraps; Reload stays on the right. The summary reads `sample-repository.slnx: 2 projects, 21 types, 4 routes, loaded in 2,547 ms.` The routes table has four rows: three handler links and "No handler" on `DELETE api/todos/{TodoId}`. Project cards for sample-application and the start of sample-contracts show slice headings Admin.Roles, Todos, and Outside slices with tier labels Product and Outside. Copy matches the fixture. The viewport ends at the Substrate heading.
- `evidence/repo-explorer-page.png` — the same page, full. Same title, summary, and routes. sample-contracts continues through Applications (Platform), Substrate, and Outside slices, including ApiRouteAttribute, HttpVerb, IRequest, and IRequestHandler. Type locations match the current files (GetRoleHandler at `roles-handlers.cs:14`, CreateTodoApplication at `todos-handlers.cs:20`, ApplicationState at `application-state.cs:11`). Placement is routes first, then project cards. The tier word repeats the heading on Substrate and on Outside slices; every group shows its tier, and the tier is the muted span, so that repetition is not a finding.
- `evidence/repo-explorer.png` — also opened, because Results cite it. Same chrome and the same four routes, but load time 2,465 ms and line numbers from before the Purpose and Design regions. See M2. It is not a second product page; it is an earlier capture of this one.
