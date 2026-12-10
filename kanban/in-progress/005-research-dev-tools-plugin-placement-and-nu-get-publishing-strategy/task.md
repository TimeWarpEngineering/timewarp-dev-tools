# Research: DevTools plugin placement and NuGet publishing strategy

## Description

Evaluate and decide two coupled long-term architecture questions for TimeWarp DevTools before cutting the first `1.0.0-beta.1` package release (task 004 / PR #3) or porting the State inspector to a plugin:

1. **Where should the State DevTools UI plugin live?**
   - **Recorded plan (`timewarp-dev-tools` 001, `timewarp-state` 118):** keep the State plugin in `timewarp-state`, referencing `TimeWarp.DevTools.Abstractions`.
   - **Proposed revision (`report/analysis.md`):** split **Emitter vs. Viewer** — keep the lightweight emitters (`TimeWarp.State.DevTools.Export`, `TimeWarp.State.DevTools.Wasm`) in `timewarp-state`, and move the State inspector **UI plugin** (`TimeWarp.DevTools.State`) into `timewarp-dev-tools` so the cross-repo dependency graph stays a strict one-way DAG (`timewarp-dev-tools` → `timewarp-state`).
2. **Where should `timewarp-dev-tools` publish its packages (`nuget.org` vs. GitHub Packages), and what should its repo visibility be?**
   - `timewarp-dev-tools` is currently `PRIVATE` (with `Unlicense` metadata and PR #3 already wired for public `nuget.org` OIDC publishing), while `timewarp-state` and `timewarp-architecture` are `PUBLIC`, and `timewarp-ganda`, `timewarp-taratibu`, and `timewarp-jenzi` are `PRIVATE`.

Full evidence, dependency graph, trade-offs, and proposed recommendations are written in [`report/analysis.md`](report/analysis.md).

## Requirements

- Independent architecture review of [`report/analysis.md`](report/analysis.md) (target reviewers: Claude Opus 5.5 and/or Fable 5.2 via `ganda advisor consult` or `ganda task work 005 --routine advisor`).
- Stress-test the **Emitter vs. Viewer** split:
  - Is moving `TimeWarp.DevTools.State` into `timewarp-dev-tools` strictly better than keeping the plugin in `timewarp-state` (or removing `TimeWarp.State` from `TimeWarp.DevTools.Shell`)?
  - Are there hidden coupling, versioning, or DX costs when `StateManifest` or span tags evolve across two repos?
  - How should `timewarp-architecture` (public template) compose DevTools going forward — thin app-owned host (`AddTimeWarpDevTools<TProject>()`) vs. a pre-packaged default host?
- Stress-test the **publishing feed & visibility** recommendation:
  - Should `timewarp-dev-tools` publish to `nuget.org` now (matching PR #3) or GitHub Packages while private?
  - If `timewarp-dev-tools` goes public on GitHub later, are there any concerns with `kanban/` history referencing private repo names/task ids?
- Record the review verdict(s) and final human decision here, then fold the accepted rule updates into `timewarp-dev-tools` docs/tasks (and file any agreed follow-ups in `timewarp-state` and `timewarp-architecture`).

## Goal (implementer restatement)

The placement and feed questions are already decided. Both advisors gave the same four answers, and the feed half has shipped: this repository is public and the beta packages are on nuget.org.

What remains is to write the other three answers down as the rule later work follows, and to file the tasks those answers create.

The State inspector UI moves into this repository as `TimeWarp.DevTools.State`. The Export and Wasm emitters stay in timewarp-state, and that repository does not reference this one. `TimeWarp.DevTools.Abstractions` stays free of `TimeWarp.State`. A plugin stays in its domain repository when it needs a project reference or a non-public type, which is why the ganda plugin stays in timewarp-ganda.

`/ingest/spans` and `/ingest/manifest` gain an integer `schemaVersion`. The viewer accepts the current version and the one before it, and it ignores fields it does not know. Span tag names stay the public constants in `TimeWarp.State.DevTools.Export`. The viewer uses that package's document types.

Each app owns a small host project and calls `AddTimeWarpDevTools<TProject>()`. This repository does not publish a default host package. The template host lands before `TimeWarp.State.DevTools.App` and `TimeWarp.State.DevTools.Hosting` are retired.

This task is done when `readme.md` and `documentation/writing-a-plugin.md` state those three rules, and these follow-ups exist: a timewarp-state task for `schemaVersion`, the tag-constant contract, and the retirement plan; a timewarp-dev-tools task for the State viewer port; a timewarp-architecture thin-host task that task 422 depends on.

## Checklist

- [x] Research recorded decisions, project references, coupling, and repo visibility across `timewarp-dev-tools`, `timewarp-state`, `timewarp-architecture`, `timewarp-ganda`, and `timewarp-jenzi`
- [x] Write full analysis and proposed recommendations in `report/analysis.md`
- [x] Collect independent architecture review verdict(s) (Claude Opus 5.5 / Fable 5.1)
- [x] Decision Q4 executed (2026-11-27): full git-history secret scan passed, `TimeWarpEngineering/timewarp-dev-tools` flipped `PUBLIC`, NuGet.org OIDC trusted-publishing policy added (`TimeWarp.Enterprises`), and `v1.0.0-beta.1` released and indexed on nuget.org (`TimeWarp.DevTools.Abstractions`, `.Shell`, `.Hosting`)
- [x] Fold accepted Emitter/Viewer + wire-versioning decisions (Q1–Q3) into authoritative docs (`documentation/writing-a-plugin.md`, `readme.md`) and file follow-up tasks (`timewarp-state` `schemaVersion` + tag constants & retirement plan, `timewarp-dev-tools` `TimeWarp.DevTools.State` port, `timewarp-architecture` 422 `Depends on` pointer + thin host)

## Session

- Created: 3c36c017-be63-4876-a45c-f46c2f7cf2ae (2026-11-27), written with multi-repo research subagent `f55213ab-20ef-44f9-a875-2c26977832ba`.
- Advisor consult (Claude Opus 5.5, `--effort high`, `--no-cache`): `ORACLE_RESULT: split=move-viewer-to-dev-tools; wire=add-schemaVersion+tag-constants; host=thin-app-owned; feed=nuget.org-after-repo-public` (2026-11-27).
- Advisor consult (Claude Fable 5.1, `--effort high`, `--no-cache`): `ORACLE_RESULT: ACCEPT split + nuget.org; add wire schemaVersion; public repo before first beta; thin host in template.` (2026-11-27).
- Updated: 3c36c017-be63-4876-a45c-f46c2f7cf2ae (2026-12-07), recorded completed Q4 execution (`PUBLIC` flip + `v1.0.0-beta.1` indexed on nuget.org).
- Updated: implementer walk (2026-12-10). Folded Q1–Q3 into `readme.md`, `documentation/writing-a-plugin.md`, and `glossary.md`. Filed timewarp-state 176, timewarp-dev-tools 007, and timewarp-architecture 595. Task 422's board claim was on TWE-001 with no task branch; `steal --notes` took it, the Depends on line for 595 landed, and publish released the claim.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26016-9efb-7be3-9470-cc04b94e180e, max-turns 500, Done — 2026-12-10T13:28:41Z
- Review oracle: Claude Opus 5.5 (claude-opus-5-5), effort 1, roster general, round 1 — disposition `accepted-exceptions`, 0 open (2026-12-10).
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7ce3a8b4-fb47-4279-8c79-cc571af2101d, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-10T13:30:10Z

## Results

The emitter/viewer split, the ingest schema rule, and the thin-host rule are now what `readme.md` and `documentation/writing-a-plugin.md` tell a later change to follow. A plugin lives in this repository when its inputs are published (`TimeWarp.DevTools.State`, task 007). The Export and Wasm emitters stay in timewarp-state, which does not reference this repository. Both ingest envelopes carry `SchemaVersion`: the viewer accepts the current version and the previous one, ignores unknown fields, and treats a missing value as version 1 (timewarp-state task 176). Each app owns its host. timewarp-architecture task 595 adds that host to the template, and task 422 depends on 595. `TimeWarp.State.DevTools.App` and `TimeWarp.State.DevTools.Hosting` stay until that host composes the State viewer.

### How to validate

Smoke: read `readme.md` and `documentation/writing-a-plugin.md`.
Expect: the State viewer is `TimeWarp.DevTools.State` in this repository, the emitters stay in timewarp-state, both ingest routes describe `SchemaVersion`, and the host section says the app owns the host project. `glossary.md` defines emitter, viewer, and `SchemaVersion`.

Gates:

- `./bin/dev build` — succeeded, 0 warnings, 0 errors.
- No production code changed and no test runfile was added or edited, so `./bin/dev test` was not run.
- No package reference changed, so `./bin/dev deps check` was not run.

### Review

- Rounds: 1. Effort 1, roster `general` (Claude Opus 5.5 review oracle).
- Final counts: bug 0, suggestion 0, nit 1 (wontfix). Open: 0.
- Disposition: `accepted-exceptions`. M1, a nit: the readme leaves out the "or 0" case of the `SchemaVersion` default. It was marked wontfix because the plugin guide and the glossary state the full rule, and a missing int deserializes to 0.
- The reviewer checked that follow-ups 176, 595 (with 422 depending on it), and 007 exist on their masters, and that the doc's code claims match source.
- Paths: `review/review-framework.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done

## Notes

- Analysis report and full advisor verdicts: `report/analysis.md`.
- Completed (2026-11-27, verified indexed 2026-12-07): git-history secret scan clean (82 commits + evidence PNG); repo flipped `PUBLIC`; NuGet OIDC probe passed (run `45942721493`); `v1.0.0-beta.1` released (tag at `d5aca81`, Actions run `45943082456`) and confirmed live on nuget.org for `TimeWarp.DevTools.Abstractions`, `TimeWarp.DevTools.Shell`, and `TimeWarp.DevTools.Hosting`.
- Unanimous advisor consensus (Opus 5.5 + Fable 5.1):
  1. Accept Emitter/Viewer split: move `TimeWarp.DevTools.State` into `timewarp-dev-tools`; keep `Export`/`Wasm` emitters in `timewarp-state`; keep `Abstractions` free of `TimeWarp.State`; keep private/domain-coupled plugins (`ganda`) in their own repos.
  2. Version the wire contract cheaply: add integer `schemaVersion` to `/ingest/spans` and `/ingest/manifest` (viewer accepts `N` and `N-1`, ignores unknown fields) and expose span tag names as public constants in `TimeWarp.State.DevTools.Export`.
  3. Keep thin app-owned hosts (`AddTimeWarpDevTools<TProject>()`) in `timewarp-architecture`; do not ship a pre-packaged default host. Sequence landing the template host before retiring `TimeWarp.State.DevTools.App`/`.Hosting`.
  4. Publish to `nuget.org` after scanning history and flipping `PUBLIC` — **done** (`v1.0.0-beta.1`).
- Related tasks: `timewarp-dev-tools` 001, 003, 004 (PR #3), 007; `timewarp-state` 118, 124, 176; `timewarp-architecture` 335, 422, 595; `timewarp-ganda` 687, 687-002; `timewarp-jenzi` 013.
