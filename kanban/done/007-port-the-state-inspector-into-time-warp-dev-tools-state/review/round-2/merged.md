# Round 2 — merged findings
**Date:** 2026-12-10
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: tests/timewarp-dev-tools-tests/ (state-diff.compare.cs, state-tree.parse.cs, store-badge.label.cs, store-selection.effective.cs, inspector-log.entries.cs, inspector-view.create.cs, inspector-state.loop.cs, action-log-list.columns.cs)
- Description (round 1): the timewarp-state inspector unit suites did not move.
- Source: general
- Disposition notes: Fixed in 4490a76. All 41 cases are ported, and the method counts match the originals. The `.Should*` assertion lines match the originals once namespaces are normalized. The loop suite's dispatch-method check became a check that the handler lives in the plugin assembly, and its Design region gives the reason. Per-file pass counts are recorded in `### How to validate`.

### M2 — Severity: suggestion — Status: fixed
- File: source/timewarp-dev-tools-state/features/inspector/inspector-state.cs
- Description (round 1): the InspectorState theme actions were dead.
- Source: general
- Disposition notes: Fixed in 4490a76. The cycle-theme and set-theme files are deleted, along with `Theme`, the `Theme*` constants, `ThemeLabel`, and the JSInterop global using. No theme or JSInterop reference remains under `source/timewarp-dev-tools-state`.

### M3 — Severity: suggestion — Status: fixed
- File: source/timewarp-dev-tools-state/ingest-schema.cs:23
- Description (round 1): a silent reflection fallback for the schema version.
- Source: general
- Disposition notes: Fixed in 4490a76. `CurrentVersion` is now `const 1`. The guard test `PinnedExportPackage_Should_DeclareNoSchemaVersionWhileTheConstIs1` fails once the Export pin declares `SchemaVersion` or `CurrentVersion`. The follow-up is recorded in task.md `## Notes`.

### M4 — Severity: nit — Status: fixed
- File: source/timewarp-dev-tools-state/components/pages/Inspector.razor:66
- Description (round 1): `tokens.css` had a literal href.
- Source: general
- Disposition notes: Fixed in 4490a76. The link is now `@Assets["_content/TimeWarp.DevTools.State/tokens.css"]`. The fingerprinted URL is shown in `evidence/state-tokens-assets.png` and its readme caption.

## New findings this round

None.

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

I opened each screenshot below and judged it as a product page. The 15 listed files are byte-identical to round 1; `git diff becfe39 HEAD` on `evidence/` adds only `state-tokens-assets.png` and its readme line. I viewed them again anyway:

- `evidence/inspector.png`: `/state` in the shell. The header reads "TimeWarp DevTools" and "Theme: System", and "State" is selected in the nav. The inspector shows its toolbar, a two-row log, and the State tab with the CounterState tree. There is no second header and no inspector theme control, which fits M2 (the shell owns the theme). The title matches the content.
- `evidence/imports.png`: the same full page as `inspector.png`. `_Imports.razor` has no UI of its own, so the full page is a fair stand-in.
- `evidence/tokens.png`: the inspector workspace in the light tokens, with purple tab and button accents, a pink live chip, and a green Ok. This matches the caption.
- `evidence/state-tokens-assets.png` (new, M4): `/state` painted by `tokens.css` through `@Assets`, with the same purple accents and layout. The chip is purple and the store picker is absent because this capture used different sample spans; the chip hue is a hash of the store id. The caption names the fingerprinted file.
- `evidence/inspector-toolbar.png`: the Filter input, Pause, Clear, and the count 2.
- `evidence/action-log-list.png`: the Time, Store, Runtime, Action, State, Duration, and Result columns, with Increment and Rename rows.
- `evidence/store-badge-chip.png`: the pink "live" chip.
- `evidence/tab-strip.png`: Action, State, Diff, and Manifest, with State selected.
- `evidence/store-select.png`: the Store label, the live chip, the "Follow live" select, and the helper sentence.
- `evidence/state-panel.png`: the tabs, store picker, Tree / Raw toggle, "Current state", and the CounterState tree.
- `evidence/folded-state-node.png`: CounterState {3} with Count 2, collapsed Items [2], and Label next.
- `evidence/state-tree-view.png`: the same tree with Items expanded to entries 0 {2} and 1 {2}.
- `evidence/action-detail.png`: the Rename detail with State, Status Ok, Duration, Started, Span, Store, Render, Runtime, Activity, and the raw `timewarp.state.*` tags.
- `evidence/diff-panel.png`: the Diff tab for Rename. Count goes 1 → 2, item 1 is added (Id 2, Name beta), and Label goes start → next.
- `evidence/state-diff-view.png`: the same diff tree without the tabs.
- `evidence/manifest-panel.png`: SampleApp / CounterState with `Increment(int amount)` (tracked) and `Rename(string label)`.

Every page's title fits its content, and the placement fits the shell. The copy and layout points from round 1 still apply to the verbatim port: the unlabeled count "2", the truncated State column, the duplicated raw tag rows, and the helper sentence that repeats its own label. They remain a candidate follow-up, not findings on this task.
