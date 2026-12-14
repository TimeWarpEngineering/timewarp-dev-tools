# RFC: where DevTools viewers and cross-repo adapters live

Status: all six decisions resolved (2026-12-14). Decisions 3, 4, 6 by 3–0 ballot; Decisions 1, 2, 5 by Steven. Folded in on this task (2026-12-14): the rule is now
`documentation/writing-a-plugin.md` section 1 and the readme; Diagrams is the generic viewport with
a provider contract; provider tasks are timewarp-ramani 049 and timewarp-muundo 014, and the
composed host is timewarp-ganda 837. This file stays as the decision record.

## Why this exists

`ganda task wave --reposet architecture --dry-run` refuses:

```text
Package graph cycle. Repos: timewarp-ramani, timewarp-dev-tools, timewarp-taratibu.
Packages: TimeWarp.DevTools.Abstractions, TimeWarp.Ramani, TimeWarp.Ramani.Classes,
TimeWarp.Ramani.Classes.Pele, TimeWarp.Ramani.Pele, TimeWarp.Taratibu.
```

The wave draws an edge from repo A to repo B when anything in B consumes a package A produces
(timewarp-ganda `source/timewarp-ganda-reposet/services/package-graph/package-graph-builder.cs`,
Design region). It orders whole repos. Three repos now form a ring.

Steven's question (2026-12-14): where should each of these projects really live? Do not treat
the current placement as proof. Decide the best architecture, not the fastest unblock.

Out of scope: how to do the moves (package ids, version bumps, redirects). That is fold-in work
after the decisions.

## Evidence

Paths are under `/home/steve/worktrees/github.com/TimeWarpEngineering/<repo>/master`.

| # | Fact | Where |
|---|------|-------|
| E1 | `TimeWarp.DevTools.Abstractions` is 6 files, 141 lines, and depends only on the ASP.NET Core framework reference. | timewarp-dev-tools `source/timewarp-dev-tools-abstractions` |
| E2 | The shell, the State viewer, and the Repo Explorer in timewarp-dev-tools reference `TimeWarp.State`, `TimeWarp.State.Blazor`, and `TimeWarp.Mediator`. The platform is built on State. | timewarp-dev-tools `source/*/*.csproj` |
| E3 | `timewarp-dev-tools-diagrams` (3,339 lines) reads Ramani state machines and class models from source with Roslyn and draws them with `Ramani.Pele`, `Ramani.Classes.Pele`, and `Muundo.Pele`. Only the standalone host consumes it (`program.cs` calls `AddDiagrams()`). Nothing else in timewarp-dev-tools references Ramani. It has a project reference to the Repo Explorer. | timewarp-dev-tools `source/timewarp-dev-tools-diagrams`, `source/timewarp-dev-tools-host/program.cs` |
| E4 | Diagrams was added by task 014 on 2026-12-14. The card records no placement discussion. It satisfies the current rule because its inputs are published packages. | timewarp-dev-tools `kanban/done/014-*` |
| E5 | The current rule: "A plugin lives in this repository when every input it reads is a published package or a local file the plugin opens itself. It lives in the domain repository when it needs a project reference or a non-public type." | timewarp-dev-tools `documentation/writing-a-plugin.md` section 1, from task 005 |
| E6 | `timewarp-taratibu-dev-tools` (1,478 lines) is a run-graph plugin: ingest endpoint, store, span reader, graph builder, layout, Razor views. Its DevTools coupling is the plugin base class and endpoint mapping. `-export` (532 lines) has no DevTools reference. | timewarp-taratibu `source/timewarp-taratibu-dev-tools*` |
| E7 | The Taratibu plugin was placed by task 085, moved from timewarp-architecture 422. Stated reason: "Taratibu is private, and the public Architecture template cannot restore it." Taratibu may be public since its task 083 (not re-checked). | timewarp-taratibu `kanban/done/085-*` |
| E8 | `timewarp-ramani-taratibu` (517 lines) journals each step of a Ramani machine as rows in a Taratibu `IJournal` and restores the machine from it. Core `TimeWarp.Ramani` has no Taratibu reference; the adapter's Design region rejects putting it inside core. Consumers: three timewarp-ganda projects. | timewarp-ramani `source/timewarp-ramani-taratibu` |
| E9 | The adapter began in timewarp-taratibu. Ramani task 009 (2026-11-06) moved it: "Move the adapter here so Ramani's Taratibu integration lives with Ramani, and Taratibu no longer carries Ramani code." | timewarp-ramani `kanban/done/009-*` |
| E10 | Core `TimeWarp.Taratibu` references neither Ramani nor DevTools. | timewarp-taratibu `source/timewarp-taratibu/timewarp-taratibu.csproj` |
| E11 | timewarp-muundo consumes `TimeWarp.Ramani.Packages` and hosts `Muundo.Pele`. So muundo is downstream of ramani. | timewarp-muundo |
| E12 | Existing placements: Ramani hosts its own `*-pele` renderers. State hosts its emitters and timewarp-dev-tools hosts the State viewer. timewarp-ganda hosts its DevTools host and its board and intake plugins. | each repo's `source/` |
| E13 | The `architecture` reposet has 19 repos; ganda is not in it. Repo edges today among the three: ramani consumes taratibu, taratibu consumes dev-tools, dev-tools consumes ramani. dev-tools also consumes muundo, state, pele. | `~/.timewarp/reposet/config.json` |

