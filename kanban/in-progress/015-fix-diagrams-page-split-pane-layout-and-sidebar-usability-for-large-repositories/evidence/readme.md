# Evidence for task 015

Captured by `tests/timewarp-dev-tools-tests/diagrams-layout.browser.cs` (Playwright, headless Chromium,
1280 x 800) against the standalone host (Release) reading a copy of
`tests/fixtures/diagrams/many-repository` (45 catalog entries, 8 test models hidden by default), with
`DIAGRAMS_EVIDENCE_DIRECTORY` pointing here. The host has no sign-in, so every page is anonymous.

- evidence/diagrams-long-list-dark.png route /diagrams principal anonymous (no auth) look at the list scrolled to the bottom with the last item (vehicle-registry) selected and its drawing fully visible beside it, dark theme
- evidence/diagrams-long-list-light.png route /diagrams principal anonymous (no auth) look at the same scrolled list and visible drawing in the light theme
- evidence/diagrams-show-source-dark.png route /diagrams principal anonymous (no auth) look at Show source stacked under the diagram at the column's full width, dark theme
- evidence/diagrams-show-source-light.png route /diagrams principal anonymous (no auth) look at Show source stacked under the diagram at full width, light theme

The four files below were captured with `playwright-cli` (headless Chromium, 1280 x 800, system light
theme) against `./bin/dev run tests/fixtures/diagrams/many-repository`, one per touched page or
component file.

- evidence/diagrams-page.png route /diagrams principal anonymous (no auth) look at DiagramsPage with the list scrolled to the bottom, vehicle-registry selected, and its drawing fully on screen beside the list (no page scroll)
- evidence/diagram-viewport.png route /diagrams principal anonymous (no auth) look at DiagramViewport filling the bounded diagram column with the list hidden (Show list button), toolbar and SVG stage both in view
- evidence/diagram-source-pane.png route /diagrams principal anonymous (no auth) look at DiagramSourcePane stacked under the diagram at the column's full width, each pane scrolling on its own
- evidence/plugin-host.png route /repo-explorer principal anonymous (no auth) look at PluginHost on a tall page: Repo Explorer still overflows and scrolls inside the content area as before
