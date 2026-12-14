# Evidence for task 015

Captured by `tests/timewarp-dev-tools-tests/diagrams-layout.browser.cs` (Playwright, headless Chromium,
1280 x 800) against the standalone host (Release) reading a copy of
`tests/fixtures/diagrams/many-repository` (45 catalog entries, 8 test models hidden by default), with
`DIAGRAMS_EVIDENCE_DIRECTORY` pointing here. The host has no sign-in, so every page is anonymous.

- evidence/diagrams-long-list-dark.png route /diagrams principal anonymous (no auth) look at the list scrolled to the bottom with the last item (vehicle-registry) selected and its drawing fully visible beside it, dark theme
- evidence/diagrams-long-list-light.png route /diagrams principal anonymous (no auth) look at the same scrolled list and visible drawing in the light theme
- evidence/diagrams-show-source-dark.png route /diagrams principal anonymous (no auth) look at Show source stacked under the diagram at the column's full width, the drawing refitted to the shorter stage (all three states inside it), and the source list scrolled to its right end so the long fixture comment ends inside the pane, dark theme
- evidence/diagrams-show-source-light.png route /diagrams principal anonymous (no auth) look at the same refitted drawing and source list scrolled to the end of its longest line, light theme

The files below were captured with `playwright-cli` (headless Chromium, 1280 x 800, system light
theme) against `./bin/dev run tests/fixtures/diagrams/many-repository`, one per touched page or
component file. The two source-pane shots were retaken in the review round 1 fix pass (M1, M2).

- evidence/diagrams-page.png route /diagrams principal anonymous (no auth) look at DiagramsPage with the list scrolled to the bottom, vehicle-registry selected, and its drawing fully on screen beside the list (no page scroll)
- evidence/diagram-viewport.png route /diagrams principal anonymous (no auth) look at DiagramViewport filling the bounded diagram column with the list hidden (Show list button), toolbar and SVG stage both in view
- evidence/diagram-source-pane.png route /diagrams principal anonymous (no auth) look at DiagramSourcePane stacked under the diagram at the column's full width with delivery-confirmation refitted to the shorter stage (Pending, Active, Finished all inside it); the long comment lines run past the pane and scroll sideways (scroll width 1002 px, client width 674 px; headless Chromium hides the scrollbar)
- evidence/diagram-source-pane-scrolled.png route /diagrams principal anonymous (no auth) look at the same source list scrolled to its right end: the long fixture comments end inside the pane, nothing is clipped
- evidence/plugin-host.png route /repo-explorer principal anonymous (no auth) look at PluginHost on a tall page: Repo Explorer still overflows and scrolls inside the content area as before
- evidence/diagrams-viewport.png route /diagrams principal anonymous (no auth) look at the diagrams-viewport.js refit: right after Show source opens, delivery-confirmation is refitted (zoom 59%) to the shorter stage, so Pending, Active and Finished all sit inside it with nothing cut at the bottom edge (captured with `playwright-cli` from `./bin/dev run` on the many-repository fixture, 1280 x 800, light theme)
