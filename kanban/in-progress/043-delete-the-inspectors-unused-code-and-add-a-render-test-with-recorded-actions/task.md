# Delete the inspector's unused code, and add a render test with recorded actions

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-state-11:** Unused actions, members, CSS rules, and tokens.
- [ ] **RR-tests-04:** No test renders the State inspector with a recorded action.

## Findings

### RR-state-11

- **Where:** (text search of `source/` and `tests/`):

| Member | Used by |
|--------|---------|
| `SetNodeExpandedActionSet` (`inspector-state.set-node-expanded.cs`) | nothing |
| `SelectStoreActionSet`, `FollowDefaultStoreActionSet` | tests only; the picker uses `SelectStoreOption` |
| `InspectorState.Paused` | written by the toggle, read by tests; the toolbar reads `InspectorLog.IsPaused`. Another tab can leave it wrong, as `inspector-state.toggle-pause.cs:6-7` says |
| `InspectorLog.FoldCurrent`, `InspectorManifest.Set` | tests only |
| `InspectorLog.Clear(bool raiseChanged)` | the product always passes `true` |
| `StoreSummary.LatestSequence`, `ActionLogEntry.SnapshotKind`, the return value of `Trim` | never read |
| `.mast`, `.mast-top`, `.plugin-row`, `.plugins`, `.plugin`, `h1`, `.lede`, `.theme` (`Inspector.razor.css:11-78,104-107`) | no markup; left from the standalone inspector |
| 13 `--twe-*` tokens, such as `--twe-blue` and `--twe-green` (`tokens.css`) | no stylesheet in `source/` |
- **Fix:** Delete them. Remove `SnapshotKind` together with its assertion (`span-ingest-endpoint.cs:227` in the tests) and its copy at `inspector-log.cs:267`. Keep `StoreWork.LatestSequence`, which is read; remove only `StoreSummary.LatestSequence`. Move the store tests to `SelectStoreOption`, using `StoreOptionUntagged` for an empty store id.

### RR-tests-04

- **Where:** `state-plugin.render.cs:60-85`; `action-log-list.columns.cs:52-124`
- **Fix:** add one bUnit file that fills the log, then selects a row, switches tabs, filters, and pauses. Replace the
  markup text checks with checks on the rendered cells. Keep the grid width check, which needs the style sheet.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T7 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
