# Bump version to 1.0.0-beta.3 to release TimeWarp.DevTools.State

## Description

Task 007 added the `TimeWarp.DevTools.State` package. The repo version is still `1.0.0-beta.2`, and `v1.0.0-beta.2` was released on 2026-12-09, before task 007 merged. `TimeWarp.DevTools.State` is not published, and the release guard refuses a version that already has a tag.

Raise this repo's package version to `1.0.0-beta.3` so the next release publishes `TimeWarp.DevTools.State` with the other DevTools packages. timewarp-architecture needs the published package to register the State plugin in the template host.

## Goal (implementer restatement)

Raise this repo's own package version from `1.0.0-beta.2` to `1.0.0-beta.3`, so the next release can publish the new `TimeWarp.DevTools.State` package (the `v1.0.0-beta.2` tag already exists, so the release guard refuses that version).

Acceptance:
- `<Version>` is `1.0.0-beta.3` in `source/Directory.Build.props` and `tools/dev-cli/source/Directory.Build.props`.
- No other tracked file outside `kanban/` states this repo's version as `1.0.0-beta.2`. Third-party pins (for example the `TimeWarp.State.DevTools.Export` pin at `12.0.0-beta.22`) do not change. There are no code changes.
- `./bin/dev build` passes, and `./bin/dev pack` produces `1.0.0-beta.3` packages for Abstractions, Hosting, Shell, and State.
- No release is cut.

## Requirements

- Set `<Version>` to `1.0.0-beta.3` in `source/Directory.Build.props` and in `tools/dev-cli/source/Directory.Build.props`. Those are the two files task 006 changed for the last bump.
- Update any other tracked place outside `kanban/` that states this repo's own version as `1.0.0-beta.2`. Do not touch third-party pins in `Directory.Packages.props`.
- No package pin changes and no code changes. The `TimeWarp.State.DevTools.Export` pin stays at `12.0.0-beta.22`.
- Do not cut the release. Steven asks for the release after this merges.

## Acceptance criteria

- [x] `./bin/dev build` is green.
- [x] `./bin/dev pack` produces `1.0.0-beta.3` packages for Abstractions, Hosting, Shell, and State.
- [x] No tracked file outside `kanban/` states this repo's version as `1.0.0-beta.2`.

## Checklist

- [x] Bump both `Directory.Build.props` files
- [x] Build and pack

## Results

This change raises the repo package version from `1.0.0-beta.2` to `1.0.0-beta.3` in `source/Directory.Build.props` and `tools/dev-cli/source/Directory.Build.props`, so the next release can publish the new `TimeWarp.DevTools.State` package with Abstractions, Hosting, and Shell. The `v1.0.0-beta.2` tag already exists, so the release guard refuses that version. No package pins changed (the `TimeWarp.State.DevTools.Export` pin stays at `12.0.0-beta.22`), no code changed, and no release was cut. `git grep` outside `kanban/` finds no other place that states this repo's version as `1.0.0-beta.2`. The only matches are third-party pins such as Jaribu `1.0.0-beta.21` and SourceGenerators `1.0.0-beta.22`.

Gates:
- `./bin/dev build`: passed (Build completed successfully).
- `./bin/dev pack`: passed (Packed set verified). It produced `TimeWarp.DevTools.{Abstractions,Hosting,Shell,State}.1.0.0-beta.3.nupkg` in `artifacts/packages/`.
- Tests: none run. The change only edits the `<Version>` property and touches no code or test file, so no test file covers it. CI runs the full suite.
- `./bin/dev deps check`: not run, because no package reference changed.

### How to validate

Smoke:
1. `./bin/dev build`
2. `./bin/dev pack`
3. `ls artifacts/packages/`
4. `git grep -nE "1\.0\.0-beta\.2([^0-9]|$)" -- ':!kanban/'`

Expect:
1. The build passes.
2. Pack reports "Packed set verified".
3. `artifacts/packages/` holds Abstractions, Hosting, Shell, and State packages at `1.0.0-beta.3`.
4. The grep prints nothing.

### Review

- Round 1 (effort 1, roster general): no findings. The implementer restatement matches the original task.
- Final counts: bug 0, suggestion 0, nit 0, 0 open, 0 wontfix.
- Disposition: **clean**. Framework [review/review-framework.md](review/review-framework.md), ledger [review/round-1/merged.md](review/round-1/merged.md), disposition [review/disposition.md](review/disposition.md).

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-10)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ec42c5e5-72b4-4598-8322-915d5dc76fc5, max-turns 500, Done — 2026-12-10T22:14:04Z
- Review oracle: review by reviewer-grok (grok, vendor xAI, model Grok 4.7), session 01a26205-4e13-7913-bff9-7779451893a6, effort 1, roster general, turn cap 80, Done — 2026-12-11
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26205-4e13-7913-bff9-7779451893a6, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-10T22:16:38Z

## Review

- Round 1: Done

## Notes

- Origin: Steven 2026-12-11, after task 007 merged (PR #6).
- Next after the release: timewarp-state task 176 adds `SchemaVersion` to the Export package. A later task here bumps the Export pin and replaces the `IngestSchemaAcceptance.CurrentVersion` const with the Export constant.
