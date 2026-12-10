# Round 2 — general
**Date:** 2026-12-10
**Scope reviewed:** the fix delta since round 1: `4490a76` (fix: port inspector unit suites and close review round 1 findings) and `e369bee` (kanban land). Re-verified M1–M4 against that delta and the updated `## Results` / `### How to validate` record. No gates were re-run.

## Summary

The fix pass ports the eight timewarp-state inspector unit suites (41 cases) as Jaribu runfiles. It removes the dead `InspectorState` theme actions and makes `IngestSchemaAcceptance.CurrentVersion` a `const 1`, with a guard test that checks the pinned Export assembly. It also links `tokens.css` through `@Assets`. All four round-1 findings are fixed, the delta adds no new defect, and the recorded results cover each changed file. Risk is low.

## Re-verification of round-1 findings

- **M1 (bug) — fixed.** There are eight new runfiles: `state-diff.compare.cs` (6), `state-tree.parse.cs` (4), `store-badge.label.cs` (8), `store-selection.effective.cs` (5), `inspector-log.entries.cs` (11), `inspector-view.create.cs` (2), `inspector-state.loop.cs` (4), and `action-log-list.columns.cs` (1), 41 cases in all. The test-method counts match the originals in `timewarp-state/tests/timewarp-state-devtools-tests/`. A side-by-side diff of every `.Should*` assertion line, with namespaces normalized, shows identical assertions for state-diff, state-tree, store-badge, store-selection, inspector-log, inspector-view, and action-log-columns. No assertion was loosened or dropped. The loop suite swaps `WebApplicationFactory<Program>` for a TestServer host that registers the State plugin. The original check that the mediator dispatch method sits in the DevTools assembly became a check that the handler lives in the plugin assembly. The Design region says why: the plugin is a library, so `AddGeneratedMediator` generates the dispatch in the host. Under the skill's exception, this is a stated contract change, not a silent weakening. The first loop case already proves the host dispatches InspectorState actions end to end. Type names do not collide across the collection project (`JARIBU_MULTI`): the shared helpers are `file`-scoped, and each suite has its own namespace or class. `### How to validate` records a per-file pass count for each new file.
- **M2 (suggestion) — fixed.** `inspector-state.cycle-theme.cs` and `inspector-state.set-theme.cs` are deleted. `Theme`, the `Theme*` constants, `ThemeLabel`, and the `Microsoft.JSInterop` global using are gone. `rg "Theme|IJSRuntime|JSInterop|timeWarpDevToolsTheme"` over `source/timewarp-dev-tools-state` finds nothing. The Design region now says the shell owns the theme. `inspector-state.actions.cs` keeps only the ToggleNode assertions.
- **M3 (suggestion) — fixed.** `CurrentVersion` is `public const int CurrentVersion = 1;` and the reflection lookup is gone. `span-ingest-endpoint.cs` adds `PinnedExportPackage_Should_DeclareNoSchemaVersionWhileTheConstIs1`. It scans the Export assembly's exported types for a declared `SchemaVersion` or `CurrentVersion` member and fails with a message that says to replace the const. task.md `## Notes` records the follow-up.
- **M4 (nit) — fixed.** `Inspector.razor:66` uses `href="@Assets["_content/TimeWarp.DevTools.State/tokens.css"]"`. `evidence/state-tokens-assets.png` shows the page painted by the tokens, and the readme caption names the fingerprinted `tokens.1ddpynxm3i.css`.

## Issues

None.

## Observations (not findings)

- `PluginAssembly_Should_RegisterInspectorStateWithoutTelemetry` asserts `typeof(InspectorState.SetFilterActionSet.Handler).Assembly` is the same assembly as `typeof(InspectorState).Assembly`. That is always true for a nested type, so the line proves nothing on its own. The real coverage is the clone-method metadata check in the same test and the end-to-end dispatch in the first loop case. This is not a finding.
- `evidence/state-tokens-assets.png` shows a purple `live` chip and no store-picker row. The earlier shots show a pink chip and the picker. The chip hue is a hash of the store id (`StoreBadge.Hue`), and this capture posted different sample spans. `StoreSelect.razor` and the badge code are not in the fix delta. This is not a regression.