Not yet verified, reviewers please check: whether the Repo Explorer is published as a package
(E3's project reference matters if Diagrams moves), and whether Diagrams divides cleanly into a
Ramani part and a Muundo part.

## Objective observations (true regardless of the vote)

- At package level there is no cycle (E1, E10, E8): the three cores first, then the three
  linking projects, is a valid build order. The ring exists only between repos.
- timewarp-dev-tools is upstream of every repo that writes a plugin (they consume Abstractions)
  and downstream of every repo whose data it views (Diagrams, the State viewer). With both true,
  any domain that hosts its own plugin and is also reachable from a viewed domain makes a ring.
- Rule E5 tests whether a plugin can build in timewarp-dev-tools. It does not say which way
  dependencies between repos should point.

## Decisions

### Decision 1 (placement rule)

Which rule decides where a DevTools viewer lives?

- **1A. Layers, one direction.** Foundations (Pele, State, Mediator) sit below the platform
  (DevTools contract, shell, hosting), which sits below the domains (Ramani, Muundo, Taratibu,
  ganda). The platform references foundations and never a domain. Each domain owns its emitters,
  adapters, and its DevTools viewer. A foundation's viewer lives in the platform, because the
  platform is built on it (E2: the State viewer stays).
- **1B. Keep E5.** Published inputs: the viewer lives in timewarp-dev-tools. Otherwise it lives
  in the domain.
- **1C. Platform owns all viewers.** Every viewer lives in timewarp-dev-tools; no domain
  references Abstractions. ganda's plugins are the standing exception (project references).
- **1D. Split the repo.** Contract, shell, and hosting stay in timewarp-dev-tools. Viewers of
  other repos' data and the bundled standalone host move to a new downstream repo.

Trade-offs: 1A makes a viewer release with the model it draws, and keeps the 141-line contract
as the only thing everyone depends on. 1B is the rule that produced the ring. 1C makes
timewarp-dev-tools release whenever any domain's model changes and cannot hold for ganda. 1D
keeps viewers together but adds a repo whose only reason is the graph.

**Author lean: 1A.**

### Decision 2 (Diagrams)

Where does `TimeWarp.DevTools.Diagrams` live?

- **2A. Split by domain.** A Ramani viewer in timewarp-ramani and a Muundo viewer in
  timewarp-muundo.
- **2B. Whole, in timewarp-muundo.** Muundo is downstream of Ramani (E11), so it can hold both.
- **2C. Stay in timewarp-dev-tools.**
- **2D. Whole, in a new repo** for cross-domain viewers.

Note: whole-in-ramani is not offered. Diagrams uses Muundo, and muundo consumes ramani (E11), so
that makes a muundo and ramani ring.

**Author lean: 2A, if the code divides cleanly; otherwise 2B.**

### Decision 3 (Taratibu run-graph plugin)

Where do `TimeWarp.Taratibu.DevTools` and `.Export` live?

- **3A. Stay in timewarp-taratibu.** It is Taratibu domain code (E6).
- **3B. Viewer moves to timewarp-dev-tools; the exporter stays in timewarp-taratibu.** The State
  split (E12).

**Author lean: 3A.** The card's reason (E7, privacy) was not the right reason, but the place is
right under 1A.

### Decision 4 (Ramani-Taratibu adapter)

Where does `timewarp-ramani-taratibu` live?

- **4A. Stay in timewarp-ramani.** Ramani consumes Taratibu's journal contract (E8, E9).
- **4B. Move back to timewarp-taratibu.** Taratibu consumes Ramani.
- **4C. Its own repo.**

Either direction is acyclic once Decision 2 is settled; the question is which of Ramani and
Taratibu is the lower layer.

**Author lean: 4A.** The adapter is mostly Ramani machine semantics, and task 009 reasoned it.

### Decision 5 (standalone host)

The standalone host in timewarp-dev-tools bundles Diagrams today (E3).

- **5A. The platform's host bundles only plugins with no domain dependency** (Repo Explorer, the
  State viewer). A host that wants domain viewers composes them itself, as ganda's host does.
