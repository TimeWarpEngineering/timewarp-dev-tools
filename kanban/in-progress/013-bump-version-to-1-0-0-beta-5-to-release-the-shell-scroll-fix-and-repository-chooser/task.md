# Bump version to 1.0.0-beta.5 to release the shell scroll fix and repository chooser

## Description

Task 012 changed `TimeWarp.DevTools.Shell` (the content area scrolls) and `TimeWarp.DevTools.RepoExplorer` (the page chooses a repository). The repo version is still `1.0.0-beta.4`, and `v1.0.0-beta.4` was released on 2026-12-11, before task 012 merged. The release guard refuses a version that already has a tag.

Raise this repo's package version to `1.0.0-beta.5` so the next release publishes those changes. timewarp-architecture's DevTools host pins `1.0.0-beta.4` and needs the scroll fix. It will also register the Repo Explorer.

## Requirements

- Set `<Version>` to `1.0.0-beta.5` in `source/Directory.Build.props` and in `tools/dev-cli/source/Directory.Build.props`. Those are the two files task 010 changed for the last bump.
- Update any other tracked place outside `kanban/` that states this repo's own version as `1.0.0-beta.4`. Do not touch third-party pins in `Directory.Packages.props`.
- No package pin changes and no code changes.
- Do not cut the release. Steven asks for the release after this merges.

## Goal (implementer restatement)

`v1.0.0-beta.4` is already tagged and released, so the release guard will not publish task 012's Shell scroll fix and RepoExplorer repository chooser under that version. Move this repo's own package version to `1.0.0-beta.5` in both `Directory.Build.props` files, with no other code or pin change, so the next release can ship them.

Done means: the build is green, `./bin/dev pack` emits `1.0.0-beta.5` nupkgs for all five packages, and `git grep beta.4` outside `kanban/` finds nothing. The release itself is not cut here.

## Acceptance criteria

- [x] `./bin/dev build` is green.
- [x] `./bin/dev pack` produces `1.0.0-beta.5` packages for Abstractions, Hosting, Shell, State, and RepoExplorer.
- [x] No tracked file outside `kanban/` states this repo's version as `1.0.0-beta.4`.

## Checklist

- [x] Bump both `Directory.Build.props` files
- [x] Build and pack

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session bc3b321e-d17e-4d25-83ad-8c718566e5e2, max-turns 500, Done — 2026-12-11T16:14:48Z
- Review oracle: review by reviewer-grok (grok, vendor xAI, model Grok 4.7), session 01a265e2-c0fb-7562-abff-66f3bbe86285, effort 1, roster general, turn cap 80, Done — 2026-12-11
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a265e2-c0fb-7562-abff-66f3bbe86285, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-11T16:18:48Z

## Review

- Round 1: Done
## Results

Bumps this repo's package version from `1.0.0-beta.4` to `1.0.0-beta.5` in `source/Directory.Build.props` and `tools/dev-cli/source/Directory.Build.props`, so the next release publishes task 012's Shell scroll fix and RepoExplorer repository chooser. `v1.0.0-beta.4` is already tagged, so the release guard would refuse the old version. No code, package pin, or other file changes; no other tracked file outside `kanban/` named `1.0.0-beta.4`. The release is not cut here.

Gates (run on this tree):

- `./bin/dev build`: succeeded, 0 warnings, 0 errors.
- Test files: none. The change edits only version properties; no test file covers them. CI runs the full suite.
- `./bin/dev deps check`: not run; no package reference changed.
- `./bin/dev pack`: succeeded. `artifacts/packages/` holds `TimeWarp.DevTools.{Abstractions,Hosting,RepoExplorer,Shell,State}.1.0.0-beta.5.nupkg`.
- `git grep -n "beta\.4" -- ':!kanban/'`: no matches.

### How to validate

Smoke:

1. `./bin/dev build`
2. `./bin/dev pack`
3. `ls artifacts/packages/`
4. `git grep -n "beta\.4" -- ':!kanban/'`

Expect: build green; five `1.0.0-beta.5` nupkgs (Abstractions, Hosting, RepoExplorer, Shell, State); the grep prints nothing.

### Review

- Round 1 (effort 1, roster general): no findings. The implementer restatement matches the original task.
- Final counts: bug 0, suggestion 0, nit 0, 0 open, 0 wontfix.
- Disposition: **clean**. Framework [review/review-framework.md](review/review-framework.md), ledger [review/round-1/merged.md](review/round-1/merged.md), disposition [review/disposition.md](review/disposition.md).

## Notes

- Origin: Steven 2026-12-11, after task 012 merged (PR #12).
