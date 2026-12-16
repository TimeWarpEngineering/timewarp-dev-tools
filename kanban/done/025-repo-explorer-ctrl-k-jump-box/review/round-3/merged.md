# Round 3 — merged findings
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
- Description: Opportunity, from round 1. The preview used `overflow-wrap: anywhere`, so the CRH full name split `Handler`. Round 2 confirmed the `<wbr>` fix. Round 3's delta does not touch that wrap. Re-checked both screenshots: `Handler` is a whole line, and `RolePermissionSeed` is whole.
- Suggestion: none remaining.
- Source: general
- Disposition notes: Fixed in `28d959c`. Still fixed after `7f88ea3`. Round 3 confirmed on the two screenshots named under Evidence.

## Duplicates / conflicts

- One reviewer. M1 carried forward from round 2. No new findings.

## Evidence

Judged as product pages: title against the content, placement, and copy. Viewed the files, then ran the tesseract commands named on M1 so a mid-letter break would show up as text.

- `evidence/repo-explorer-jump-box.png` (viewed). Light theme. The shell title is TimeWarp DevTools and the page heading is Repo explorer, which is the page on screen. Jump to… sits in the repository bar beside Reload and Change repository. The dialog sits in the upper middle, one result on the left and its facts on the right, over a dimmed explorer. Copy agrees with the search: query `CRH`, chips Types 1, Routes 0, Slices 0, Projects 0, "1 match", row `CreateRole.Handler` in `web-application › Admin.Roles`, match "initials match". The preview name ends with `Handler` on its own line. The location is the create-role handler file at line 18. The hint says Enter opens it in the tree, the arrows move, and Esc closes.
- `evidence/repo-explorer-dark.png` (viewed). Dark theme, query `Role`. Same heading and the same bar placement. The dialog is taller, the list shows the capped rows, and the page behind is dimmed. Dark surface and light text stay readable, and the highlighted row is distinct. Chips read Types 148, Routes 8, Slices 8, Projects 0, which sum to the stated "First 50 of 164 matches". The first row is the exact type `Role`. The highlighted row is `RolePermissionSeed`, and the preview is that row: kind type, full name ending in `RolePermissionSeed` as a whole word, `web-application › Outside slices`, the seed file at line 28, prefix match. Highlight and preview agree.