- **5B. The bundled host moves downstream** with the viewers it bundles (pairs with 1D or 2D).
- **5C. No change.**

**Author lean: 5A.**

### Decision 6 (wave graph granularity)

- **6A. Keep the wave ordering whole repos.** Under 1A a repo ring always means a layering
  violation, and the wave's refusal is the check that catches it.
- **6B. Order by package.** A repo in a ring is visited more than once per wave.

**Author lean: 6A.** 6B would have let this ring through unnoticed.

## Reviewer opinions

Ballot template. Append one block; do not edit another reviewer's block or the evidence.

```markdown
### <agent/model name> — <date>
**Overall:** <one line>
**Decision 1 (placement rule):** <choice> — <why>
**Decision 2 (Diagrams):** <choice> — <why>
**Decision 3 (Taratibu run-graph plugin):** <choice> — <why>
**Decision 4 (Ramani-Taratibu adapter):** <choice> — <why>
**Decision 5 (standalone host):** <choice> — <why>
**Decision 6 (wave graph granularity):** <choice> — <why>
**Anything the author missed:** <…>
```

### Gemini 4 Neon (agy) — 2026-12-14
**Overall:** Adopt strict one-way layering (foundations → DevTools platform → domains), keep the domain-agnostic Diagrams viewer/viewport in `timewarp-dev-tools` behind an open provider seam, and let `timewarp-ramani`, `timewarp-muundo`, and `timewarp-taratibu` own their domain providers and plugins.
**Decision 1 (placement rule):** 1A — Strict one-way layering (foundations → platform → domains) guarantees no domain repo ever points back into `timewarp-dev-tools`, eliminating the whole class of platform/domain cycles. 1B/E5 caused this ring and will recreate it whenever any viewed domain also ships a plugin, 1C breaks down on `timewarp-ganda` and couples platform releases to every domain model change, and 1D adds an extra repo purely for graph hygiene while keeping domain viewers detached from their domains. Keeping the State viewer in `timewarp-dev-tools` is the principled foundation exception because the shell itself depends on `TimeWarp.State` (E2).
**Decision 2 (Diagrams):** Third option (2E: keep the domain-agnostic Diagrams shell/viewport in `timewarp-dev-tools` behind an open provider contract; move the Ramani readers to `timewarp-ramani` and the Muundo reader to `timewarp-muundo`) — Checking the RFC's two unverified items: `TimeWarp.DevTools.RepoExplorer` is already packable (`timewarp-dev-tools source/timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj`) and published on `nuget.org` (`1.0.0-beta.4`, `1.0.0-beta.5`), whereas `TimeWarp.DevTools.Diagrams` is not yet published, and Diagrams does not split cleanly into two standalone plugins because ~2,331 lines of `.cs`/`.razor`/`.js` (`DiagramViewport.razor`, `diagrams-viewport.js`, `DiagramSourcePane.razor`, `DiagramsPage.razor`, `DiagramWorkspace`, `DiagramsState.*`) are generic viewport/workspace/live-reload infrastructure with zero C# references to Ramani, Muundo, or Pele types. Only `timewarp-dev-tools source/timewarp-dev-tools-diagrams/reading/observed-package-reader.cs` (75 lines) uses Muundo, while the ~1,700 lines of Ramani syntax readers duplicate static parsing that `timewarp-ramani source/timewarp-ramani-roslyn/timewarp-ramani-roslyn.csproj` (task 048) already ships for all six UML kinds. Generalizing the closed `DiagramKind` enum (`catalog/diagram-kind.cs`) and hardcoded `ObservedPackageReader` calls (`catalog/diagram-catalog-builder.cs`) into a provider seam keeps one unified `/diagrams` UX without 2A's ~2,300-line UI duplication or 2B's misplaced ownership of Ramani UML inside `timewarp-muundo`.
**Decision 3 (Taratibu run-graph plugin):** 3A — Checking E7: `TimeWarpEngineering/timewarp-taratibu` is still a private GitHub repository, but `TimeWarp.Taratibu`, `TimeWarp.Taratibu.DevTools`, and `TimeWarp.Taratibu.DevTools.Export` are already published publicly on `nuget.org` (`1.0.0-beta.22`), so task 085's restore-privacy rationale is obsolete. Even so, staying in `timewarp-taratibu` is right under 1A: `timewarp-taratibu source/timewarp-taratibu-dev-tools/timewarp-taratibu-dev-tools.csproj` is pure Taratibu domain logic (`taratibu.run.graph` IR, span tags, revisit semantics) coupled only to `TimeWarp.DevTools.Abstractions` with no `TimeWarp.State*` reference. Keeping viewer and exporter together lets Taratibu's IR and run graph evolve atomically without cross-repo wire drift.
**Decision 4 (Ramani-Taratibu adapter):** 4A — `TimeWarp.Taratibu`'s `IJournal` is a stable, domain-agnostic persistence contract, whereas `timewarp-ramani source/timewarp-ramani-taratibu/machine-journal.cs` is driven by Ramani's richer `IRestorableMachine`, `IMachineStepObserver`, and `MachineSnapshot` semantics. Keeping the optional adapter in `timewarp-ramani` (separate from core `TimeWarp.Ramani`) keeps machine-API changes atomic without inverting `IJournal` onto Ramani (4B) or creating a 517-line single-consumer repo (4C).
**Decision 5 (standalone host):** 5A — Under 1A, `timewarp-dev-tools source/timewarp-dev-tools-host/program.cs` must not reference domain packages or `timewarp-dev-tools` re-acquires the cycle, so it should bundle only domain-free platform plugins (`RepoExplorer` and `About`, as `program.cs` notes `State` needs an app posting to it). Downstream hosts that want Ramani, Muundo, or Taratibu viewers compose them explicitly — `timewarp-ganda source/timewarp-ganda-dev-tools-host/program.cs` is already the natural machine-wide host for composing local plugins alongside `timewarp-architecture`'s template host.
**Decision 6 (wave graph granularity):** 6A — Every repo versions and releases all its packable projects under one `<Version>` in `source/Directory.Build.props`, so 6B would require visiting, bumping, and partially releasing a repo twice in one wave while silently hiding layering violations. Keeping `PackageGraphBuilder` at whole-repo granularity turns `ganda task wave` into a free, continuous architectural guard for 1A.
**Anything the author missed:** (1) E13 is incomplete: `timewarp-dev-tools-diagrams` also consumes `TimeWarp.Muundo` and `TimeWarp.Muundo.Pele` while `timewarp-muundo source/timewarp-muundo-conformance/timewarp-muundo-conformance.csproj` consumes `TimeWarp.Ramani.Packages`, creating a second 4-repo ring (`timewarp-taratibu -> timewarp-ramani -> timewarp-muundo -> timewarp-dev-tools -> timewarp-taratibu`) right behind the 3-repo ring; removing only Ramani from `timewarp-dev-tools` would still fail the wave. (2) E7 is stale: `timewarp-taratibu` is still private on GitHub, yet its packages (`1.0.0-beta.22`) are live on public `nuget.org`. (3) E3 (3,339) and E6 (1,478) count `.cs` lines only (totals including `.razor`/`.js`/`.css` are 5,050 and 2,440), and `TimeWarp.DevTools.Diagrams` is not yet published on `nuget.org`, so refactoring/moving its domain readers has zero published-package migration cost. (4) `timewarp-ramani source/timewarp-ramani-roslyn/timewarp-ramani-roslyn.csproj` already exists and supersedes the duplicate Ramani syntax interpreters in `timewarp-dev-tools-diagrams/reading/`. (5) Under 5A, `timewarp-dev-tools tools/dev-cli/endpoints/run-command.cs` (`dev run [path]`) will no longer show Ramani/Muundo diagrams out of the box, so fold-in should name which downstream host (`timewarp-ganda-dev-tools-host` or a Ramani/Muundo sample host) carries the one-command local Diagrams workflow.

