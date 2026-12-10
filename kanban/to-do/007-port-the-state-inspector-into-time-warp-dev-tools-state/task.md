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

- [ ] `TimeWarp.DevTools.State` packs, registers as plugin id `state`, and renders in a test host.
- [ ] `POST /ingest/spans` and `POST /ingest/manifest` keep the status codes and limits of the inspector they replace.
- [ ] The plugin project references Export as a package and uses its document types.
- [ ] Abstractions still has no `TimeWarp.State` reference, checked by the existing test.
- [ ] A document with no `SchemaVersion` is accepted as version 1. A document with a version other than the accepted set is 400.
- [ ] `./bin/dev build` and the new or moved test runfiles are green.

## Checklist

- [ ] Add `source/timewarp-dev-tools-state` and the `state` plugin
- [ ] Move ingest endpoints and `InspectorState` with their tests
- [ ] Pin `TimeWarp.State`, `TimeWarp.State.Blazor`, and `TimeWarp.State.DevTools.Export`
- [ ] Schema acceptance matches timewarp-state task 176
- [ ] Confirm Abstractions is unchanged and the shell still owns `ShellState`

## Session

- Created: 2389794 (2026-12-10), from timewarp-dev-tools task 005.

## Notes

- Wire contract and the App / Hosting retirement plan: timewarp-state task 176.
- The template host that will register this plugin, after it is published: timewarp-architecture task 595. This task does not edit that repository. The standalone host in this repository is not that template host.
- Placement rule, recorded in `documentation/writing-a-plugin.md`: a plugin lives here when its inputs are published; it lives in the domain repository when it needs a project reference or a non-public type.
