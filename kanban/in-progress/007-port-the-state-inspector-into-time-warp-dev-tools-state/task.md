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

Ingest and inspector behavior are covered by Jaribu runfiles. `./bin/dev build` and those runfiles pass.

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

## Results

TimeWarp.DevTools.State is the State inspector as plugin id `state`. The emitters stay in timewarp-state; this package reads their published Export documents and the public TimeWarp.State types. The shell still owns ShellState and now passes each plugin assembly into AddTimeWarpState so InspectorState registers beside it. MapEndpoints serves POST /ingest/spans and POST /ingest/manifest with the same body cap and 415, 413, and 400 behavior. Development CORS allows only configured origins, and UseCors sits on the host pipeline after routing so RequireCors can see the endpoint. A missing SchemaVersion, and 0, are version 1. The pinned Export package has no version constant yet, so that current version is 1 until the constant appears. The standalone host stays on About. Playwright shots of the populated inspector cover the page and each component the evidence gate names.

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

## Notes

- Wire contract and the App / Hosting retirement plan: timewarp-state task 176.
- The template host that will register this plugin, after it is published: timewarp-architecture task 595. This task does not edit that repository. The standalone host in this repository is not that template host.
- Placement rule, recorded in `documentation/writing-a-plugin.md`: a plugin lives here when its inputs are published; it lives in the domain repository when it needs a project reference or a non-public type.
