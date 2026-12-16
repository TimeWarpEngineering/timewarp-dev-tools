# Repo Explorer: virtualize long lists and keyboard tree navigation

T5 of task 018's follow-up table (card `023`). Depends on `020`.

## Description

`timewarp-architecture` has 3,843 types and 55 projects. The tree from `019` renders every type in
an expanded slice, and works only with Tab and Enter. Task 018 chose (T5) to virtualize long lists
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
- The type list inside a pane keeps its own scroll and its own keyboard reachability.
- No version bump and no release.

## Acceptance criteria

- [ ] On `timewarp-architecture`, expanding the largest project and scrolling stays responsive, measured and recorded.
- [ ] `/`, `Escape`, arrows, Home/End and Enter work as above, and focus is always visible.
- [ ] Filter, hide tests and selection still work with virtualization on, including scroll-to-selected.
- [ ] bUnit test for keyboard movement and fold state; Playwright test for the large list and focus visibility.
- [ ] Evidence screenshot of a scrolled, focused row in both themes.
- [ ] `./bin/dev build` green and existing runfiles pass.

## Checklist

- [ ] Virtualize the tree
- [ ] Keyboard navigation and focus
- [ ] Tests, measurement and evidence

## Depends on

- 020

## Session

- Created: ses_d8322d261ffe1uYI44tW99M5wH (2026-12-16)

## Notes

- Design input: `kanban/done/018-…/design/options.md` (Option A), `recommendation.md` (T5).
- Task 015's Diagrams sidebar is the nearby precedent for a filtered, collapsible list; check
  whether its filter input already sets a keyboard convention worth matching.
