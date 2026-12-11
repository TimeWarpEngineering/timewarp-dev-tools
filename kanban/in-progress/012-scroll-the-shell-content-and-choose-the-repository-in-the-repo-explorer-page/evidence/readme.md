# Evidence

Standalone host, Release build, Chromium at 1886 by 1030 with scroll bars shown (Playwright's `--hide-scrollbars` default removed).

- evidence/repo-explorer-dark.png route /repo-explorer principal anonymous local developer (no authentication) look at the dark theme scrolled by mouse wheel to the last project of this repository's map, the dark scroll bar at the right edge of the content area, and the header and navigation still in place
- evidence/repo-explorer-light.png route /repo-explorer principal anonymous local developer (no authentication) look at the same page in the light theme after a fresh page load: the chosen repository survived the reload, the light scroll bar shows, and the header and navigation stay in place
- evidence/repo-explorer-browse.png route /repo-explorer principal anonymous local developer (no authentication) look at the path box, the Browse... control open on tests/fixtures/repo-explorer listing folders only, and sample-repository marked .slnx with its own Open button
- evidence/repo-explorer-no-repository.png route /repo-explorer principal anonymous local developer (no authentication) look at the host started with no configured path: the chooser (path box, Open, Browse...) shows above the missing-path message
- evidence/about.png route /about principal anonymous local developer (no authentication) look at another plugin in the same shell layout (dark theme): header and navigation unchanged
