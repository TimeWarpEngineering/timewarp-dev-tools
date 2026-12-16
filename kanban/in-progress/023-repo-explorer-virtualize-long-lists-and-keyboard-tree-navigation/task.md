# Repo Explorer: virtualize long lists and keyboard tree navigation

T5 of task 018's follow-up table (card `023`). Depends on `020`.

## Description

`timewarp-architecture` has 3,879 types, 55 projects and 94 routes (re-measured by card `021`). The
tree from `019`–`021` renders every row in an expanded project, slice or route area, works only
with Tab and Enter, and does not scroll a selected row into view: a cold deep link selects a node
that can sit below the sidebar's fold (card `020`'s refactor proposal; its evidence scrolled by hand). Task 018 chose (T5) to virtualize long lists
and to make the tree navigable from the keyboard.

## Requirements

- Render tree rows with `<Virtualize>` past a few hundred visible rows, so an expanded 3,843-type
  repository scrolls smoothly. The threshold and the measurement on `timewarp-architecture` go in
  `## Results`.
- Keyboard: `/` focuses the filter, `Escape` clears it and returns focus to the tree, arrow keys move
  between visible rows, Left/Right fold and unfold, Enter opens the selected node, and Home/End jump.
  Focus stays visible in both themes.
- Filtering and hiding tests keep working with virtualization on, and a filtered tree still scrolls
  to a selected node.
- **Scroll to selected.** When a node becomes selected by a URL (cold load, Back/Forward, a pane
  link) the sidebar scrolls so its row is visible, for project, slice, type and route rows alike. A
  tree click does not jump the sidebar.
- The **Routes** group (card `021`) is part of the same virtualized, keyboard-navigable tree.
- The type list inside a pane keeps its own scroll and its own keyboard reachability.
- No version bump and no release.

## Acceptance criteria

- [x] On `timewarp-architecture`, expanding the largest project and scrolling stays responsive, measured and recorded.
- [x] `/`, `Escape`, arrows, Home/End and Enter work as above, and focus is always visible.
- [x] Filter, hide tests and selection still work with virtualization on, including scroll-to-selected.
- [x] A cold link to a type, a slice and a route deep in `timewarp-architecture` shows the selected row in the sidebar without manual scrolling.
- [x] bUnit test for keyboard movement and fold state; Playwright test for the large list and focus visibility.
- [x] Evidence screenshot of a scrolled, focused row in both themes.
- [x] `./bin/dev build` green and existing runfiles pass.

## Checklist

- [x] Virtualize the tree
- [x] Keyboard navigation and focus
- [x] Tests, measurement and evidence

## Depends on

- 020

## Session

- Created: ses_d8322d261ffe1uYI44tW99M5wH (2026-12-16)

## Notes

- Design input: `kanban/done/018-…/design/options.md` (Option A), `recommendation.md` (T5).
- Task 015's Diagrams sidebar is the nearby precedent for a filtered, collapsible list; check
  whether its filter input already sets a keyboard convention worth matching.