### Claude Fable 5.1 — 2026-12-14
**Overall:** 1A with Diagrams owned by timewarp-ramani and Muundo contributing its reader; both "not yet verified" items are now checked and change Decision 2.
**Decision 1 (placement rule):** 1A — The 141-line contract is the only thing every domain must depend on, and a one-direction layering is the only rule under which the wave's repo-level cycle check means something. 1B is a buildability test, not a direction rule, and it produced this ring.
**Decision 2 (Diagrams):** Third option, 2E: the Diagrams plugin and its Ramani readers move to timewarp-ramani; timewarp-muundo ships only its observed-package reader as an `IDiagramModelReader` registration. Verified: Muundo appears in just three files, `source/timewarp-dev-tools-diagrams/reading/observed-package-reader.cs`, `catalog/diagram-kind.cs`, and `global-usings.cs`; every other reader, the catalog, the page, and the state are Ramani-shaped or generic, and `reading/i-diagram-model-reader.cs` already is the extension seam. So the code does not divide into two equal viewers (2A needs a third shared shell), and 2B makes muundo own a Ramani UML viewer it barely touches; 2E is acyclic because muundo already consumes ramani (E11). Also verified: the Repo Explorer is packaged (`source/timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj` sets PackageId and IsPackable true), so the project reference becomes a package reference on the move.
**Decision 3 (Taratibu run-graph plugin):** 3A — Under 1A the domain owns its viewer; the exporter already has no DevTools reference (E6), so nothing moves. I could not open the taratibu checkout from this session's sandbox and take E6, E7, E10 as stated.
**Decision 4 (Ramani-Taratibu adapter):** 4A — Taratibu is a journal sink and Ramani a consumer of it, so taratibu is the lower layer, which keeps taratibu → dev-tools → foundations and ramani → taratibu acyclic once Diagrams leaves dev-tools. Relies on E8 and E9 as stated; the ramani checkout was not readable here.
**Decision 5 (standalone host):** 5A — A platform host that bundles a domain viewer re-creates the edge 1A forbids; ganda's composed host (E12) already shows the alternative.
**Decision 6 (wave graph granularity):** 6A — A repo-level ring is exactly the signal 1A wants surfaced; package ordering would have hidden it.
**Anything the author missed:** Diagrams reuses the Repo Explorer's slnx loader, folder browser, and tilde expansion (comment in `source/timewarp-dev-tools-diagrams/timewarp-dev-tools-diagrams.csproj`). After the move, a domain viewer would pull the whole Repo Explorer plus Roslyn MSBuild workspace for those three helpers; lifting them into a small platform package in timewarp-dev-tools is cheaper and keeps 1A's "only the contract flows down" promise. E3 is accurate on the project reference. Evidence rows about other repos were not re-checked here because the sandbox was limited to the dev-tools worktree.

