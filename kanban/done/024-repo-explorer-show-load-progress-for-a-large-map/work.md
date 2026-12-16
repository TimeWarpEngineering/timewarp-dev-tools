# Task 024 work

## Goal (implementer restatement)

A large repository (`timewarp-architecture`, about 63 s) shows only "Loading the repository..." for
the whole load, so a slow load looks like a hung host. Make the load report where it is and show it.

- The load reports stages: opening the solution, the design-time build, and mapping project n of N.
  The design-time build has no count, so it reports only its start and its completion.
- While a load runs the page shows the current stage, the project count as mapping advances, and the
  elapsed time, which keeps moving between stage reports.
- A finished load shows today's summary with its total time; a failed load shows today's message.
  Neither leaves a progress line behind.
- The progress the page shows lives in `RepoExplorerState` (TimeWarp.State), so a re-render during
  the load keeps it. A load that another choice replaced (an Open from this or another circuit)
  stops reporting: the page shows the new load's stages from its start, never the old load's.
  `RepositoryExplorer`'s current load (the one `LatestAsync` follows) is the only source of progress.
- Measure the stage boundaries on `timewarp-architecture` and record them under `## Results`, with a
  screenshot of a load in progress.
- Tests: the stage sequence on the sample fixture, and the superseded-load case.
- No version bump, no release.

Acceptance: build green; the new and edited test files pass; the measured boundaries and the
screenshot are recorded.

## Results

The Repo Explorer now shows where a load is instead of a bare "Loading the repository...". The
loader reports its stages (opening the solution, the design-time build, then mapping project n of
N). `RepositoryExplorer` keeps one `LoadRun` beside each started load. Only the current load, the one
`LatestAsync` follows, publishes `LoadStatusChanged`, so a load another choice replaced goes quiet. A
one-second heartbeat keeps the elapsed time moving through the design-time build. The page copies
the status into `RepoExplorerState.RepositoryLoadStatus` with a new `RefreshLoadStatus` action and
shows the stage, the project count and the elapsed seconds. `StartLoading` and `Adopt` clear the
status, so a finished load shows only its summary and a failed load only its message. This also
fixes a latent bug the progress actions exposed: the Load, Open and Reload handlers took the state
instance before their long `await`, and TimeWarp.State clones the state for each action, so a
refresh during the load made `Adopt` write into a state the store no longer held and the page stayed
on the loading line. The handlers now read the state after the await. No version bump and no
release.

Measured stage boundaries on `timewarp-architecture` master (15c200477, 55 projects), started from
the page (Change repository → Open) on the Release host, from the host's Information log:

| Stage | Start | End | Duration |
|---|---|---|---|
| Opening the solution | 0 ms | 529 ms | 0.5 s |
| Design-time build | 530 ms | 12,433 ms | 11.9 s |
| Mapping projects (0 → 55 of 55) | 12,433 ms | 30,910 ms | 18.5 s |
| Whole load (summary "loaded in") | | 30,927 ms (page: 30,928 ms) | |

The page's sampled line, once per second: "Running the design-time build..." 0 s → 12 s, then
"Mapping projects: 2 of 55 done..." 13 s, 7 → 10 → 16 → 20 → 21 of 55 by 18 s, held at 21 of 55
from 19 s to 29 s (one heavy project), 43 of 55 at 30 s, then the summary "55 projects · 3,879 types
· 94 routes · loaded in 30,928 ms". This run took 31 s against the 63 s of the 2026-12-16
measurement in task 018: the machine and its build caches were warm.

Evidence: [evidence/repo-explorer.png](evidence/repo-explorer.png) (mapping, 10 of 55, 16 s),
[evidence/repo-explorer-design-time-build.png](evidence/repo-explorer-design-time-build.png) (design-time
build, 7 s), [evidence/repo-explorer-loaded.png](evidence/repo-explorer-loaded.png) (finished, summary),
described in [evidence/readme.md](evidence/readme.md).

