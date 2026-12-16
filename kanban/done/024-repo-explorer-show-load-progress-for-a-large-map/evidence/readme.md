# Evidence, task 024

Standalone host from this worktree (Release build, port 5391), started on this repository, then
Change repository → `timewarp-architecture/master` → Open. Viewport 1280 x 800, Chromium headless.

- evidence/repo-explorer.png route /repo-explorer principal local developer (no sign-in) look at the loading line mid-map: "Mapping projects: 10 of 55 done...", the elapsed seconds and the repository being loaded; covers RepoExplorerPage, RepoExplorerPage.razor.css
- evidence/repo-explorer-design-time-build.png route /repo-explorer principal local developer (no sign-in) look at the design-time build stage with the elapsed time moving (7 s) before any project count exists
- evidence/repo-explorer-loaded.png route /repo-explorer principal local developer (no sign-in) look at the finished load: the progress line is gone and the summary shows 55 projects with the total load time
