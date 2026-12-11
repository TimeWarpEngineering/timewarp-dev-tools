# Bump version to 1.0.0-beta.5 to release the shell scroll fix and repository chooser

## Description

Task 012 changed `TimeWarp.DevTools.Shell` (the content area scrolls) and `TimeWarp.DevTools.RepoExplorer` (the page chooses a repository). The repo version is still `1.0.0-beta.4`, and `v1.0.0-beta.4` was released on 2026-12-11, before task 012 merged. The release guard refuses a version that already has a tag.

Raise this repo's package version to `1.0.0-beta.5` so the next release publishes those changes. timewarp-architecture's DevTools host pins `1.0.0-beta.4` and needs the scroll fix. It will also register the Repo Explorer.

## Requirements

- Set `<Version>` to `1.0.0-beta.5` in `source/Directory.Build.props` and in `tools/dev-cli/source/Directory.Build.props`. Those are the two files task 010 changed for the last bump.
- Update any other tracked place outside `kanban/` that states this repo's own version as `1.0.0-beta.4`. Do not touch third-party pins in `Directory.Packages.props`.
- No package pin changes and no code changes.
- Do not cut the release. Steven asks for the release after this merges.

## Acceptance criteria

- [ ] `./bin/dev build` is green.
- [ ] `./bin/dev pack` produces `1.0.0-beta.5` packages for Abstractions, Hosting, Shell, State, and RepoExplorer.
- [ ] No tracked file outside `kanban/` states this repo's version as `1.0.0-beta.4`.

## Checklist

- [ ] Bump both `Directory.Build.props` files
- [ ] Build and pack

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11)

## Notes

- Origin: Steven 2026-12-11, after task 012 merged (PR #12).
