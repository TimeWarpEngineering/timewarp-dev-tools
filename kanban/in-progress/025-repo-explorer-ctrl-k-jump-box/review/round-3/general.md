# Round 3 — general
**Date:** 2026-12-17
**Scope reviewed:** delta since round 2 (`28d959c..HEAD`, fix `7f88ea3`): `@bind` on the jump query in `RepoExplorerJumpBox.razor`, `data-shortcut="ready"` in `repo-explorer-jump.js`, the wait for that attribute in `repo-explorer-jump.browser.cs`, and the focus guard in `RepoExplorerTree.razor`. Screenshots `evidence/repo-explorer-jump-box.png` and `evidence/repo-explorer-dark.png` judged as product pages. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

Fix pass 3 answers the red CI run, not a new product behavior. The jump shortcut is marked ready only after its listener is attached, and the browser test waits for that mark. The query uses `@bind` with `oninput`, so a render for an older key does not write that text back over letters typed since. The sidebar ignores a row-focus echo while a key's focus is still pending, and it applies that focus only on a tree built after the key. The recorded gates cover those three paths, including the one-CPU runs that reproduced the lost letters. No new defect on the delta. The implementer restatement still matches the task.

## Resolved prior

M1 stays fixed. This delta does not touch `WrapAtSeparators` or `.jump-preview`. Re-opened both screenshots. `Handler` is still its own line on the CRH shot, and `RolePermissionSeed` is still whole on the dark shot. Checked with `tesseract kanban/in-progress/025-repo-explorer-ctrl-k-jump-box/evidence/repo-explorer-jump-box.png stdout --psm 6` and the same command on `evidence/repo-explorer-dark.png`, because a description of the image can hide a mid-letter break.

## Issues

<!-- No new issues. -->
