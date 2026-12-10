# Port the State inspector into TimeWarp.DevTools.State

## Description

Move the State inspector UI from timewarp-state into this repository as a DevTools plugin. The package id is `TimeWarp.DevTools.State`. The emitters stay in timewarp-state. This repository references them as NuGet.

timewarp-dev-tools task 005 accepted that split. A plugin lives here when every input it reads is published. The inspector reads `TimeWarp.State.DevTools.Export` documents and public `TimeWarp.State` types. It does not need a project reference into timewarp-state, and timewarp-state does not reference this repository.

The UI to move is `source/timewarp-state-devtools` in timewarp-state (the Blazor Server inspector: pages, `InspectorState`, and `POST /ingest/spans` and `POST /ingest/manifest`). Leave `TimeWarp.State.DevTools.Export`, `TimeWarp.State.DevTools.Wasm`, `TimeWarp.State.DevTools.App`, and `TimeWarp.State.DevTools.Hosting` where they are. Retiring App and Hosting waits until this package is published and timewarp-architecture task 595 composes it. That retirement is timewarp-state's plan (task 176), not this task.

## Requirements

- New Razor class library `source/timewarp-dev-tools-state`, package `TimeWarp.DevTools.State`, packable with the other DevTools packages. Cutting a release stays out of scope.
- A `DevToolsPlugin` with id `state`. `MapEndpoints` owns `POST /ingest/spans` and `POST /ingest/manifest`, including the current CORS rule, body cap, and 415 / 413 / 400 behavior.
- Project reference `TimeWarp.DevTools.Abstractions`. Package references `TimeWarp.State` and `TimeWarp.State.Blazor` at the same pin the shell uses, and `TimeWarp.State.DevTools.Export` as a package. No project reference into the timewarp-state checkout.
- Use the Export document types (`SpanIngestDocument`, `ManifestIngestDocument`, `StateManifest` parsing as the inspector does today). Do not declare a second copy of those shapes.
- `TimeWarp.DevTools.Abstractions` gains no `TimeWarp.State` reference. The test that asserts that stays green.
- The shell keeps `TimeWarp.State` for `ShellState`. This task does not remove that reference.
- Schema rule from timewarp-state task 176. The JSON property is `SchemaVersion` (PascalCase, beside `Spans` and `Manifests`). A missing property, and 0, mean version 1. Accept the Export package's current version and, once that version is greater than 1, the previous integer. Ignore unknown JSON fields. Any other version is 400. Until the pinned Export package has the property, a missing property is version 1.
- `InspectorState` moves with the plugin. The shell's `ShellState` stays in the shell.
- Tests for the ingest routes and the inspector UI move with the code, as Jaribu runfiles.
- The standalone host stays on the About plugin. A test host registers the State plugin.
- The plugin reads span tags through the public constants on `InspectorCapture` in the Export package.

## Acceptance criteria

- [x] `TimeWarp.DevTools.State` packs, registers as plugin id `state`, and renders in a test host.
- [x] `POST /ingest/spans` and `POST /ingest/manifest` keep the status codes and limits of the inspector they replace.
- [x] The plugin project references Export as a package and uses its document types.
- [x] Abstractions still has no `TimeWarp.State` reference, checked by the existing test.
- [x] A document with no `SchemaVersion` is accepted as version 1. A document with a version other than the accepted set is 400.
- [x] `./bin/dev build` and the new or moved test runfiles are green.

## Goal (implementer restatement)

Ship a packable Razor class library, `TimeWarp.DevTools.State`, that is the State inspector as a DevTools plugin. The plugin id is `state`. Its page is the inspector workspace (action log, state, diff, and manifest). `InspectorState` moves with it. The shell still owns `ShellState` and its theme switch, and the standalone host still registers only the About plugin. A test host registers this plugin and renders it.

`MapEndpoints` owns `POST /ingest/spans` and `POST /ingest/manifest`, with the same CORS rule, 1 MiB body cap, and 415 / 413 / 400 behavior as the inspector in timewarp-state. The project references `TimeWarp.DevTools.Abstractions` and takes `TimeWarp.State` and `TimeWarp.State.Blazor` at the shell's pin, plus `TimeWarp.State.DevTools.Export` as a NuGet package. It uses that package's document types and `InspectorCapture` tag constants. It does not copy those shapes and it does not project-reference the timewarp-state checkout.

