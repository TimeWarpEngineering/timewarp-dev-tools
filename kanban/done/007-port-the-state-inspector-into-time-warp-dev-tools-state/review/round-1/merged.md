# Round 1 — merged findings
**Date:** 2026-12-10
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: tests/timewarp-dev-tools-tests/ (missing); source/timewarp-dev-tools-state/features/inspector/state-diff.cs:1
- Description: The task says the inspector UI tests move with the code. The inspector logic moved verbatim. Its timewarp-state unit suites did not: `state-diff-tests` (6), `state-tree-tests` (4), `store-badge-tests` (8), `store-selection-tests` (5), `inspector-log-tests` (11), `inspector-view-tests` (2), `inspector-loop-tests` (4), and `action-log-columns-tests` (1), 41 cases in all. No test here calls `StateDiff`, `StateTree`, `StoreBadge`, `StoreSelection`, or `InspectorView`. The checklist still says the tests moved.
- Suggestion: Port those suites as Jaribu runfiles under `tests/timewarp-dev-tools-tests/` and record each file's pass count in `### How to validate`.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: source/timewarp-dev-tools-state/features/inspector/inspector-state.set-theme.cs:56
- Description: The `InspectorState` theme actions (`Theme`, `CycleTheme`, `SetTheme`, `ApplyThemeAsync`, and `ThemeLabel`) are dead now that the shell owns the theme. `ApplyThemeAsync` calls `timeWarpDevToolsTheme.apply` from a `theme.js` this port did not bring. `inspector-state.actions.cs:99` still asserts the dead cycle.
- Suggestion: Remove them and keep only the `ToggleNode` assertion, or give a reason in the Design region for keeping them.
- Source: general
- Disposition notes:

### M3 — Severity: suggestion — Status: open
- File: source/timewarp-dev-tools-state/ingest-schema.cs:56
- Description: `CurrentVersion` comes from a reflection lookup by the working name `IngestSchema.CurrentVersion`. If Export ships another name, the lookup falls back to 1 without any error, and version-2 posts get 400. The tests compare against the same looked-up value, so they cannot catch this.
- Suggestion: Use a `const 1` until the pin moves, then the Export constant, so a mismatch breaks the build. Or add a guard test that fails when Export declares `SchemaVersion` and the lookup fell back.
- Source: general
- Disposition notes:

### M4 — Severity: nit — Status: open
- File: source/timewarp-dev-tools-state/components/pages/Inspector.razor:66
- Description: `tokens.css` is linked with a literal href. The shell uses `@Assets[...]` (`source/timewarp-dev-tools-shell/components/App.razor:17`), which gives a fingerprinted URL, so this link can serve stale tokens after an upgrade.
- Suggestion: `href="@Assets["_content/TimeWarp.DevTools.State/tokens.css"]"`.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Verified without findings

- The ported components, `.razor.css` files, `features/inspector/*`, `inspector-log.cs`, `inspector-manifest.cs`, and `action-log-entry.cs` are identical to the timewarp-state originals once the namespace is normalized.
- The ingest routes keep 415 / 413 / 400, the 1 MiB cap (declared, chunked, and Kestrel), 512 spans per request, and 32 manifests per request, through the shared `IngestRequest.ReadAsync`.
- The schema rule matches timewarp-state task 176: missing and 0 mean 1, previous+current is accepted once current > 1, anything else and a non-integer are 400, and unknown fields are ignored.
- The CORS rule is the same as before: Development only, only configured origins, policy-scoped `RequireCors`, private-network preflight. `UseCors` runs after the implicit routing, because `MapTimeWarpDevTools` maps plugins on the `WebApplication`.
- Span tags are read through the `InspectorCapture` constants. The Export document types are used, not copied.
- `TimeWarp.DevTools.Abstractions` and `source/timewarp-dev-tools-host` are not in the diff. The shell passes plugin assemblies to `AddTimeWarpState`, so `InspectorState` registers beside `ShellState`.
- The package pin `TimeWarp.State.DevTools.Export` 12.0.0-beta.22 matches `TimeWarp.State`. There is no project reference into timewarp-state. No `obj/` files are tracked.

## Evidence

I opened each screenshot below and judged it as a product page:

- `evidence/inspector.png`: the `/state` page in the shell. "State" is selected in the nav, and the shell header reads "TimeWarp DevTools" and "Theme: System". The inspector sits in the content area with no second header, which matches the Goal (the shell owns the chrome). The log has Increment and Rename, and the State tab shows the CounterState tree. The content matches the page.
- `evidence/imports.png`: byte-identical to `inspector.png`. `_Imports.razor` has no UI of its own, so the full page is a fair stand-in.
- `evidence/tokens.png`: the workspace in the light tokens. The purple tabs, pink live badge, and green Ok match the caption, and the light shell and light inspector tokens agree (`body[data-theme]` bridge).
- `evidence/inspector-toolbar.png`: Filter input, Pause, Clear, and a count of 2.
- `evidence/action-log-list.png`: Time, Store, Runtime, Action, State, Duration, and Result columns. The rows match the detail views.
- `evidence/store-badge-chip.png`: the pink "live" chip.
- `evidence/tab-strip.png`: Action, State, Diff, and Manifest, with State selected.
- `evidence/store-select.png`: the store picker on "Follow live" with the live chip and helper text.
- `evidence/state-panel.png`: the State tab, with the store picker, Tree / Raw toggle, "Current state", and the CounterState tree.
- `evidence/folded-state-node.png`: the CounterState node with Count 2, collapsed Items [2], and Label next.
- `evidence/state-tree-view.png`: the same tree with Items expanded to entries 0 and 1, both collapsed.
- `evidence/action-detail.png`: the Rename detail with State, Status Ok, Duration, Started, Span, Store browser-1, Render, Runtime, Activity, and the raw `timewarp.state.*` tags.
- `evidence/diff-panel.png`: the Diff tab for Rename. Count goes 1 → 2, item 1 is added (Id 2, Name beta), and Label goes start → next.
- `evidence/state-diff-view.png`: the same diff tree without the tabs.
- `evidence/manifest-panel.png`: SampleApp / CounterState with `Increment(int amount)` (tracked) and `Rename(string label)`.

Every page's title fits its content, the placement fits the shell, and the captions in `## Notes` match what the screenshots show. These copy and layout points are not findings. Each component is a verbatim port, the task is to move the inspector, and the points apply equally to the timewarp-state original. They are a candidate follow-up task, not part of this fix pass:

- The toolbar count "2" has no label. "2 actions" would read better.
- The State column is cut off to "CounterSt…" while the Action column has spare width.
- Action detail repeats Store, Render, and Runtime in the raw `timewarp.state.*` tag rows below them.
- The helper sentence "Follow live follows the newest …" repeats its own label.
