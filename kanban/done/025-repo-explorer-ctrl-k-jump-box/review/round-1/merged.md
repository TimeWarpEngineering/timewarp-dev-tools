# Round 1 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: nit — Status: open
- File: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerJumpBox.razor.css:177
- Description: Opportunity. `.jump-preview` sets `overflow-wrap: anywhere`, so the highlighted result's full name and path can break between any two characters. Trigger: `evidence/repo-explorer-jump-box.png`, query `CRH`, Name fact `TimeWarp.Architecture.Features.Admin.Roles.Application.CreateRole.Handler`. Impact: the preview shows `CreateRole.Handle` and the last letter `r` on its own line. The result row's short name `CreateRole.Handler` is intact, and the match class, chips, and location line are right. Checked with `tesseract kanban/in-progress/025-repo-explorer-ctrl-k-jump-box/evidence/repo-explorer-jump-box.png stdout --psm 6` to confirm the split was on the page and not only in a description of the image.
- Suggestion: Put break opportunities after `.` and `/` in the preview name and location, and remove `overflow-wrap: anywhere`, so `Handler` stays whole and the path still fits the column. Recurrence: re-check this screenshot; no analyzer covers a mid-token wrap.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Judged as product pages: title against the content, placement, and copy.

- `evidence/repo-explorer-jump-box.png` (viewed). Light theme, query `CRH`. The shell title is TimeWarp DevTools and the page heading is Repo explorer, which is the page on screen. Jump to… sits in the repository bar beside Reload and Change repository. The dialog sits in the upper middle, one result on the left and its facts on the right, over a dimmed explorer. Copy agrees with the search: Types 1, Routes 0, Slices 0, Projects 0, "1 match", row `CreateRole.Handler`, initials match, in `web-application › Admin.Roles`, location `create-role-handler-application.cs:18`. The hint says Enter opens the row, the arrows move, and Esc closes. The Name fact wraps mid-token; that is M1. The rest of the copy matches the ranking note in `work.md` (`CRH` → `CreateRole.Handler`).
- `evidence/repo-explorer-dark.png` (viewed). Dark theme, query `Role`. Same heading and the same bar placement. The dialog is taller, the list shows the capped rows, and the page behind is dimmed. Dark surface and light text stay readable, and the highlighted row is distinct. Chips read Types 148, Routes 8, Slices 8, Projects 0, which sum to the stated "First 50 of 164 matches". The first row is the exact type `Role` in `web-domain › Admin.Roles.Domain`. The fourth row, `RolePermissionSeed`, is highlighted, and the preview shows that row: kind type, its full name, `web-application › Outside slices`, the seed file at line 28, prefix match. Highlight and preview agree. The order matches the `Role` ranking in `work.md`.
- `evidence/repo-explorer-light.png` (viewed). The same `Role` search and the same highlighted row as the dark shot, on the light theme. Title, placement, and copy match the dark shot. Light surface and dark text stay readable. The pair shows the theme change on one search.
