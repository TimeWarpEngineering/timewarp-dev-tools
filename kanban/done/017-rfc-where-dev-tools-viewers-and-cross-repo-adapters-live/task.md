# RFC: where DevTools viewers and cross-repo adapters live

## Description

On 2026-12-14 `ganda task wave --reposet architecture --dry-run` refused with a package graph
cycle across timewarp-ramani, timewarp-dev-tools, and timewarp-taratibu. Each repo consumes a
package the next one produces:

- timewarp-taratibu `timewarp-taratibu-dev-tools` consumes `TimeWarp.DevTools.Abstractions`.
- timewarp-dev-tools `timewarp-dev-tools-diagrams` consumes `TimeWarp.Ramani`, `.Pele`,
  `.Classes`, `.Classes.Pele` (and Muundo).
- timewarp-ramani `timewarp-ramani-taratibu` consumes `TimeWarp.Taratibu`.

Steven asked for the correct long-term placement, not the quickest unblock, and not one that
assumes the current placement is right (2026-12-14). This task decides the placement rule by
RFC ballot (`rfc/rfc.md`), then folds the accepted resolutions in on this same task id.

## Goal (implementer restatement)

Fold the resolved RFC into this repository and the boards it names, so the three-repo ring
(ramani, dev-tools, taratibu) and the second ring through muundo are gone.

- The written placement rule becomes 1A: foundations, then the DevTools platform, then domains,
  with references pointing one way. This repository references no domain package. The old
  "inputs are published packages" rule is retired in `documentation/writing-a-plugin.md` and
  `readme.md`.
- Diagrams (2E) keeps its generic part here (catalog, sidebar, viewport, source pane, live
  reload) behind a provider contract that names no diagram kind. Its Ramani readers and its
  Muundo reader leave, and so do the Ramani, Muundo, and Pele package references and pins.
- The standalone host (5A) stops adding Diagrams. The docs name the downstream host that shows
  diagrams with one command: timewarp-ganda's DevTools host.
- Provider tasks are filed in timewarp-ramani (on `TimeWarp.Ramani.Roslyn`) and timewarp-muundo,
  plus the ganda host composition, and their ids are listed here.

Acceptance: the build is green, the Diagrams tests run against test-only fake providers, no file
in this repository references a package that ramani, muundo, or taratibu produce, and the wave
dry run builds tiers with no cycle once this branch is on master (the wave reads master checkouts).

## Checklist

- [x] RFC written with evidence and numbered decisions (`rfc/rfc.md`)
- [x] Ballots from Gemini 4 Neon (agy), Claude Fable 5.1, and Grok 4.7 (adversarial)
- [x] Falsifiable claims in ballots re-checked against the repos
- [x] Tally table filled; Steven resolved the dissent 2026-12-14 (2E, 1A, 5A), reasoning in `rfc/rfc.md` Resolution
- [x] Fold-in: rewrite the placement rule in `documentation/writing-a-plugin.md` and `readme.md`
- [x] Fold-in: Diagrams keeps only the generic viewport and a provider contract; no Ramani, Muundo, or Pele-model package reference is left in this repo
- [x] Fold-in: the standalone host registers no domain viewer; name the downstream host that shows diagrams with one command (timewarp-ganda `source/timewarp-ganda-dev-tools-host`, composition in timewarp-ganda 837)
- [x] Fold-in: file the provider tasks in timewarp-ramani (on `TimeWarp.Ramani.Roslyn`) and timewarp-muundo, and list their ids here: timewarp-ramani 049, timewarp-muundo 014, timewarp-ganda 837
- [x] `ganda task wave --reposet architecture --dry-run` builds tiers with no cycle (re-run after merge 2026-12-14: 9 tiers, dev-tools tier 5, taratibu 6, ramani 7, muundo 8)

## Results

