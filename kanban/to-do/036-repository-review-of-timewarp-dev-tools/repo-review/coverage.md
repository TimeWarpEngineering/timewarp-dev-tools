# Coverage

One row per area. An area gets its row when its boundary is reviewed. `scope.md` lists the
boundaries; all seven are reviewed.

| Area | Boundary | Status | Reason |
|------|----------|--------|--------|
| `source/timewarp-dev-tools-abstractions/` | `shell` | examined | read all 11 files |
| `source/timewarp-dev-tools-shell/` | `shell` | examined | read 34 of 35 files; the row below is the other one |
| `source/timewarp-dev-tools-shell/wwwroot/favicon.png` | `shell` | skipped | binary image |
| `source/timewarp-dev-tools-host/` | `shell` | examined | read all 4 files |
| `source/timewarp-dev-tools-hosting/` | `shell` | examined | read all 4 files |
| `source/timewarp-dev-tools-state/` | `state` | examined | read all 65 files |
| `source/timewarp-dev-tools-repo-explorer/`, files at its root | `explorer-core` | examined | read all 9 files |
| `source/timewarp-dev-tools-repo-explorer/browsing/`, `loading/`, `map/` | `explorer-core` | examined | read all 22 files |
| `source/timewarp-dev-tools-diagrams/` | `diagrams` | examined | read all 50 files |
| `source/timewarp-dev-tools-repo-explorer/components/` | `explorer-ui` | examined | read all 15 files |
| `source/timewarp-dev-tools-repo-explorer/features/` | `explorer-ui` | examined | read all 23 files |
| `source/timewarp-dev-tools-repo-explorer/wwwroot/` | `explorer-ui` | examined | read both files |
| `tools/` | `delivery` | examined | read all 12 files |
| `.github/`, `msbuild/`, `.tools/`, `.vscode/`, `source/Directory.Build.props` | `delivery` | examined | read all 6 files |
| `documentation/`, `skills/` | `delivery` | examined | read the plugin guide; the two `.gitkeep` files are empty |
| `assets/` | `delivery` | skipped | one PNG and two generated SVG images; only type and size were checked |
| Root files, except the row below | `delivery` | examined | read all 11 files |
| `oracle-ci-fix-*.prompt.md` (5 files) | `delivery` | sampled | read the headers and searched the log excerpts |
| `tests/timewarp-dev-tools-tests/` | `tests` | examined | read all 57 files |
| `tests/timewarp-dev-tools-diagrams-test-host/`, `tests/timewarp-dev-tools-diagrams-test-providers/` | `tests` | examined | read all 10 files |
| `tests/Directory.Build.props`, `tests/.gitkeep` | `tests` | examined | read both files |
| `tests/fixtures/`, except the row below | `tests` | examined | read all 41 files |
| `tests/fixtures/diagrams/many-repository/`, the 44 `.cs` files | `tests` | sampled | read 2; a search confirmed that each declares one model |
