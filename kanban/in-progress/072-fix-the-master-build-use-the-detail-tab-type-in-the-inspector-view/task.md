# Fix the master build: use the DetailTab type in the inspector view

## Description

Master does not build. `source/timewarp-dev-tools-state/features/inspector/inspector-view.cs:56` reads `InspectorState.DetailTabDiff`, which no longer exists: `error CS0117`. CI run 52030809549 failed on it.

Task 046 (pull request 67) replaced the inspector's string choices with the `DetailTab` type. Task 047 (pull request 68) was written before that merge and still used the old name. Each passed CI alone; together they do not compile.

## Checklist

- [x] `inspector-view.cs:56` compares with `DetailTab.Diff`
- [x] No other use of the names that task 046 removed is left in `source/` or `tests/`
- [ ] The whole solution builds and all tests pass

## Notes

Keep the change to this fix. Task 040 waits for it.

## Session

Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-27), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058
