# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** branch vs master: `readme.md`, `documentation/writing-a-plugin.md`, `glossary.md`, kitchen `task.md`, `report/analysis.md`; follow-up tasks in sibling repos.

## Summary

The change is docs only. It writes the three accepted decisions (emitter/viewer placement, ingest
`SchemaVersion`, app-owned thin host) into `readme.md` and `documentation/writing-a-plugin.md`,
adds `emitter`, `viewer`, and `SchemaVersion` to `glossary.md`, and records the follow-ups. Risk
is low. No product code changed.

The restatement matches the original task. The task asked for independent review, the decisions
recorded, the docs updated, and follow-ups filed in timewarp-state and timewarp-architecture. The
restatement reports the review and feed work as already done (both are recorded in `## Session`
and `## Notes`), and it narrows the remaining work to the docs and the follow-ups. No misread.

Claims checked against source and other repositories (read-only `git show` / `git grep` on origin/master):

- timewarp-state task 176 exists (`kanban/to-do/176-add-schema-version-to-dev-tools-ingest-and-plan-inspector-retirement`), and it covers `SchemaVersion`, the tag-constant contract, and the retirement plan.
- timewarp-architecture task 595 exists (`kanban/to-do/595-add-a-thin-dev-tools-host-to-the-template`). Task 422's `## Depends on` lists 595.
- timewarp-dev-tools task 007 exists on master (`kanban/to-do/007-port-the-state-inspector-into-time-warp-dev-tools-state`).
- `InspectorCapture` in `timewarp-state-devtools-export/inspector-capture.cs` is public and declares `ActionTagName`, `StateTypeTagName`, and the other tag constants the docs name.
- The envelopes serialize `Spans` and `Manifests` in PascalCase (`span-ingest-document.cs`, `manifest-ingest-document.cs`), so the doc's statement about the `SchemaVersion` JSON name is accurate.
- `StateManifest` has its own `Version`, which matches the doc's distinction.
- `TimeWarp.DevTools.Hosting` `AddTimeWarpDevTools<TProject>()` returns early outside run mode (`add-timewarp-dev-tools.cs:59`), so "in run mode only" is accurate.
- The shell keeps `TimeWarp.State` for `ShellState` (`features/shell/shell-state.cs`).
- No remaining text in `readme.md`, `documentation/`, or `glossary.md` says the State plugin lives in timewarp-state.

Recorded gates: `./bin/dev build` passed. Test and deps check were skipped with stated reasons (no code or package change). That covers a docs-only change.

## Issues

### Issue 1 — Severity: nit
- File: readme.md:20
- Description: The readme says the viewer "treats a missing `SchemaVersion` as version 1". `documentation/writing-a-plugin.md` and `glossary.md` say a missing value **and 0** mean version 1, and timewarp-state task 176 specifies the same. The readme summary leaves out the 0 case.
- Suggestion: Write "treats a missing `SchemaVersion`, or 0, as version 1".
- Status: open
