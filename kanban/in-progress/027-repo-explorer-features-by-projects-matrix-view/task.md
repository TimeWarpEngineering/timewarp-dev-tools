# Repo Explorer: Features by projects matrix view

T9 of task 018's follow-up table (card `027`). Depends on `020`.

## Description

The tree shows one project at a time, and a slice label recurring across projects is invisible. In
`timewarp-architecture`, 20 of 42 slice labels appear in more than one project. Task 018's Option C
drew that as a matrix; it lost as a frame but its matrix is worth a view (T9).

## Requirements

- A view on the page that renders slice labels against projects, with the type count in each cell.
  A project with no slice for a label leaves the cell empty; a project outside slices is a row of
  its own at the end.
- A cell with types links to the slice pane from `020`; a row and column header links to the project
  and to the label's slices.
- Sort: labels by total types, projects in `RepositoryMap` order. A filter narrows rows to labels
  that match, and hide-tests applies as it does in the sidebar.
- The matrix is reachable from the page without losing the tree's selection; switching views keeps
  the URL the person came from, and Back returns.
- On `timewarp-architecture` the matrix is readable at 1886 and at 1280: measure cells that need
  truncation and record it in `## Results`.
- No version bump and no release.

## Acceptance criteria

- [x] The matrix shows labels against projects with type counts, and an "outside slices" row.
- [x] Cells, headers and rows link to the slice, label and project views.
- [x] The filter narrows labels, hide-tests applies, and a label's total is visible.
- [x] Switching views and Back keep the previous selection.
- [x] `timewarp-architecture` is readable at 1886 and 1280, with the measurement in `## Results`.
- [x] bUnit test for cell counts and the outside-slices row; Playwright test for the view switch and links.
- [x] Evidence screenshots in both themes.
- [x] `./bin/dev build` green and existing runfiles pass.

## Checklist

- [x] Matrix view and cells
- [x] Links, filter, hide tests
- [x] View switching and measurement
- [x] Tests and evidence

## Depends on

- 020

## Session

- Created: ses_d8322d261ffe1uYI44tW99M5wH (2026-12-16)

## Notes

- Design input: `kanban/done/018-…/design/options.md` (Option C), `recommendation.md` (T9), and
  `design/mockups/endpoint-atlas.html` opened from disk.
- Option C's route "family" idea (grouping requests by a name prefix) is not part of this card. The
  map does not record that relation, and the recommendation defers it.