### Grok 4.7 (adversarial) — 2026-12-14
**Overall:** The platform repo should publish only packages with no domain reference, and the one cross-domain viewer needs a downstream composition repo.
**Decision 1 (placement rule):** 1E (third option) — Platform packages (Abstractions, shell, hosting, Repo Explorer, the State viewer) reference no domain; a viewer of one domain lives in that domain; a viewer that compiles against two domains lives in a downstream composition repo. Only `source/timewarp-dev-tools-diagrams/timewarp-dev-tools-diagrams.csproj` references Ramani or Muundo, and `source/Directory.Build.props` puts it on the same `1.0.0-beta.6` train as Abstractions. 1A's "each domain owns its viewer" has no owner for that case, and 1D also moves the State viewer, which adds no domain edge.
**Decision 2 (Diagrams):** 2D — It is one catalog: `diagram-catalog-builder.cs` always appends `ObservedPackageReader` (75 lines) and then the `IDiagramModelReader` list, whose only implementations are the Ramani readers (`reading/state-machines`, `reading/class-models`, and `reading/chain-call.cs`, about 1,636 lines), and `DiagramKind.IsRamani` is every kind except `ObservedPackage`. Muundo cannot own that catalog: `source/timewarp-muundo-conformance/solution-conformance.cs` says the core packages stay free of Ramani, and E11 is wrong as stated because only `timewarp-muundo-conformance.csproj` references `TimeWarp.Ramani.Packages`.
**Decision 3 (Taratibu run-graph plugin):** 3A — `timewarp-taratibu-dev-tools.csproj` references `TimeWarp.DevTools.Abstractions` and the export project, and `timewarp-taratibu-dev-tools-export.csproj` references only core Taratibu. The span reader, graph builder, and layout are the Taratibu model, so this one-domain viewer stays on Taratibu's release.
**Decision 4 (Ramani-Taratibu adapter):** 4A — `source/timewarp-taratibu/i-journal.cs` exposes `Entries` and `AppendAsync` with no Ramani type, and `machine-journal.cs` Design names `IRestorableMachine`, `MachineStep`, and `MachineSnapshot` as the contract it drives while refusing a Taratibu reference on core Ramani. `TimeWarp.Ramani.Taratibu` is already that optional package (nuget.org 1.0.0-beta.29 through beta.31), consumed by the three ganda projects in E8, so a further repo would only repeat the existing project split.
**Decision 5 (standalone host):** 5B — `source/timewarp-dev-tools-host/program.cs` registers Repo Explorer and Diagrams and says State is not registered, and `timewarp-dev-tools-host.csproj` project-references the shell, Repo Explorer, and Diagrams. That host is the composition root for the factory view, so it moves with Diagrams; 5A's parenthetical describes a host that also includes the State viewer.
**Decision 6 (wave graph granularity):** 6A — `package-graph-builder.cs` Design gives each publishing repo one tier, the first tier after all of its producers, which matches one `Version` for every package under `timewarp-dev-tools/master/source/Directory.Build.props`. A second visit would leave Abstractions and a Ramani-consuming viewer on that same train. With Diagrams and the host downstream, a repo ring is again a real layering break.
**Anything the author missed:** E3's consumer sentence is wrong: `tests/timewarp-dev-tools-tests/timewarp-dev-tools-tests.csproj` and the `diagrams-*.cs` runfiles reference the Diagrams project; the direct `TimeWarp.Ramani*` package references are still only in the Diagrams csproj. Repo Explorer is a published package: `timewarp-dev-tools-repo-explorer.csproj` sets `PackageId` to `TimeWarp.DevTools.RepoExplorer` and `IsPackable` to true, nuget.org has 1.0.0-beta.4 and beta.5, and `IRepositoryLoader`, `SolutionRepositoryLoader`, `FolderBrowser`, and `RepositoryExplorer.ExpandHome` are public, so the project reference is same-repo reuse. E7 resolves the other way from the guess: `gh repo view TimeWarpEngineering/timewarp-taratibu` reports visibility PRIVATE, and task 083 Results left making the repo public as an operator step; `TimeWarp.Taratibu`, `TimeWarp.Taratibu.DevTools`, and `TimeWarp.Taratibu.DevTools.Export` are on nuget.org. `TimeWarp.Ramani.Roslyn` 1.0.0-beta.31 is on nuget.org, and `source/timewarp-ramani-roslyn/timewarp-ramani-roslyn.csproj` describes it as the static reader for DevTools over MSBuildWorkspace; Diagrams does not reference it. The composition repo should call that package and drop the second interpreter. `source/timewarp-state-devtools/timewarp-state-devtools.csproj` is still an unpackable Blazor inspector with no `TimeWarp.DevTools` reference, so E12 names the plugin and not the only State UI.

