# Evidence: task 019

Captured 2026-12-16 with playwright-cli against this branch's standalone host (Release build, port
5391) mapping `timewarp-architecture` at `960ee245c` (55 projects, 3,843 types, 92 routes), except
the last line, which maps this repository (0 routes). Every screenshot shows `RepoExplorerPage.razor`
and its `RepoExplorerPage.razor.css`.

- evidence/repo-explorer.png route /repo-explorer principal local developer (no sign-in) look at the dark theme at 1886 x 1030: bar with counts, collapsed tree (33 of 55, 22 test projects hidden), web-application › Admin.Roles open with CreateRole.Handler selected, its one-line summary above the overview; covers RepoExplorerPage, RepoExplorerPage.razor.css
- evidence/repo-explorer-light-1886.png route /repo-explorer principal local developer (no sign-in) look at the same state in the light theme at 1886 x 1030; covers RepoExplorerPage, RepoExplorerPage.razor.css
- evidence/repo-explorer-dark-1280.png route /repo-explorer principal local developer (no sign-in) look at the dark theme at 1280 x 800: the bar wraps to two lines, the summary stays one line with the path cut by an ellipsis, both panes end inside the window; covers RepoExplorerPage, RepoExplorerPage.razor.css
- evidence/repo-explorer-light-1280.png route /repo-explorer principal local developer (no sign-in) look at the light theme at 1280 x 800; covers RepoExplorerPage, RepoExplorerPage.razor.css
- evidence/repo-explorer-change-repository-1280.png route /repo-explorer principal local developer (no sign-in) look at the Change repository popover at 1280 x 800 with Browse... open on the repository folder, inside the window over the panes; covers RepoExplorerPage, RepoExplorerPage.razor.css
- evidence/repo-explorer-no-routes-filtered-light-1886.png route /repo-explorer principal local developer (no sign-in) look at this repository (0 routes): the overview reads complete with no routes table, and the filter "state" opens the matching project and slice (4 of 10, 2 test projects hidden); covers RepoExplorerPage, RepoExplorerPage.razor.css