`TimeWarp.DevTools.Abstractions` gains no `TimeWarp.State` reference. The envelope's `SchemaVersion` is PascalCase. A missing property, and 0, mean version 1. The accepted set is the Export package's current version and, once that version is greater than 1, the previous integer. The pinned Export package has no version property yet, so the current version is 1. Unknown JSON fields are ignored. Any other version is 400.

The ingest route tests move as Jaribu runfiles. The inspector tests move too: every timewarp-state unit suite for the ported logic (StateDiff, StateTree, StoreBadge, StoreSelection, InspectorLog, InspectorView, the inspector loop, and the action log columns) becomes a Jaribu runfile here. `./bin/dev build` and those runfiles pass.

Fix pass (review round 1): port those 41 cases (M1). Remove the dead InspectorState theme actions, since the shell owns the theme (M2). Make the accepted schema version a const 1 with a guard test that fails when the pinned Export package declares a version, instead of a silent reflection lookup (M3). Link `tokens.css` through `@Assets` so the URL is fingerprinted (M4).

## Checklist

- [x] Add `source/timewarp-dev-tools-state` and the `state` plugin
- [x] Move ingest endpoints and `InspectorState` with their tests
- [x] Pin `TimeWarp.State`, `TimeWarp.State.Blazor`, and `TimeWarp.State.DevTools.Export`
- [x] Schema acceptance matches timewarp-state task 176
- [x] Confirm Abstractions is unchanged and the shell still owns `ShellState`

## Session

- Created: 2389794 (2026-12-10), from timewarp-dev-tools task 005.
- Implement: the State plugin, ingest routes, and inspector page. The shell passes plugin assemblies to AddTimeWarpState. Ingest CORS is middleware on the host pipeline after routing.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2602a-8a88-7153-b766-1351f80c2018, max-turns 500, Done — 2026-12-10T14:28:16Z
- Evidence: captured one Playwright shot per inspector component on a temporary host that registers the State plugin. The standalone host stays on About.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2605a-d9d0-7163-aa7f-07774973c329, max-turns 500, Done — 2026-12-10T14:44:34Z
- Review round 1 (2026-12-10): reviewer claude-opus-5-5 (Claude Code headless review oracle), effort 3, roster general, turn cap 200. Findings M1 (bug), M2 and M3 (suggestion), M4 (nit), all open. Fix pass requested. Files: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session b8bb5fee-c45b-4797-a0f6-e78653069224, max-turns 200, artifacts general.md, merged.md — 2026-12-10T14:48:23Z
- Fix pass round 1 (implement-fix-2, 2026-12-10, claude-opus-5-5): ported the eight inspector unit suites (41 cases) as Jaribu runfiles, removed the theme actions, made `IngestSchemaAcceptance.CurrentVersion` a const with an Export guard test, and linked `tokens.css` through `@Assets`. New screenshot `evidence/state-tokens-assets.png` from a temporary host on port 5291 that registers the State plugin (removed after the shot).
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session c113e7a5-926f-4978-a78c-f3be8d7dd303, max-turns 500, Done — 2026-12-10T14:56:41Z
- Review round 2 (2026-12-10): reviewer claude-opus-5-5 (Claude Code headless review oracle), effort 3, roster general, turn cap 200. Re-verified M1–M4 against fix delta 4490a76: all fixed, no new findings. Disposition clean. Files: `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Results

TimeWarp.DevTools.State is the State inspector as plugin id `state`. The timewarp-state unit suites for the ported inspector logic moved with it as Jaribu runfiles (41 cases). The emitters stay in timewarp-state; this package reads their published Export documents and the public TimeWarp.State types. The shell still owns ShellState and now passes each plugin assembly into AddTimeWarpState so InspectorState registers beside it. MapEndpoints serves POST /ingest/spans and POST /ingest/manifest with the same body cap and 415, 413, and 400 behavior. Development CORS allows only configured origins, and UseCors sits on the host pipeline after routing so RequireCors can see the endpoint. A missing SchemaVersion, and 0, are version 1. The pinned Export package has no version constant yet, so the accepted current version is a const 1, and a guard test fails once the Export pin declares a version. The standalone host stays on About. Playwright shots of the populated inspector cover the page and each component the evidence gate names.

### How to validate

Smoke: `./bin/dev build`, then the Jaribu runfiles below. `./bin/dev test` takes no file arguments, so each file is `dotnet run --file`, one after another. `./bin/dev deps check` is not a dev CLI command. Directory.Packages.props pins TimeWarp.State.DevTools.Export at 12.0.0-beta.22, the same pin as TimeWarp.State.

- `./bin/dev build` — exit 0, 0 warnings
- `./bin/dev pack` — exit 0, verified TimeWarp.DevTools.State.1.0.0-beta.2.nupkg with Abstractions, Hosting, and Shell
- `dotnet run --file tests/timewarp-dev-tools-tests/state-plugin.render.cs` — exit 0, 4 passed
- `dotnet run --file tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs` — exit 0, 13 passed
- `dotnet run --file tests/timewarp-dev-tools-tests/manifest-ingest-endpoint.cs` — exit 0, 15 passed
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-ingest-cors.cs` — exit 0, 8 passed
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-state.actions.cs` — exit 0, 3 passed
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-contract.references.cs` — exit 0, 2 passed
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-shell.test-host.cs` — exit 0, 7 passed
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-page.navigation.cs` — exit 0, 5 passed
- `dotnet run --file tests/timewarp-dev-tools-tests/plugin-host.error-boundary.cs` — exit 0, 3 passed

