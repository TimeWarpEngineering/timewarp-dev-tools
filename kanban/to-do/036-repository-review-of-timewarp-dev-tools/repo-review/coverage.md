# Coverage

One row per area. An area gets its row when its boundary is reviewed. Boundaries with no row yet
are not reviewed; `scope.md` lists them all.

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