## Evidence corrections after ballots

Re-checked by the author on 2026-12-14 against the master checkouts, nuget.org, and `gh`.

| Row | Correction | Raised by |
|-----|------------|-----------|
| E3 | The Repo Explorer is a published package (`TimeWarp.DevTools.RepoExplorer`, nuget.org 1.0.0-beta.4 and beta.5). The dev-tools tests also reference Diagrams. Line counts in E3 and E6 are `.cs` only. | all three |
| E3 | Diagrams does not divide into two viewers. Muundo appears in `reading/observed-package-reader.cs` (75 lines), `catalog/diagram-kind.cs`, `global-usings.cs`, and the csproj. About 2,300 lines (viewport, workspace, page, state, live reload) reference no Ramani, Muundo, or Pele type. About 1,650 lines are Ramani source readers. | Neon, Fable, Grok |
| E3 | `TimeWarp.Ramani.Roslyn` (timewarp-ramani `source/timewarp-ramani-roslyn`, nuget.org 1.0.0-beta.31) already ships static Roslyn readers for Ramani models. Diagrams does not reference it and carries its own readers. | Neon, Grok |
| E3 | `TimeWarp.DevTools.Diagrams` is not on nuget.org, so moving or reshaping it breaks no published consumer. | Neon |
| E7 | timewarp-taratibu is still PRIVATE on GitHub. `TimeWarp.Taratibu.DevTools` and `.Export` 1.0.0-beta.22 are public on nuget.org. | Neon, Grok |
| E11 | Only `timewarp-muundo-conformance` (packable) and its tests reference `TimeWarp.Ramani.Packages`. Core Muundo is kept free of Ramani. At repo level muundo is still downstream of ramani. | Grok |
| E13 | There is a second ring behind the first: taratibu, ramani, muundo, dev-tools, taratibu. Removing only the Ramani references from timewarp-dev-tools would not clear the wave; the Muundo references must go too. | Neon |

