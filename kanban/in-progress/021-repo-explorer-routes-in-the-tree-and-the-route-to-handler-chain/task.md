# Repo Explorer: routes in the tree and the route to handler chain

T3 of task 018's follow-up table (card `021`). Depends on `020`.

## Description

Routes are the Repo Explorer's most useful fact: a route, the request type it takes, and the type
that handles it. Today they are a flat table at the top of the page whose handler cell links to an
anchor in one long list — findable only by scrolling, and only on a repository that has routes.

Task 018 chose to make the chain a first-class object (Option A with C's chain card). This card puts
**Routes** in the tree, replaces the anchor link with a real route pane, and retires the flat table
and its anchors (D6).

## Requirements

- **Tree group.** A **Routes** group above Projects, grouped by area (the first template segment
  after the configured prefix, or the whole template when there is only one), each area with a
  count. A route whose handler is missing keeps a marker. The group is absent when the repository
  has no routes, and the overview says 0 routes.
- **Route pane.** Verb, template, request type (linked to its type pane), handler type (linked to
  its type pane), the handler's location, the other verbs declared on the same template, and the
  rest of its area. Breadcrumbs `repository › routes › area › verb template`.
- **Chain card.** One compact card that reads verb + template → request → handler, with each type
  linking to its pane. This is the route → request → handler chain the mockups draw.
- **Links.** Server-side sub-path routes `routes/{verb}/{template-slug}` in the same slug family as
  `020`. A route link resolves from a cold load, selects the route, and expands the tree to it.
- **Retire the old.** Remove the flat routes table, the `#type-…` anchors and the anchor-based
  handler link once the route pane can reach the same handler. Nothing else on the page may depend
  on them.
- **Scale.** On `timewarp-architecture` (92 routes) the tree group scrolls inside the sidebar and a
  route pane opens in a usable time; measure it and record it in `## Results`.
- Interactions stay `TimeWarp.State` actions on `RepoExplorerState`. No loader or map change. No
  version bump and no release.

## Acceptance criteria

- [x] The tree has a Routes group by area with counts and missing-handler markers; a repository with no routes shows no group and 0 routes.
- [x] The route pane shows the chain, the other verbs on the template, the area, and links to both types' panes.
- [x] A `routes/{verb}/{template-slug}` link resolves from a cold load and selects the route.
- [x] The flat routes table, the `#type-…` anchors and the anchor handler link are gone, and nothing depends on them.
- [x] `timewarp-architecture`'s 92 routes stay usable, with the measurement in `## Results`.
- [x] bUnit tests cover area grouping, the missing-handler marker and route link matching; a Playwright test covers the route pane and a cold route link.
- [x] Evidence screenshots in both themes at 1886 and 1280, including one route chain on `timewarp-architecture`.
- [x] `./bin/dev build` green, existing runfiles pass, no version bump and no release.

## Checklist

- [x] Routes group in the tree with areas, counts and markers
- [x] Route pane and chain card with links
- [x] `routes/{verb}/{template-slug}` links
- [x] Remove the table, anchors and anchor link
- [x] Measure `timewarp-architecture`, tests, evidence

## Depends on

- 020

## Session

- Created: ses_d8322d261ffe1uYI44tW99M5wH (2026-12-16)

## Notes

- Design input: `kanban/done/018-…/design/options.md` (Option A with C's chain), `recommendation.md`
  (T3), and `design/mockups/outline.html` plus `endpoint-atlas.html` from disk.
- The route rule stays what task 003 shipped: `[ApiRoute("api/…", HttpVerb.X)]`, with the handler
  matched on `IRequestHandler<TRequest, TResponse>`. This card changes presentation, not mapping.
- This repository has 0 routes; `timewarp-architecture` has 92. Both states must look deliberate.