Folds RFC 017 in. The written placement rule is now one-way layering: foundations, then the
DevTools platform, then domains. This repository references no domain package. The rule is in
`documentation/writing-a-plugin.md` section 1, `readme.md`, and `glossary.md`. `TimeWarp.DevTools.Diagrams` is
now the generic viewer only: catalog, sidebar, viewport, source pane, and live reload. It sits
behind a provider contract. `DiagramKind` is an open record, `IDiagramModelReader` reads one C# file,
the new `ISolutionDiagramReader` and `SolutionFile` read the `.slnx`, and the new
`AddDiagramModelReader<T>()` / `AddSolutionDiagramReader<T>()` register providers. The Ramani
readers and the Muundo observed package reader are deleted, along with every Ramani, Muundo, and
Pele package reference and pin. The standalone host no longer adds Diagrams (decision 5A). Its
Design region and the readme name timewarp-ganda's DevTools host as the one-command diagrams
host. Filed and published: timewarp-ramani 049 (Ramani provider on `TimeWarp.Ramani.Roslyn`),
timewarp-muundo 014 (observed package provider), and timewarp-ganda 837 (compose both in the ganda
host). The Diagrams tests now run against test-only fake providers
(`tests/timewarp-dev-tools-diagrams-test-providers`) and a Diagrams test host
(`tests/timewarp-dev-tools-diagrams-test-host`). Tests of Ramani and Muundo reader internals were
removed with the readers, and task 049 lists them to port. One fix along the way: `DiagramKind`
is a plain positional record because TimeWarp.State's generated clone builds it with default
arguments, so constructor null checks threw on every page action.

Gates (final tree):

- `./bin/dev build`: succeeded, 0 warnings, 0 errors
- `./bin/dev test` has no `files` parameter, so each file ran with `dotnet run --file <file>` from `tests/timewarp-dev-tools-tests`, one after another:
  - `diagram-catalog.build.cs` (renamed from `diagram-readers.read.cs`): 5/5 passed
  - `diagram-catalog.reread.cs`: 4/4 passed
  - `diagrams-plugin.render.cs`: 13/13 passed
  - `diagrams-sidebar.render.cs`: 5/5 passed
  - `diagrams-host.browser.cs`: 7/7 passed
  - `diagrams-layout.browser.cs`: 3/3 passed
  - `standalone-host.browser.cs`: 6/6 passed
- `./bin/dev deps check`: not run. No package was added or bumped; only the Diagrams pins were removed from `Directory.Packages.props`.
- Static check: no csproj, props, targets, or runfile `#:package` in `source/`, `tests/`, or `tools/` names a package that timewarp-ramani, timewarp-muundo, or timewarp-taratibu produce (0 files).
- `ganda task wave --reposet architecture --dry-run`: still refuses with the same ring. That is expected before merge, because the wave reads each repo's master checkout. Re-run it after merge to check the last checklist item.

Evidence: [evidence/diagrams.png](evidence/diagrams.png) (see [evidence/readme.md](evidence/readme.md)).

### How to validate

Smoke:

1. `./bin/dev build`, then `grep -rn "TimeWarp.Ramani\|TimeWarp.Muundo\|TimeWarp.Pele" source tests tools Directory.Packages.props --include=*.csproj --include=*.props --include=*.cs`.
2. `./bin/dev run` and open http://localhost:5290.
3. `Diagrams__RepositoryRoot=$PWD/tests/fixtures/diagrams/sample-repository ASPNETCORE_URLS=http://localhost:5297 dotnet run --project tests/timewarp-dev-tools-diagrams-test-host`, then open http://localhost:5297/diagrams.
4. After merge: `ganda task wave --reposet architecture --dry-run`.

Expect:

1. The build is green. The grep prints nothing.
2. The navigation shows Repo explorer and About, with no Diagrams.
3. The sidebar lists Observed Package Diagram, State Machines, and Class Models, and the door machine draws.
4. The wave prints tiers with no package graph cycle.

### Review

Round 1, roster general, effort 3. Counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). Disposition: clean. No wontfix and no escalation. The implementer restatement matches the original task, so there is no misread under Learnings. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md` (Evidence names `evidence/diagrams.png`), `review/disposition.md`.

## Session

- Created: 1ab1fcb4-9795-413e-951a-ca11090144ed (2026-12-14)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 0b5d04df-19e2-4d47-88a0-80b284eb365d, max-turns 500, Done — 2026-12-14T10:12:06Z
- Review oracle: Grok 4.7 (xAI), session 01a27409-c48c-7583-95af-e003eb3025f2, effort 3, roster general, round 1, disposition clean (2026-12-14)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27409-c48c-7583-95af-e003eb3025f2, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-14T10:21:07Z

## Review

- Round 1: Done

## Notes

- Working material: `rfc/rfc.md`. It is not a rule until folded in.
- Research behind the evidence table was read from the master checkouts on 2026-12-14.
