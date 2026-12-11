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

- [x] `./bin/dev build` is green.
- [x] `./bin/dev pack` produces `1.0.0-beta.4` packages for Abstractions, Hosting, Shell, State, and RepoExplorer.
- [x] No tracked file outside `kanban/` states this repo's version as `1.0.0-beta.3`.

## Goal (implementer restatement)

Raise this repo's own package version from `1.0.0-beta.3` (already tagged and released) to `1.0.0-beta.4`, so the next release can publish the new `TimeWarp.DevTools.RepoExplorer` package alongside the other DevTools packages.

Done when: both `Directory.Build.props` version lines say `1.0.0-beta.4`; no tracked file outside `kanban/` still names `1.0.0-beta.3` as this repo's version (third-party pins untouched); `./bin/dev build` is green; `./bin/dev pack` emits `1.0.0-beta.4` nupkgs for Abstractions, Hosting, Shell, State, and RepoExplorer. No code or pin changes, no release.

## Checklist

- [x] Bump both `Directory.Build.props` files
- [x] Build and pack

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d9c4e0f1-cc0a-4b5a-9d1c-9f769f3ce24b, max-turns 500, Done — 2026-12-11T04:37:35Z
- Review oracle: review by reviewer-grok (grok, vendor xAI, model Grok 4.7), session 01a26364-6d69-7300-8a92-b1baac83c931, effort 1, roster general, turn cap 80, Done — 2026-12-11
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26364-6d69-7300-8a92-b1baac83c931, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-11T04:40:47Z

## Review

- Round 1: Done

## Notes

- Origin: Steven 2026-12-11, after task 003 merged (PR #9).

## Results

Raises this repo's package version from `1.0.0-beta.3` to `1.0.0-beta.4` in `source/Directory.Build.props` and `tools/dev-cli/source/Directory.Build.props`, so the next release can publish the new `TimeWarp.DevTools.RepoExplorer` package with the other DevTools packages (`v1.0.0-beta.3` is already tagged). No other tracked file outside `kanban/` named `1.0.0-beta.3` as this repo's version (the only other grep hit is an Amuru `1.0.0-beta.35` comment, a third-party pin). No code, pin, or test changes; the release is not cut.

Gates:
- `./bin/dev build` — green (0 warnings, 0 errors).
- `./bin/dev pack` — green, "Packed set verified": Abstractions, Hosting, RepoExplorer, Shell, State all at `1.0.0-beta.4` in `artifacts/packages/`.
- Tests: no test file added or edited and no production code changed (version property only); no test runfile covers the version value. CI runs the full suite.
- `./bin/dev deps check`: not run, no package reference edited.

### How to validate

- Smoke: `./bin/dev build && ./bin/dev pack`
- Expect: build green; `artifacts/packages/` holds `TimeWarp.DevTools.{Abstractions,Hosting,RepoExplorer,Shell,State}.1.0.0-beta.4.nupkg`.
- Smoke: `git grep -nE '1\.0\.0-beta\.3\b' -- ':!kanban/'`
- Expect: no output.

### Review

- Round 1 (effort 1, roster general): no findings. The implementer restatement matches the original task.
- Final counts: bug 0, suggestion 0, nit 0, 0 open, 0 wontfix.
- Disposition: **clean**. Framework [review/review-framework.md](review/review-framework.md), ledger [review/round-1/merged.md](review/round-1/merged.md), disposition [review/disposition.md](review/disposition.md).
