# Repo Explorer: recent repositories in the chooser

T4 of task 018's follow-up table (card `022`). Depends on `019`.

## Description

The **Change repository…** popover from `019` remembers one repository only: the one the host is
mapping. Switching between two repositories means typing or browsing the path again. Task 018 chose
(D3) a short list of repositories mapped since the host started, in memory.

## Requirements

- The chooser popover lists repositories mapped since the host started, most recent first, without
  duplicates, capped at eight, including the configured repository when it has been mapped.
- Picking one loads it exactly as typing its path does now; a repository that has since disappeared
  shows the existing message and stays in the list.
- The list lives in `RepositoryExplorer`, in memory. It is gone on restart, is not written to
  localStorage or a settings file, and is not in the URL (D2).
- The popover remains usable at 1280, and the list is keyboard reachable.
- No version bump and no release.

## Acceptance criteria

- [x] Two repositories opened in one host run both appear, most recent first, once each.
- [x] Picking a recent repository loads its map without typing a path.
- [x] A restart shows only the configured repository; nothing is persisted.
- [x] A removed path shows the existing message and the list keeps working.
- [x] bUnit test for the list's order, dedupe, cap and reload behavior; existing runfiles pass.
- [x] Evidence screenshot of the popover with the list.
- [x] `./bin/dev build` green, no version bump and no release.

## Checklist

- [x] Recent list in `RepositoryExplorer`
- [x] Popover rendering and pick behavior
- [x] Tests and evidence

## Depends on

- 019

## Session

- Created: ses_d8322d261ffe1uYI44tW99M5wH (2026-12-16)

## Notes

- Decision D3 in `kanban/done/018-…/design/recommendation.md`. The eight-item cap is a starting
  number; change it only if the popover needs the room.
- This card deliberately does not add `?repo=`. D2 keeps the repository out of the URL.
