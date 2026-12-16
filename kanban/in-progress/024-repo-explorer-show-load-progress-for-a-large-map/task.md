# Repo Explorer: show load progress for a large map

T6 of task 018's follow-up table (card `024`). Depends on `019`.

## Description

`timewarp-architecture` takes 63,097 ms to map: a design-time build and then every project. The page
says "Loading the repository..." for that whole minute with no sign of movement, so a slow load and
a hung host look the same. Task 018 chose (T6) to report the stages the loader already goes through.

## Requirements

- The loader reports stages: opening the solution, the design-time build, and mapping project n of N.
  A stage with no count (the design-time build) reports start and completion only.
- The page shows the current stage, the project count as it advances, and elapsed time. A finished
  load shows the existing summary with its total time; a failed load still shows the existing
  message.
- Progress is `TimeWarp.State` on `RepoExplorerState`, so it survives a page re-render during the
  load, and a cancelled or superseded load does not leave a stale stage on the page.
- Measure the stage boundaries against `timewarp-architecture` and record them in `## Results`.
- No version bump and no release.

## Acceptance criteria

- [ ] On `timewarp-architecture`, the page shows the stage, the advancing project count and elapsed time, with the boundaries recorded in `## Results`.
- [ ] A finished load shows the summary and total time; a failed load shows the existing message, not a stuck progress line.
- [ ] Changing the repository mid-load leaves no stale stage on the new load.
- [ ] Test covers the stage sequence on a fixture and the superseded-load case.
- [ ] Evidence screenshot of a load in progress on `timewarp-architecture`.
- [ ] `./bin/dev build` green and existing runfiles pass.

## Checklist

- [ ] Loader stages
- [ ] Page progress and elapsed time
- [ ] Superseded and failed loads
- [ ] Measurement, test and evidence

## Depends on

- 019

## Session

- Created: ses_d8322d261ffe1uYI44tW99M5wH (2026-12-16)

## Notes

- Design input: `kanban/done/018-…/design/recommendation.md` (T6, "What A defers"). The 63 s figure
  comes from the 2026-12-16 measurement in `design/options.md`.
- Task 012's `RepositoryExplorer.LatestAsync` already orders overlapping loads; the stages must
  respect it rather than adding a second source of truth.
