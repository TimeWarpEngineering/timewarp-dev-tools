# Evidence for task 029

Captured by `tests/timewarp-dev-tools-tests/repo-explorer-related-links.browser.cs` with
`RELATED_LINKS_EVIDENCE_DIRECTORY` set to this folder: the Diagrams test host (Release, the fake diagram
providers, both the Repo Explorer and Diagrams pointed at a restored copy of
`tests/fixtures/diagrams/sample-repository`) on a loopback port, headless Chromium at 1280 x 800 with
`prefers-color-scheme` emulated for the theme (the shell's Theme: System follows it). Each screenshot is a
cold load of its URL, taken once the Diagrams link shows and no failure note is left.

- evidence/repo-explorer-types-door-parts-lock.png route /repo-explorer/types/door-parts-lock principal local developer (test host, no sign-in) look at the type pane of Door.Parts.Lock in the light theme: the new Diagrams section under the facts, with the door-parts link (to the class model's Lock element) and its kind Class Models; the declarations and routes sections still render below covers RepoExplorerPage, RepoExplorerDetail, RepoExplorerDetail.razor.css
- evidence/repo-explorer-types-door-parts-lock-dark.png route /repo-explorer/types/door-parts-lock principal local developer (test host, no sign-in) look at the same type pane in the dark theme: the Diagrams heading, link and kind text readable on the dark surface covers RepoExplorerPage, RepoExplorerDetail, RepoExplorerDetail.razor.css
- evidence/repo-explorer-projects-door-model-slices-outside-slices.png route /repo-explorer/projects/door-model/slices/outside-slices principal local developer (test host, no sign-in) look at the slice pane of door-model's Outside slices in the light theme: the Diagrams section lists door (State Machines) and door-parts (Class Models), the two models in the slice's folder source/door-model, above the Types table covers RepoExplorerPage, RepoExplorerDetail, RepoExplorerDetail.razor.css
- evidence/repo-explorer-projects-door-model-slices-outside-slices-dark.png route /repo-explorer/projects/door-model/slices/outside-slices principal local developer (test host, no sign-in) look at the same slice pane in the dark theme covers RepoExplorerPage, RepoExplorerDetail, RepoExplorerDetail.razor.css