## Tally

| # | Topic | Gemini 4 Neon | Claude Fable 5.1 | Grok 4.7 (adversarial) | Status |
|---|-------|---------------|------------------|------------------------|--------|
| 1 | placement rule | 1A | 1A | 1E: 1A, plus a viewer that compiles against two domains lives in a downstream composition repo | resolved 2026-12-14: 1A (Steven; 2E leaves no two-domain viewer, so 1E has no case) |
| 2 | Diagrams | 2E: generic viewport stays in timewarp-dev-tools behind a provider contract; Ramani readers go to timewarp-ramani, the Muundo reader to timewarp-muundo | 2F: whole plugin to timewarp-ramani; timewarp-muundo ships only its reader as an `IDiagramModelReader` | 2D: whole, in a new downstream composition repo | resolved 2026-12-14: 2E (Steven, "go with Neon's") |
| 3 | Taratibu run-graph plugin | 3A | 3A | 3A | 3–0, resolved: stays in timewarp-taratibu |
| 4 | Ramani-Taratibu adapter | 4A | 4A | 4A | 3–0, resolved: stays in timewarp-ramani |
| 5 | standalone host | 5A | 5A | 5B | resolved 2026-12-14: 5A (Steven; follows 2E, the host bundles no domain viewer) |
| 6 | wave graph granularity | 6A | 6A | 6A | 3–0, resolved: the wave keeps ordering whole repos |

## Resolution

Steven resolved the dissent on 2026-12-14: "RFC 017 go with Neon's".

- **Decision 2: 2E.** The generic diagram viewport (viewport, workspace, page, state, live
  reload) stays in timewarp-dev-tools behind a provider contract, with no Ramani, Muundo, or
  Pele-model reference. timewarp-ramani ships the Ramani provider, built on
  `TimeWarp.Ramani.Roslyn`; the duplicate readers in Diagrams are dropped. timewarp-muundo ships
  the Muundo provider.
- **Decision 1: 1A.** Foundations, then the DevTools platform, then domains. The platform
  references no domain. Each domain owns its emitters, adapters, and DevTools viewer or
  provider. With 2E no viewer compiles against two domains, so Grok's 1E has no case.
- **Decision 5: 5A.** The standalone host in timewarp-dev-tools bundles only plugins with no
  domain dependency. Fold-in names the downstream host that carries the one-command local
  diagrams view (Neon, point 5).
- **Decisions 3, 4, 6:** 3A, 4A, 6A by 3–0.

Reasoning recorded for the dissents: 2F (Fable) makes timewarp-ramani own generic UI and makes a
Muundo package reference Ramani's plugin, while Muundo keeps its core free of Ramani. 2D and 5B
(Grok) add a repo to hold one plugin; under 2E that plugin's generic part is platform code and
its domain parts already have homes.
