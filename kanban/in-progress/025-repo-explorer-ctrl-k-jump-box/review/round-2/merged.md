# Round 2 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: nit — Status: fixed
- File: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerJumpBox.razor:242
- Description: Opportunity, from round 1. The preview used `overflow-wrap: anywhere`, so the CRH full name split `Handler` into `Handle` and a lone `r`. The fix inserts a `<wbr>` after each `.` and `/` in the preview name, full name, and location, and sets `.jump-preview` to `overflow-wrap: break-word`. Trigger re-checked on the retaken shots. Impact of the old split is gone: `Handler` is a whole line. Checked with `tesseract kanban/in-progress/025-repo-explorer-ctrl-k-jump-box/evidence/repo-explorer-jump-box.png stdout --psm 6` and the same command on `evidence/repo-explorer-dark.png`, because a description of the image could hide a mid-letter break.
- Suggestion: none remaining. A segment wider than the column can still break under `break-word`; neither shot shows that.
- Source: general
- Disposition notes: Fixed in `28d959c`. Round 2 confirmed on the two retaken screenshots named under Evidence. The render test still asserts the location text unchanged and one `<wbr>` per `.` or `/`.

## Duplicates / conflicts

- One reviewer. M1 carried forward from round 1. No new findings.

## Evidence

Judged as product pages: title against the content, placement, and copy. Viewed the files, then ran the tesseract commands named on M1 to confirm the wrap.

- `evidence/repo-explorer-jump-box.png` (viewed). Light theme, query `CRH`. The shell title is TimeWarp DevTools and the page heading is Repo explorer, which is the page on screen. Jump to… sits in the repository bar beside Reload and Change repository. The dialog sits in the upper middle, one result on the left and its facts on the right, over a dimmed explorer. Copy agrees with the search: Types 1, Routes 0, Slices 0, Projects 0, "1 match", row `CreateRole.Handler`, initials match, in `web-application › Admin.Roles`, location ending `create-role-handler-application.cs:18`. The hint says Enter opens the row, the arrows move, and Esc closes. The Name fact wraps at the dots (`TimeWarp.Architecture.Features.` / `Admin.Roles.Application.CreateRole.` / `Handler`). `Handler` is whole. The location wraps after `/` and after a hyphen (`create-role-` / `handler-application.cs:18`), not between letters.
- `evidence/repo-explorer-dark.png` (viewed). Dark theme, query `Role`. Same heading and the same bar placement. The dialog is taller, the list shows the capped rows, and the page behind is dimmed. Dark surface and light text stay readable, and the highlighted row is distinct. Chips read Types 148, Routes 8, Slices 8, Projects 0, which sum to the stated "First 50 of 164 matches". The first row is the exact type `Role` in `web-domain › Admin.Roles.Domain`. The fourth row, `RolePermissionSeed`, is highlighted, and the preview shows that row: kind type, full name `TimeWarp.Architecture.Authorization.RolePermissionSeed` (wraps after the dot; `RolePermissionSeed` stays whole), `web-application › Outside slices`, the seed file at line 28, prefix match. The location wraps after `/` and after the hyphen (`role-permission-seed-` / `application.cs:28`). Highlight and preview agree. The order matches the `Role` ranking in `work.md`.
