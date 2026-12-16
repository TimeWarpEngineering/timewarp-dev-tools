# Work — 022 Repo Explorer: recent repositories in the chooser

## Goal (implementer restatement)

The Repo Explorer's repository chooser (the Change repository… popover, and the in-place chooser
when no map is on screen) lists the repositories this host run has mapped, so switching back to one
is a click, not a typed path.

Acceptance, in my words:

- `RepositoryExplorer` (the host singleton) keeps a recent list in memory: each load that maps a
  repository puts its root first, drops an earlier copy of it, and keeps at most eight. The
  configured repository is in it once its first load mapped it. A load that fails (path removed, no
  solution) changes nothing: a listed path stays listed. Nothing is persisted (no localStorage, no
  settings file, no URL); a restart starts with an empty list that the configured repository's
  first map fills.
- The chooser renders the list, most recent first, as buttons (keyboard reachable with Tab). Picking
  one runs the same Open as typing its path; a removed path shows the existing "does not exist"
  message and the list keeps working (it renders in the in-place chooser too).
- The popover stays usable at 1280 wide: long paths ellipsize with the full path as a title.
- Tests: RepositoryExplorer unit test for order, dedupe, cap, failed-load-keeps-list and reload; a
  bUnit render test for the list in the popover, picking, and a removed path. Existing runfiles that
  cover the explorer still pass. One evidence screenshot of the popover with the list.
- `./bin/dev build` green; no version bump, no release.

## Results

The Repo Explorer's repository chooser now lists the repositories this host run has mapped, under
the path box, most recent first, once each, capped at eight (`RepositoryExplorer.RecentRepositoryLimit`).
`RepositoryExplorer` owns the list in memory: a load adds its root when it brought a map and is still
the current load, so a load another choice replaced does not jump ahead; a failed load (a removed
path, no solution) leaves the list alone, so the removed path stays listed and picking it shows the
existing "does not exist" message. Nothing is persisted (no settings file, localStorage, or URL), so
a restart lists only the configured repository once it maps. `RepoExplorerState.RecentRepositories`
copies the list on every adopted load and each time the popover opens. Each entry is a button
(Tab-reachable) that runs the same Open as a typed path; the repository on screen is bold, marked
`aria-current` and "current". The list also renders in the in-place chooser, so it keeps working after
a failed pick. Long paths ellipsize with the full path as the title, keeping the popover inside 1280.
No version bump, no release.

Evidence: [evidence/repo-explorer.png](evidence/repo-explorer.png) (see [evidence/readme.md](evidence/readme.md)).

### How to validate

Gates run on this tree:

- `./bin/dev build` — green, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.recent.cs` — 6/6 passed (new: order, dedupe, cap, removed path stays listed, loader message not listed, restart, replaced load).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-recent.render.cs` — 2/2 passed (new bUnit: list in popover, pick without typing, removed path message with the list in place).
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.open.cs` — 6/6 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.progress.cs` — 3/3 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-progress.render.cs` — 3/3 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs` — 14/14 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs` — 7/7 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs` — 7/7 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-route-tree.render.cs` — 5/5 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-layout.browser.cs` — 3/3 passed (popover at 1280).
- `./bin/dev deps check` — not run: no package reference changed (and the dev CLI has no such command).

Smoke:

1. `./bin/dev run tests/fixtures/repo-explorer/sample-repository`, open `/repo-explorer` at 1280 x 800.
2. Change repository… → type a second repository with a `.slnx` (e.g. a copy of the fixture) → Open.
3. Change repository… again.

Expect: a "Recent" list with the second repository first (bold, "current") and the fixture second,
each once; Tab reaches each entry; clicking the fixture maps it with no typing and the list reorders.
Delete the second copy and pick it: the "does not exist" message shows with the chooser in place and
the list still there; picking the fixture maps it again. Restart the host: the list holds only the
fixture.

## Notes

- Port 5290 was held by another session's host from the master checkout during evidence capture;
  the evidence host ran this branch's build on port 5391 instead (`--no-launch-profile --urls`). The
  other host was left running.
- The branch was rebased onto origin/master (task 024 had landed) before any change; the only branch
  commit was the kanban move, which master already had.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9dd32fed-fb44-49d2-a6db-e8ebbe1cfc5a, max-turns 500, Done — 2026-12-16T15:15:38Z
