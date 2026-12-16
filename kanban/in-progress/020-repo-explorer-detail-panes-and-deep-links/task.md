# Repo Explorer: detail panes and deep links

T2 of task 018's follow-up table (card `020`). Depends on `019`.

## Description

Card `019` bounds the Repo Explorer page and gives it a sidebar tree with an overview pane. The
tree can select a node, but nothing shows the node yet and nothing is linkable. This card adds the
project, slice and type panes and gives every node a URL, so a person can send themselves a link and
use Back and Forward (task 018, Option A, T2).

Task 018's decisions that shape this card: **D2** keeps the repository out of the URL — a link
carries the node only, and the host's in-memory repository applies. **D6** drops the old flat list,
so the panes and the tree are the way to the content.

## Requirements

### Panes

- **Project** pane: name, relative path, slice root, type count; its slices with tier and type count;
  its types with kind, name and `path:line`; workspace diagnostics that belong to the project, if
  the map can attribute them.
- **Slice** pane: label, tier, parent project, and its types with kind, name and location.
- **Type** pane: full name, kind, project and slice, `path:line`, and any route that names the type
  as its request or its handler. The full route chain card is card `021`; here a plain list is
  enough.
- Every pane has breadcrumbs (`repository › project › slice › type`) whose parts are links.
- The overview stays the page's base URL, and a repository with no routes still reads as complete.

### Deep links

- Plugin sub-path routes: `projects/{name}`, `projects/{name}/slices/{slug}`, `types/{slug}`, under
  the plugin's existing sub-path (use `{*SubPath:nonfile}`, which rejects a dotted last segment;
  that is why the segments are slugs).
- Slugs are lowercase, stable and reversible: a type's full name and a slice's label become a slug
  by lowercase, then `.`, `` ` ``, `+`, `<`, `>` and `/` to `-`, then collapse repeated `-`. Name the
  exact rule in `## Results` and cover it with a round-trip test.
- Selecting in the tree updates the URL without a page reload, and a load of that URL selects the
  matching node with the tree expanded to it.
- Back and Forward move between panes. A URL that names an unknown project, slice or type shows a
  message in the pane and leaves the tree usable.
- A deep link loads the configured repository first, then resolves the node; the existing loading
  message shows meanwhile. No `?repo=`, and opening a link starts no extra build of another
  repository (D2).

### Scope

- Interactions stay `TimeWarp.State` actions on `RepoExplorerState`.
- No change to the loader, the map model, or the test-project rule from `019`.
- No version bump and no release.

## Acceptance criteria

- [x] Project, slice and type panes show the facts above, each with working breadcrumbs.
- [x] The three routes resolve from a cold load, select the node, expand the tree to it, and keep Back and Forward working.
- [x] The slug rule is documented in `## Results` and has a round-trip test.
- [x] An unknown node shows a message, not an error panel, and the tree keeps working.
- [x] Selecting in the tree changes the URL; reloading that URL restores the same pane.
- [x] A no-route repository and the overview at the base URL both read as complete.
- [x] bUnit tests cover route matching and the slug rule; a Playwright test covers cold deep links, Back/Forward and the unknown-node case.
- [x] Evidence screenshots in both themes at 1886 and 1280.
- [x] `./bin/dev build` green, existing runfiles pass, no version bump and no release.

## Checklist

- [x] Project, slice and type panes with breadcrumbs
- [x] Slug rule and the three sub-path routes
- [x] Tree follows the URL; Back and Forward
- [x] Unknown-node message and cold-link load
- [x] Runfiles, Playwright test, evidence

## Depends on

- 019

## Session

- Created: ses_d8322d261ffe1uYI44tW99M5wH (2026-12-16)

## Notes

- Design input: `kanban/done/018-…/design/options.md` (Option A), `recommendation.md` (D2, D6), and
  `design/mockups/outline.html` opened from disk.
- The handler anchor link `#type-…` from task 003 is retired by `021`, not here; do not delete it
  early or its route table breaks.
- `{*SubPath:nonfile}` refusing a dotted last segment is the reason for slugs; a type's full name
  contains dots.
