# Work: 021 Repo Explorer routes in the tree and the route to handler chain

## Goal (implementer restatement)

Today a route is a row in a flat table on the overview, and its handler cell links to the handler's
type pane with a `#type-…` anchor that targets an element id on the tree's type row. This card makes
the route a node of its own: it sits in the sidebar tree, it has a pane, and it has a URL. The flat
table, the element ids and the anchor link go away.

Acceptance, in my words:

- **Tree.** Above Projects, a **Routes** group whose children are areas. An area is the first
  template segment after the `api/` prefix the route rule reads; a template with one segment (or
  only the prefix) is its own area. Each area row shows its route count and opens to list its
  routes (verb and template). A route with no handler carries a visible marker. A repository with no
  routes has no Routes group at all, and the overview still says 0 routes.
- **Route pane.** Verb, template, area, the request type (a link to its type pane), the handler type
  (a link to its type pane) and the handler's `path:line`, the other verbs declared on the same
  template, and the rest of the route's area, each a link to its route pane. Breadcrumbs read
  `repository › routes › area › VERB template`.
- **Chain card.** One compact card: VERB template → request → handler, each type linking to its
  pane; a missing handler shows as a marked card, not a link.
- **Links.** `routes/{verb}/{template-slug}` under `/repo-explorer`, the slug in the same family
  as card 020's (lowercase, fold, collapse). A cold load of that URL waits for the map, selects the
  route and opens its area in the tree. A tree click on a route puts its URL in the address bar with
  no reload, and Back and Forward follow.
- **Retire the old.** No routes table on the overview, no `id="type-…"` on tree rows, no `#type-…`
  link anywhere, no `:target` style; nothing else on the page leans on them. `TypeMap.Anchor` stays
  as the map's unique type id (the tree key reads it); the map records do not change.
- **Scale.** On `timewarp-architecture` (92 routes) the Routes group scrolls with the sidebar and a
  route pane opens fast; the time is measured and recorded below.
- Every interaction is a `RepoExplorerState` action. No loader, map record or route rule change. No
  version bump, no release.
- **Tests and evidence.** bUnit tests for area grouping, the missing-handler marker and route link
  matching; a Playwright test for the route pane and a cold route link; screenshots in both themes
  at 1886 and 1280, one of them a route chain on `timewarp-architecture`; `./bin/dev build` green
  and the existing Repo Explorer runfiles pass.
