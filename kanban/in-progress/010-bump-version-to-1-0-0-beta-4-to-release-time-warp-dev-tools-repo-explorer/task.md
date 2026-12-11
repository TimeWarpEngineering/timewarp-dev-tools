# Bump version to 1.0.0-beta.4 to release TimeWarp.DevTools.RepoExplorer

## Description

Task 003 added the `TimeWarp.DevTools.RepoExplorer` package. The repo version is still `1.0.0-beta.3`, and `v1.0.0-beta.3` was released on 2026-12-11, before task 003 merged. `TimeWarp.DevTools.RepoExplorer` is not published, and the release guard refuses a version that already has a tag.

Raise this repo's package version to `1.0.0-beta.4` so the next release publishes `TimeWarp.DevTools.RepoExplorer` with the other DevTools packages.

## Requirements

- Set `<Version>` to `1.0.0-beta.4` in `source/Directory.Build.props` and in `tools/dev-cli/source/Directory.Build.props`. Those are the two files task 008 changed for the last bump.
- Update any other tracked place outside `kanban/` that states this repo's own version as `1.0.0-beta.3`. Do not touch third-party pins in `Directory.Packages.props`.
- No package pin changes and no code changes.
- Do not cut the release. Steven asks for the release after this merges.

## Acceptance criteria

- [ ] `./bin/dev build` is green.
- [ ] `./bin/dev pack` produces `1.0.0-beta.4` packages for Abstractions, Hosting, Shell, State, and RepoExplorer.
- [ ] No tracked file outside `kanban/` states this repo's version as `1.0.0-beta.3`.

## Checklist

- [ ] Bump both `Directory.Build.props` files
- [ ] Build and pack

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11)

## Notes

- Origin: Steven 2026-12-11, after task 003 merged (PR #9).
