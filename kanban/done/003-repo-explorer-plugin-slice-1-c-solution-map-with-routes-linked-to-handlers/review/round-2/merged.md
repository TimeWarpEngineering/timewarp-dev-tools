# Round 2 — merged findings
**Date:** 2026-12-11
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-dev-tools-repo-explorer/map/slice-rule.cs:55
- Description: Round 1: `SliceRule.Assign` marked Platform when the first segment was `Applications`, so `MyApp.Features.Applications.Widgets` was Platform while TWA0009's `SliceOf` (`id == PlatformSliceId`) is Product for that id. The fix compares the whole id after stripping trailing `Pages`, `Components`, and `Application`. `slice-rule.assign.cs` covers `Applications.Widgets` as Product and `Applications.Application` as Platform id `Applications`.
- Suggestion: none remaining.
- Source: general
- Disposition notes: Fixed in `677aeec`. Re-checked on the post-fix diff. The assertions were added; none were loosened.

### M2 — Severity: nit — Status: fixed
- File: kanban/in-progress/003-repo-explorer-plugin-slice-1-c-solution-map-with-routes-linked-to-handlers/evidence/readme.md:3
- Description: Round 1: `evidence/repo-explorer.png` was an older capture (2,465 ms, pre-region line numbers) cited as the same render as the other two shots. The file is deleted. Results and `evidence/readme.md` cite the two remaining shots only.
- Suggestion: none remaining.
- Source: general
- Disposition notes: Fixed in `677aeec`. The file is absent from the evidence directory. The two remaining shots still match the current fixture (see Evidence).

## Duplicates / conflicts

- One reviewer. M1 and M2 keep their round 1 ids. No new findings.

## Evidence

Viewed as product pages. Both shots are the fixture repository at `/repo-explorer` in the DevTools shell (Repo explorer selected, About under it, Theme: System). They agree with each other: load time 2,547 ms, the same four routes, and the same type lines. The M1 fix does not change this render. `Sample.Features.Applications` is still the whole id `Applications`, so Applications stays Platform.

- `evidence/imports.png` — first viewport. The title "Repo explorer" matches the nav label and the body (routes, then projects and slices). The repository path sits beside the title and wraps; Reload stays on the right. The summary reads `sample-repository.slnx: 2 projects, 21 types, 4 routes, loaded in 2,547 ms.` The routes table has four rows: three handler links and "No handler" on `DELETE api/todos/{TodoId}`. Project cards for sample-application (5 types) and the start of sample-contracts show Admin.Roles, Todos, and Outside slices with tiers Product and Outside, then Applications Platform and the start of Substrate. Copy matches the fixture. The viewport ends at the Substrate heading.
- `evidence/repo-explorer-page.png` — the same page, full. Same title, summary, and routes. sample-contracts continues through Applications (Platform, `ApplicationState` at `application-state.cs:11`), Substrate (`BaseComponent` at `base-component.cs:11`), and Outside slices (`HttpVerb` at `foundation.cs:11`, `ApiRouteAttribute` at `foundation.cs:19`, `IRequest` at `foundation.cs:27`, `IRequestHandler<TRequest, TResponse>` at `foundation.cs:29`). Those lines are the start of each declaration, including a leading attribute. Placement is routes first, then project cards. The tier word repeats the heading on Substrate; every group shows its tier, and the tier is the muted span, so that repetition is not a finding.
