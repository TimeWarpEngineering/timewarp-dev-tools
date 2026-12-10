# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** branch vs master, all of `source/timewarp-dev-tools-state`, the shell change in `dev-tools-application-extensions.cs`, the five new test runfiles, packaging and solution edits, and the evidence screenshots.

## Summary

The port is faithful. Every inspector component, `.razor.css` file, and `features/inspector/*` file is byte-for-byte the timewarp-state original once the namespace is normalized. The changes are in the plugin wiring, the shared ingest reader, the schema rule, and the CORS split. The ingest routes keep 415 / 413 / 400, the 1 MiB cap, and the span and manifest caps. The schema rule matches timewarp-state task 176. Abstractions and the standalone host are untouched. The main gap is tests. Only the ingest and CORS tests moved. The original unit suites for the inspector logic that moved verbatim did not.

Method: I compared each ported file against the original with `diff`, after replacing `TimeWarp.State.DevTools` / `TimeWarp.DevTools.State` with one token. That is a read-only comparison, not a gate.

## Issues

### Issue 1 — Severity: bug
- File: tests/timewarp-dev-tools-tests/ (missing files); source/timewarp-dev-tools-state/features/inspector/state-diff.cs:1
- Description: The task requires "Tests for the ingest routes and the inspector UI move with the code." The ingest, CORS, and render tests moved. The unit suites for the inspector logic did not. `state-diff.cs` (330 lines), `state-tree.cs`, `store-badge.cs`, `store-selection.cs`, `inspector-log.cs` (414 lines), and `inspector-view.cs` moved verbatim, but these timewarp-state suites have no counterpart here:
  - `state-diff-tests.cs` (6 cases)
  - `state-tree-tests.cs` (4)
  - `store-badge-tests.cs` (8)
  - `store-selection-tests.cs` (5)
  - `inspector-log-tests.cs` (11)
  - `inspector-view-tests.cs` (2)
  - `inspector-loop-tests.cs` (4)
  - `action-log-columns-tests.cs` (1)

  That is 41 cases. `inspector-state.actions.cs` has 3 cases. `state-plugin.render.cs` checks only that the page renders. No test in this repository calls `StateDiff`, `StateTree`, `StoreBadge`, `StoreSelection`, or `InspectorView`. The checklist item "Move ingest endpoints and `InspectorState` with their tests" is ticked, and `## Results` does not mention the gap. Those suites also stay in timewarp-state for now, but they test the timewarp-state copy. Once task 176 retires that copy, nothing tests the code shipped here.
- Suggestion: Port those suites as Jaribu runfiles under `tests/timewarp-dev-tools-tests/`, for example `state-diff.compare.cs`, `state-tree.build.cs`, `store-badge.assign.cs`, `store-selection.resolve.cs`, `inspector-log.add.cs`, and `inspector-view.create.cs`, with the namespace changed. Then record each file's pass count in `### How to validate`.
- Status: open

### Issue 2 — Severity: suggestion
- File: source/timewarp-dev-tools-state/features/inspector/inspector-state.set-theme.cs:56; inspector-state.cycle-theme.cs:14; components/inspector/inspector-view-helper.cs:34
- Description: The port removed the inspector's theme button and its `OnAfterRenderAsync` re-apply, because the shell owns the theme (`ShellState`). It kept `InspectorState.Theme`, `CycleThemeActionSet`, `SetThemeActionSet`, `ApplyThemeAsync`, and `InspectorViewHelper.ThemeLabel`. Nothing in the plugin dispatches them now. `ApplyThemeAsync` calls `timeWarpDevToolsTheme.apply`, which lives in timewarp-state's `wwwroot/theme.js`, and this port did not bring that file. If anything dispatched these actions, the call would fail silently inside the catch. It would also set a second theme beside the shell's `body[data-theme]`. `inspector-state.actions.cs:99` (`CycleThemeAndToggleNode_Should_UpdateTheInspectorState`) still asserts this dead cycle.
- Suggestion: Remove the theme actions, `Theme`, its constants, and `ThemeLabel` from the plugin. Keep only the `ToggleNode` part of that test. If keeping them is deliberate, say why in the `InspectorState` Design region.
- Status: open

### Issue 3 — Severity: suggestion
- File: source/timewarp-dev-tools-state/ingest-schema.cs:56
- Description: `ReadCurrentVersion` uses reflection to look up `TimeWarp.State.DevTools.Export.IngestSchema.CurrentVersion`. Task 176 calls that a "working name". If Export ships the constant under another name or type, the lookup misses without any error and `CurrentVersion` stays 1. Once the emitters write version 2, every post from the new emitters gets a 400, and no test points at the cause. The current tests use `IngestSchemaAcceptance.CurrentVersion` itself, so they pass whatever value the lookup returns.
- Suggestion: Use `public const int CurrentVersion = 1;` with a Design note that names task 176. When the pin moves, switch to the Export constant, so a renamed constant breaks the build. If you keep the reflection lookup, add a guard test. When `SpanIngestDocument` has a `SchemaVersion` property, it should assert that the lookup found the constant and did not fall back.
- Status: open

### Issue 4 — Severity: nit
- File: source/timewarp-dev-tools-state/components/pages/Inspector.razor:66
- Description: The stylesheet link is a literal `href="_content/TimeWarp.DevTools.State/tokens.css"`. The shell uses `@Assets["_content/TimeWarp.DevTools.Shell/devtools-tokens.css"]` (`source/timewarp-dev-tools-shell/components/App.razor:17`), which gives a fingerprinted URL. A browser can keep serving the old token file after a package upgrade.
- Suggestion: `href="@Assets["_content/TimeWarp.DevTools.State/tokens.css"]"`.
- Status: open
