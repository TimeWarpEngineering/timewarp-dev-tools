# Bump version to 1.0.0-beta.3 to release TimeWarp.DevTools.State

## Description

Task 007 added the `TimeWarp.DevTools.State` package. The repo version is still `1.0.0-beta.2`, and `v1.0.0-beta.2` was released on 2026-12-09, before task 007 merged. `TimeWarp.DevTools.State` is not published, and the release guard refuses a version that already has a tag.

Raise this repo's package version to `1.0.0-beta.3` so the next release publishes `TimeWarp.DevTools.State` with the other DevTools packages. timewarp-architecture needs the published package to register the State plugin in the template host.

## Requirements

- Set `<Version>` to `1.0.0-beta.3` in `source/Directory.Build.props` and in `tools/dev-cli/source/Directory.Build.props`. Those are the two files task 006 changed for the last bump.
- Update any other tracked place outside `kanban/` that states this repo's own version as `1.0.0-beta.2`. Do not touch third-party pins in `Directory.Packages.props`.
- No package pin changes and no code changes. The `TimeWarp.State.DevTools.Export` pin stays at `12.0.0-beta.22`.
- Do not cut the release. Steven asks for the release after this merges.

## Acceptance criteria

- [ ] `./bin/dev build` is green.
- [ ] `./bin/dev pack` produces `1.0.0-beta.3` packages for Abstractions, Hosting, Shell, and State.
- [ ] No tracked file outside `kanban/` states this repo's version as `1.0.0-beta.2`.

## Checklist

- [ ] Bump both `Directory.Build.props` files
- [ ] Build and pack

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-10)

## Notes

- Origin: Steven 2026-12-11, after task 007 merged (PR #6).
- Next after the release: timewarp-state task 176 adds `SchemaVersion` to the Export package. A later task here bumps the Export pin and replaces the `IngestSchemaAcceptance.CurrentVersion` const with the Export constant.
