# Evidence for task 025

Captured on timewarp-architecture master (55 projects, 3,882 types, 94 routes), Release host,
1886 x 1030 viewport, with `prefers-color-scheme` emulated for the theme.

- evidence/repo-explorer-dark.png route /repo-explorer principal local developer (no sign-in) look at the jump box opened with Ctrl+K over the page in the dark theme: query `Role`, chips with counts (Types 148, Routes 8, Slices 8, Projects 0), "First 50 of 164 matches", the exact match `Role` first, the fourth row highlighted and its facts (kind, full name, project › slice, path:line, prefix match) in the preview, and the sidebar tree on the left (fix pass 3 changed only its focus timing, nothing it draws) covers RepoExplorerPage, RepoExplorerJumpBox, repo-explorer-jump, RepoExplorerTree
- evidence/repo-explorer-light.png route /repo-explorer principal local developer (no sign-in) look at the same box and highlight in the light theme covers RepoExplorerPage, RepoExplorerJumpBox, repo-explorer-jump
- evidence/repo-explorer-jump-box.png route /repo-explorer principal local developer (no sign-in) look at the capital-initials search `CRH` finding `CreateRole.Handler` (initials match) with its preview, light theme; the Name fact wraps after `.` with `Handler` whole and the location after `/` (review M1) covers RepoExplorerJumpBox
