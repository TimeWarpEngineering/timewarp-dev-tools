# Repo Explorer: flag projects whose slice root matches nothing

T8 of task 018's follow-up table (card `026`). Depends on `019`.

## Description

43 of the 55 projects in `timewarp-architecture` have a `SliceRoot`, or a default one, that matches
no namespace in the project. They are shown quietly as "Outside slices", so the map looks like the
repository has very few slices when the real problem is a missing `TimeWarpSliceRoot`. Task 018 chose
(D5) to flag them, as a fact about the map rather than a rule the plugin enforces.

## Requirements

- The map records, per project, whether its slice root matched any namespace, and the builder does
  not invent a match.
- The project row in the overview and the project in the tree show the flag with a short hint:
  the slice root it looked for and "set `TimeWarpSliceRoot`".
- The overview states how many projects are outside slices out of the total, so the 43 of 55 is
  visible without opening projects.
- The "Outside slices" grouping stays; nothing is hidden or reclassified.
- The counts for this repository and `timewarp-architecture` go in `## Results`.
- No version bump and no release.

## Acceptance criteria

- [ ] `RepositoryMap` carries the unmatched flag per project, and a fixture test proves a matched project is not flagged and an unmatched one is.
- [ ] The overview and the tree show the flag and hint on the flagged projects only.
- [ ] The overview states the outside-slices count and the total.
- [ ] `timewarp-architecture`'s and this repository's counts are in `## Results`.
- [ ] Evidence screenshot of a flagged project in both themes.
- [ ] `./bin/dev build` green and existing runfiles pass.

## Checklist

- [ ] Match fact on the project map
- [ ] Flag and hint in overview and tree
- [ ] Counts and evidence

## Depends on

- 019

## Session

- Created: ses_d8322d261ffe1uYI44tW99M5wH (2026-12-16)

## Notes

- Decision D5 in `kanban/done/018-…/design/recommendation.md`. The 43-of-55 figure is from that
  document's mockup data; re-measure rather than trusting it.
- The slice rule stays task 003's: the namespace under `TimeWarpSliceRoot` (default
  `{RootNamespace}.Features`), with trailing `Pages`, `Components` and `Application` stripped. This
  card reports the miss; it does not change the rule.
