# Repository review scope

- Trigger: ganda repo review (comprehensive), 2026-12-23
- Repository: TimeWarpEngineering/timewarp-dev-tools
- Source checkout: /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-dev-tools/master (branch master)
- Host task: 036 (kanban/to-do/036-repository-review-of-timewarp-dev-tools)

## Snapshot identity

- Reviewed revision: 6fb4871b28b27d427835eba5a170786e7afe7558
- Local change identity: e69de29bb2d1d6434b8b29ae775ad8c2e48c5391
- Excluded host folder: kanban/to-do/036-repository-review-of-timewarp-dev-tools
- Host checkout (not the reviewed snapshot): /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-dev-tools/task-036-repository-review-of-timewarp-dev-tools at 7aec165f9243cc2ee7a09a2fd68190d722ae8153

Identity and changed paths are the Flow 253 identity and per-path commands, run in the source
checkout with `<sha>` = the reviewed revision and `<host>` = the excluded host folder.

## Changed paths

- none

## Boundaries

The unit list for `boundary-review`, in risk order. Paths are relative to the source checkout.
`P` stands for `source/timewarp-dev-tools`. Together the rows cover all 434 tracked files outside
`kanban/`.

| Order | Slug | Paths | Files | Lines | Why this place in the order |
|-------|------|-------|-------|-------|-----------------------------|
| 1 | `shell` | `P-abstractions/`, `P-shell/`, `P-host/`, `P-hosting/` | 54 | 1,498 | The published plugin contract and its composition; every plugin, here and in other repos, depends on it |
| 2 | `state` | `P-state/` | 65 | 4,552 | Untrusted HTTP ingest, CORS, and a process-wide log shared across circuits |
| 3 | `explorer-core` | `P-repo-explorer/` except `components/`, `features/`, `wwwroot/` | 31 | 3,313 | Roslyn loading, shared async load state, map and route rules; Diagrams compiles against it |
| 4 | `diagrams` | `P-diagrams/` | 50 | 4,340 | Provider contract for other repos, file watcher, live reload, shared async load state |
| 5 | `explorer-ui` | `P-repo-explorer/components/`, `features/`, `wwwroot/` | 40 | 5,062 | Page state, keyboard and jump behavior, the largest component in the repo |
| 6 | `delivery` | `tools/`, `.github/`, `msbuild/`, `.tools/`, `.vscode/`, `assets/`, `documentation/`, `skills/`, `source/Directory.Build.props`, and every root file | 40 | about 3,200 | Release pipeline, package pins, documentation drift |
| 7 | `tests` | `tests/` | 154 | 17,828 | Coverage of the areas above; fixtures may be sampled |

`x` is reserved for cross-boundary findings.

Neighbour surface a reviewer may read without owning it:

- `shell`: the four `*-plugin.cs` and `*-builder-extensions.cs` files that implement the contract.
- `state`, `explorer-core`, `explorer-ui`: `P-abstractions/` and `P-shell/dev-tools-application-extensions.cs`.
- `diagrams`: `P-abstractions/`, `P-repo-explorer/` `loading/`, `browsing/`, `map/`,
  `repository-explorer.cs`, and `tests/timewarp-dev-tools-diagrams-test-providers/`.
- Any product boundary: the tests that cover it, as evidence. Findings about test code itself
  belong to `tests`.

Out of scope as review targets: `kanban/` (431 tracked files; task history, evidence for intent
only) and untracked build output (`bin/`, `obj/`, `artifacts/`).

## Budgets

| Budget | Limit | Reason |
|--------|-------|--------|
| Boundary reviews | 7 | One per boundary. The seeded limit of 6 would leave one boundary unread |
| Files per boundary reviewer | 65 | `state` has 65 files, many of them state actions and scoped CSS under 50 lines |
| Challenge rounds | 2 | The reference's cap |
| Debate iterations each | 3 | As seeded |
| Launcher units per run | 24 | As seeded; seven boundary units plus the later phases fit |

`tests` exceeds the file budget. Its reviewer reads the 57 files of
`tests/timewarp-dev-tools-tests/` first, then the test host and fake providers, and marks fixtures
it does not open `sampled` or `skipped`.

Status: complete
