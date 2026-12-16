# Round 1 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

None.

## Duplicates / conflicts

None. One reviewer.

## Evidence

Each file below was opened and judged as a product page (title against the content, placement, and copy), not from the diff alone.

### evidence/repo-explorer-dark.png

Title "Repo explorer" matches the solution overview: the path is timewarp-architecture, and the stats read 55 projects, 3,882 types, 94 routes, loaded in 33,475 ms, the same map the Results measurement records. The changed surface is the sidebar. The filter placeholder is "Filter routes, projects, slices, types (/)", Hide tests reads "(22 projects hidden)", and a light 2 px focus ring sits on the type row IWebServerApiService (kind "interface"). The ring is inside the row, under the sticky filter, with more type rows and then collapsed projects (yarp, foundation-*) below, so the list is scrolled rather than parked at the top. The detail pane stays on the solution overview, which is what keyboard focus without selection should show. Long type names ellipsize; the focused name fits. No title, placement, or copy mismatch.

### evidence/repo-explorer-light.png

The same overview and the same scrolled sidebar in the light theme. Title and stats match the dark shot. The focus ring on IWebServerApiService is a dark outline on the light surface and is fully visible. "Theme: System" with a light canvas is the system theme resolved light. Placement and copy match the dark page.

### evidence/repo-explorer-types-timewarp-architecture-web-spa-statejsoncontext.png

Title "Repo explorer" and the pane heading TimeWarp.Architecture.Web.Spa.StateJsonContext match the breadcrumb (timewarp-architecture, web-spa, Outside slices, StateJsonContext) and the location `source/container-apps/web/projects/web-spa/state-json-context.cs:26`. The sidebar's selected row is StateJsonContext, in view, with the following projects under it. That is a row near the end of a short open list (Results: row 168 of 179): scroll-into-view cannot center it, and the shot shows it in view rather than clipped. The line "No [ApiRoute] route names this type as its request or its handler." matches a type that is not a route handler. The detail pane is at its top while the sidebar is scrolled to the row, so the two panes scroll apart.