Expect: a test host lists plugin id `state` then `about`. `/state` and `/` render `data-qa="state-inspector"` and do not render `data-qa="plugin-error"`. The standalone host program does not reference the State plugin. Span and manifest posts answer 415, 413, and 400 for a non-JSON body, a body over 1 MiB, malformed JSON, and a null list. A document with no SchemaVersion, SchemaVersion 0, the current version, or an unknown field is accepted. One version past the current version is 400. Development CORS allows a configured origin and a private-network preflight, and other routes and Production get no allow headers. Abstractions still references no TimeWarp.State assembly.

Fix pass round 1 gates (2026-12-10). `./bin/dev test` takes no file arguments, so each file ran alone with `dotnet run --file`, one after another:

- `./bin/dev build` — exit 0, 0 warnings, 0 errors
- `dotnet run --file tests/timewarp-dev-tools-tests/state-diff.compare.cs` — exit 0, 6 passed (ported)
- `dotnet run --file tests/timewarp-dev-tools-tests/state-tree.parse.cs` — exit 0, 4 passed (ported)
- `dotnet run --file tests/timewarp-dev-tools-tests/store-badge.label.cs` — exit 0, 8 passed (ported)
- `dotnet run --file tests/timewarp-dev-tools-tests/store-selection.effective.cs` — exit 0, 5 passed (ported)
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-log.entries.cs` — exit 0, 11 passed (ported)
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-view.create.cs` — exit 0, 2 passed (ported)
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-state.loop.cs` — exit 0, 4 passed (ported)
- `dotnet run --file tests/timewarp-dev-tools-tests/action-log-list.columns.cs` — exit 0, 1 passed (ported)
- `dotnet run --file tests/timewarp-dev-tools-tests/inspector-state.actions.cs` — exit 0, 3 passed (theme cycle removed)
- `dotnet run --file tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs` — exit 0, 14 passed (adds the Export schema-version guard)
- `dotnet run --file tests/timewarp-dev-tools-tests/manifest-ingest-endpoint.cs` — exit 0, 15 passed
- `dotnet run --file tests/timewarp-dev-tools-tests/state-plugin.render.cs` — exit 0, 4 passed (Inspector.razor `@Assets` link)

Expect, fix pass: the 41 ported cases pass against the plugin's copies of StateDiff, StateTree, StoreBadge, StoreSelection, InspectorLog, InspectorView, and ActionLogList. The loop suite runs on a TestServer host that registers the State plugin, and checks the plugin assembly carries the action handlers and the generated InspectorState clone (the mediator dispatch method is generated in the host). InspectorState has no theme members. `/state` links `_content/TimeWarp.DevTools.State/tokens.<fingerprint>.css` when the host calls MapStaticAssets ([evidence/state-tokens-assets.png](evidence/state-tokens-assets.png), route `/state`).

Screenshots from a temporary host on port 5291 that registers the State plugin. The standalone host on 5290 stays on About. This evidence pass did not change product code or test files, so the gate results above stand. Index: [evidence/readme.md](evidence/readme.md).

- [evidence/state.png](evidence/state.png) route `/state`
- [evidence/root.png](evidence/root.png) route `/`
- [evidence/inspector.png](evidence/inspector.png) route `/state`
- [evidence/imports.png](evidence/imports.png) route `/state`
- [evidence/tokens.png](evidence/tokens.png) route `/state`
- [evidence/inspector-toolbar.png](evidence/inspector-toolbar.png) route `/state`
- [evidence/action-log-list.png](evidence/action-log-list.png) route `/state`
- [evidence/store-badge-chip.png](evidence/store-badge-chip.png) route `/state`
- [evidence/tab-strip.png](evidence/tab-strip.png) route `/state`
- [evidence/store-select.png](evidence/store-select.png) route `/state`
- [evidence/state-panel.png](evidence/state-panel.png) route `/state`
- [evidence/folded-state-node.png](evidence/folded-state-node.png) route `/state`
- [evidence/state-tree-view.png](evidence/state-tree-view.png) route `/state`
- [evidence/action-detail.png](evidence/action-detail.png) route `/state`
- [evidence/diff-panel.png](evidence/diff-panel.png) route `/state`
- [evidence/state-diff-view.png](evidence/state-diff-view.png) route `/state`
- [evidence/manifest-panel.png](evidence/manifest-panel.png) route `/state`
- [evidence/state-tokens-assets.png](evidence/state-tokens-assets.png) route `/state` (fix pass: fingerprinted tokens.css)

### Review

- Round 1 (effort 3, roster general): 1 bug, 2 suggestions, 1 nit, all open. There is no disposition yet. The fix pass is on this task id. Ledger: [review/round-1/merged.md](review/round-1/merged.md).
- M1: port the timewarp-state inspector unit suites (StateDiff, StateTree, StoreBadge, StoreSelection, InspectorLog, InspectorView, loop, and columns; 41 cases).
- M2: remove the dead theme actions from InspectorState. M3: no silent reflection fallback for the schema version. M4: link `tokens.css` through `@Assets`.
- Fix pass round 1: M1, M2, M3, and M4 fixed on this id; dispositions are for review round 2.
- Round 2 (effort 3, roster general): M1–M4 re-verified as fixed against 4490a76. The ported suites match the originals' method counts and assertion lines, and the loop suite's one adaptation is explained in its Design region. No new findings.
- Final counts: bug 1 fixed, suggestion 2 fixed, nit 1 fixed, 0 open, 0 wontfix.
- Disposition: **clean**. Framework [review/review-framework.md](review/review-framework.md), last ledger [review/round-2/merged.md](review/round-2/merged.md), disposition [review/disposition.md](review/disposition.md).

## Learnings

- Misread (review round 1): the task says "Tests for the ingest routes and the inspector UI move with the code." The Goal restatement softened that to "Ingest and inspector behavior are covered by Jaribu runfiles." The ingest tests moved. The timewarp-state unit suites for the verbatim-ported inspector logic stayed behind (M1).

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

- Wire contract and the App / Hosting retirement plan: timewarp-state task 176.
- When the Export pin gains a schema version, `span-ingest-endpoint.cs` fails on `PinnedExportPackage_Should_DeclareNoSchemaVersionWhileTheConstIs1`. Replace the `IngestSchemaAcceptance.CurrentVersion` const with the Export constant then.
- The template host that will register this plugin, after it is published: timewarp-architecture task 595. This task does not edit that repository. The standalone host in this repository is not that template host.
- Placement rule, recorded in `documentation/writing-a-plugin.md`: a plugin lives here when its inputs are published; it lives in the domain repository when it needs a project reference or a non-public type.
