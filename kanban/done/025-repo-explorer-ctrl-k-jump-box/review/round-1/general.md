# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch `task/025-repo-explorer-ctrl-k-jump-box` vs merge-base `072863e`, the jump-box call path (`NavigateToNode`, `FollowRoute`, `NodeRoute`), and the three evidence screenshots as product pages.

## Summary

The jump box matches the task. `JumpIndex` ranks exact, then prefix, then substring, then capital initials, and breaks ties by project order then name. Scope chips count every kind whether the kind is on or off, the list caps at 50 and states the total, and Enter dispatches `NavigateToNode` with the node's existing deep link. Ctrl+K / Cmd+K and focus restore live in `repo-explorer-jump.js`, and the recorded build and runfile results cover the change. The one issue is the preview column: on the CRH screenshot the full name splits so the last letter of `Handler` sits alone.

## Issues

### Issue 1 — Severity: nit
- File: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerJumpBox.razor.css:177
- Description: Opportunity. The preview's `overflow-wrap: anywhere` breaks a long identifier between any two characters. Trigger: the highlighted CRH hit, whose Name fact is `TimeWarp.Architecture.Features.Admin.Roles.Application.CreateRole.Handler` in a column about two fifths of the dialog. Impact: the task's initials example reads as `CreateRole.Handle` with a lone `r` on the next line, so the name looks cut off. Checked with `tesseract kanban/in-progress/025-repo-explorer-ctrl-k-jump-box/evidence/repo-explorer-jump-box.png stdout --psm 6` because the screenshot looked like it had split `Handler`; the OCR line after `CreateRole.Handle` is only `r`. The short name in the result row is intact.
- Suggestion: Break the preview's name and location after `.` and `/` (a break opportunity at those characters) and drop `overflow-wrap: anywhere`, so a token such as `Handler` stays on one line and the path still wraps inside the column. Recurrence: the evidence shot is the check; a wrap inside a token is not something an analyzer can see.
- Status: open