### How to validate

Gates run on the committed tree:

- `./bin/dev build`: green, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.progress.cs` (new): 3 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-progress.render.cs` (new): 3 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.open.cs` (covers `RepositoryExplorer`): 6 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs` (covers the page and the state handlers): 7 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs` (covers the page, prerender and the real loader): 14 passed.
- `./bin/dev deps check`: not run, no package reference changed.
- The browser runfiles and the Diagrams files (which implement `IRepositoryLoader` and keep compiling through the interface's default progress overload) were not run here; CI runs the full suite.

Smoke:

1. From this worktree: `./bin/dev run` (or, if port 5290 is taken,
   `ASPNETCORE_URLS=http://localhost:5391 RepoExplorer__RepositoryRoot="$PWD" dotnet run -c Release --no-launch-profile --project source/timewarp-dev-tools-host`).
2. Open the Repo Explorer, click Change repository…, type the path of a large repository (for
   example a `timewarp-architecture` checkout) and press Open.

Expect:

- The line under the bar reads "Opening the solution...", then "Running the design-time build..."
  with the seconds counting up every second, then "Mapping projects: n of N done..." with n rising.
- The repository being loaded is shown at the end of the line.
- When the load finishes, the line disappears and the bar shows the summary with "loaded in … ms".
- Opening a path whose load fails (for example a folder whose `.slnx` cannot be read) shows the
  existing message with no progress line left behind.
- While one tab loads, opening another repository from a second tab switches the first tab's line to
  the new repository's first stage, never the old load's.

### Review

Round 1, roster general, effort 3 (by-diff). No findings. Disposition: clean. Final counts: bug 0, suggestion 0, nit 0, all open 0. The implementer restatement matches `task.md`; no misread.

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done

## Notes

- Stage split: "opening the solution" ends at the MSBuild workspace's first project report (the
  BuildHost started and the first project was evaluated); the rest of `OpenSolutionAsync` is the
  design-time build. Roslyn's per-project reports are not passed on as a count: they arrive per
  target framework and per operation (evaluate, build, resolve), out of order.
- `IRepositoryLoader` gained a progress overload with a default implementation that forwards to the
  existing two-argument `LoadAsync`, so the test loaders and any loader without stages keep compiling.
  `RepositoryMapBuilder.BuildAsync` gained an `IProgress<RepositoryLoadProgress>?` parameter (its only
  caller is `RepositoryExplorer`).
- A cold browser load of a large configured repository still shows nothing until the map is done:
  the prerender awaits the load (task 012/019 design, which the plugin render tests rely on), so the
  progress line appears for loads started from the interactive page (Open, Reload, a second tab's
  choice). See the refactor proposal.

## Refactor proposal

- Let the prerender stop waiting for a load that is still running (render the loading line and let
  the circuit wait), so a cold browser load of a large repository shows progress too. That changes
  what `repo-explorer-plugin.render.cs` reads from the prerendered HTML, so it is a separate card.
- The Diagrams plugin's load handlers may have the same "state taken before the await" shape as the
  Repo Explorer handlers fixed here; any action dispatched during a Diagrams load (a live-reload
  RefreshCatalog, for one) would leave that page on its loading line. Not checked on this task; worth
  a look and the same one-line change.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9d41c370-5c17-433b-aa14-e7c6884bf601, max-turns 500, Done — 2026-12-16T14:47:58Z
- Review oracle: general (grok), session 01a27f53-c785-7b61-9d04-79c00006e2bd, effort 3, round 1, disposition clean — 2026-12-16
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27f53-c785-7b61-9d04-79c00006e2bd, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-16T14:57:37Z
- Installed ganda changed during this walk: was 12288 bytes fdad164acf1e4c449d084df3d0c945cdc406c5f7931398c03b4e14864155a0a0; now 12288 bytes 2a6223180b7ec2a9f55bf3e6899b9ff1afccd379be7a4efc3e928a45debdb551
