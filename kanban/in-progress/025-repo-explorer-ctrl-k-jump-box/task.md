# Repo Explorer: Ctrl+K jump box

T7 of task 018's follow-up table (card `025`). Depends on `020`.

## Description

The tree answers "where is this project" and the filter narrows it, but finding one type by name in
3,843 types still means remembering which project and slice it lives in. Task 018's Option B was
search-first; it lost as a frame but won as the filter's upgrade (T7).

## Requirements

- `Ctrl+K` (and `Cmd+K`) opens a jump box from anywhere on the page; `Escape` closes it and returns
  focus where it was.
- Ranked search over types, routes, slices and projects. Ranking: exact match, then prefix, then
  substring, then capital-initials (`CRH` matches `CreateRoleHandler`). Ties break by project order
  in the map, then by name.
- Scope chips filter the result kinds (types, routes, slices, projects) and show each kind's count.
- The highlighted result previews its facts (kind, project › slice, `path:line`); Enter opens it as
  the tree selection and deep link from `020`/`021`, so Back and Forward work.
- Results are capped with a stated total; typing stays responsive on 3,843 types.
- The box is reachable from the keyboard only, and works in both themes.
- No version bump and no release.

## Acceptance criteria

- [x] `Ctrl+K` and `Cmd+K` open the box, `Escape` closes it, and focus returns.
- [x] Exact, prefix, substring and capital-initials searches rank as above, on `timewarp-architecture`, with the measurement in `## Results`.
- [x] Scope chips filter results and show counts; the cap and total are visible.
- [x] Enter opens the result as the tree selection and URL, and Back returns.
- [x] Typing in 3,843 types stays responsive, and the box works in both themes.
- [x] bUnit tests for ranking and scopes; Playwright test for open, search, Enter and Back.
- [x] Evidence screenshots in both themes.
- [x] `./bin/dev build` green and existing runfiles pass.

## Checklist

- [x] Jump box and shortcut
- [x] Ranking, scopes and preview
- [x] Open as selection and deep link
- [x] Tests, measurement and evidence

## Depends on

- 020

## Session

- Created: ses_d8322d261ffe1uYI44tW99M5wH (2026-12-16)

## Notes

- Design input: `kanban/done/018-…/design/options.md` (Option B), `recommendation.md` (T7), and
  `design/mockups/jump.html` opened from disk.
- Option B's `?q=` link is not part of this card: D2 keeps state out of the URL beyond the node
  path, and the node path already opens the result.
