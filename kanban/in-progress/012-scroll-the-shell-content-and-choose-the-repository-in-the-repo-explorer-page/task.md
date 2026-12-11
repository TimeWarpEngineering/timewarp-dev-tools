# Scroll the shell content and choose the repository in the Repo Explorer page

## Description

Steven opened the Repo Explorer in the standalone host (task 011) on 2026-12-11 and reported two problems.

1. No scroll bar shows, so the map below the first screen cannot be reached. Browser: Brave on Linux, window about 1886 by 1030, dark theme, route `/repo-explorer`, this repository's map (7 projects, 165 types).
2. The repository is fixed when the host starts. The plugin takes only a folder, so the page should let him choose one.

The cause of the first is not confirmed. `DevToolsShell.razor.css` sets `min-height: 100vh` on the shell grid and `overflow: auto` on `.devtools-content`, and `RepoExplorerPage.razor.css` sets `overflow: auto` on `.repo-explorer`. Nothing in those files hides overflow. Reproduce it in a real browser before changing anything, and record the cause in `## Results`.

Task 003 said the plugin does not browse the file system. That line came from the groom on 2026-12-11, not from Steven. This task replaces it.

## Requirements

### Scrolling

- Reproduce with Playwright at a viewport near 1886 by 1030 against the standalone host. Name the cause in `## Results`.
- The shell fills the viewport. The header and the navigation stay in place, and the content area scrolls when a plugin's page is taller than the viewport. The fix belongs in the shell, so every plugin gets it.
- The scroll bar is visible in the dark theme and in the light theme. Set `color-scheme` to match the active theme if the bar is drawn in the wrong scheme.
- A plugin page does not need its own `overflow` rule to scroll. Remove the rule on `.repo-explorer` if it is not needed.
- The State inspector still lays out its panels as before.

### Choose the repository

- The Repo Explorer page has a control to change the repository: a text box for the path and a way to browse folders.
- A browser's own folder picker does not give the server an absolute path. The browse control lists directories on the machine that runs the host, read by the server, and the user walks into a folder and picks it. Show directories only. Mark a folder that has a `.slnx` at its root.
- The path the host was started with (`RepoExplorer:RepositoryRoot`, or the `dev run` argument) is the first repository shown. With no configured path, the page shows the chooser, not only a message.
- Picking a folder loads its map in place. A path that does not exist, cannot be read, or has no `.slnx` at its root shows the existing message and keeps the chooser usable.
- The choice is held in memory for the running host. It is not written to a settings file and no cache is added.
- Reload keeps working on the chosen repository.
- Localhost only still holds. The plugin makes no network call. The host is development only, with no authentication, and binds localhost; say in the plugin readme that the browse control lists local directories to anyone who can reach the host.
- Tests are Jaribu runfiles. They use fixture folders in this repository.
- Do not bump the repo version and do not cut a release.

## Goal (implementer restatement)

Two fixes to the standalone DevTools host's Repo Explorer page.

1. **Scrolling.** Find out in a real browser (Playwright, about 1886 by 1030) why a page taller
   than the window cannot be scrolled, write that cause under `## Results`, and fix it in the shell:
   the shell takes exactly the viewport, the header and the navigation stay put, and only the
   content area scrolls. The scroll bar matches the active theme (`color-scheme`). Plugins need no
   `overflow` rule of their own, so the one on `.repo-explorer` goes if it is not needed. The State
   inspector keeps its layout.
2. **Choose the repository.** The Repo Explorer page gets a path text box and a server-side folder
   browser (directories only, `.slnx` folders marked, walk in and pick). The configured path is the
   first one shown; with none, the chooser shows. Picking loads the map in place; a bad path or a
   folder with no `.slnx` shows the existing message and the chooser stays usable. The choice lives
   in memory only, Reload uses it, and no file or network call is added. The plugin readme says the
   browser lists local directories to anyone who can reach the host.

Done when: the cause is recorded; a Playwright test fails on the old layout and passes on the new
one; the page switches repository from a typed path and from the browser without a restart; the
missing path, no-`.slnx`, and no-configured-path cases show the message and the chooser; evidence
shots exist in both themes; `./bin/dev build` and the standalone host, repo explorer, and state
plugin runfiles are green. No version bump, no release.

The CI failure on head `fcf0dc5` is separate from that page work. The collection test assembly's
mediator registers every `MediatorAssembly` handler, including Load, Open, and Reload, which take
`RepositoryExplorer`. The ingest CORS host runs in Development, so the container is validated on
build, and it never called `AddRepoExplorer`. That host has to register the plugin's services so
those handlers can be constructed. State stays the first plugin.

## Acceptance criteria

- [x] The cause of the missing scroll bar is named in `## Results`.
- [x] In a browser at about 1886 by 1030, the Repo Explorer page for this repository scrolls to its last project, with a visible scroll bar in both themes, and the header and navigation stay in place.
- [x] A browser test fails on the old layout and passes on the new one.
- [x] The page changes repository from a typed path and from the browse control, without a host restart.
- [x] A folder with no `.slnx`, and a path that does not exist, each render the message and leave the chooser usable.
- [x] The host started with no configured path shows the chooser.
- [x] `./bin/dev build` is green and the standalone host, repo explorer, and state plugin runfiles are green.

## Checklist

- [x] Reproduce the scroll problem and record the cause
- [x] Shell layout: fixed header and navigation, scrolling content
- [x] Repository path box and server-side folder browse
- [x] Tests, evidence shots in both themes, readme

## Results

The Repo Explorer page did not scroll because FluentUI Blazor 5.1.0 adopts `css/default-fuib.css`, which sets `body { height: 100dvh; overflow: hidden }`. The shell grid had only `min-height: 100vh`, so it grew to the full page height (4796 px for this repository at 1886 by 1030). `.devtools-content` never overflowed, so its `overflow: auto` did nothing, and the body clipped everything below the window with no scroll bar. This was reproduced with Playwright against the standalone host: body `overflow: hidden`, height 1030 px, shell 4796 px, content `scrollHeight == clientHeight`. The shell now takes exactly the viewport (`height: 100dvh`, `minmax(0, 1fr)` rows and columns), and `.devtools-content` is the scroll container. The header and navigation stay in place, and every plugin page scrolls without its own rule, so the `overflow` rule on `.repo-explorer` is gone. `color-scheme` and `scrollbar-color` follow `body[data-theme]`, so the bar is drawn in the active theme. The Repo Explorer page now has a repository path box (Enter or **Open**) and a **Browse...** control. The control lists folders on the host machine, read by the server: folders only, hidden folders skipped, and a folder with a `.slnx` at its root is marked. You walk into a folder and pick it with **Open this folder**. The choice lives on the `RepositoryExplorer` singleton, in memory for the running host. A browser reload and **Reload** keep it, and nothing is written to disk. The configured path is the first repository shown. With no configured path the page shows the chooser above the message. A missing path, an unreadable folder, or a folder with no `.slnx` shows the existing message and the chooser stays usable. The page's interactions are TimeWarp.State actions (`RepoExplorerState`). The plugin now references `TimeWarp.State`, `TimeWarp.State.Blazor`, and `TimeWarp.Mediator`, the same pins as the shell, and opts into the host mediator with `[assembly: MediatorAssembly]`. The State inspector render test is unchanged and green. CI on head `fcf0dc5` (run 48739529588) failed seven ingest CORS tests: the collection assembly's mediator registers Load, Open, and Reload, those handlers take `RepositoryExplorer`, and the Development host validated the container without `AddRepoExplorer`. That host now calls `AddRepoExplorer` after `AddState`, so State stays the first plugin. The inspector keeps its own `.detail` scroll panels inside the shell's content area. No version bump and no release.

Review round 1 fix pass: overlapping loads now settle on the latest choice. `RepositoryExplorer.LatestAsync` awaits a started load and then follows the singleton's current load until the one it awaited is still current, and the Load, Open, and Reload handlers write `RepositoryExplorerResult` only through it, so a slower earlier Open can no longer paint the old repository over a later choice (M1). The page ignores Enter, Open, and Reload while a load runs, and a finished load writes the path box only when the box still holds the text it had when that load started, so text typed during a load is kept. The folder-name button in the browse list is now titled "List the folders inside {name}" (M2).

Review round 2 (general, effort 2, session `01a2640d-42b7-74c0-9d30-3b1b1f7e4ef3`): M1 and M2 are fixed, and the round raised no new findings. Disposition is clean. Final counts: bug 0 open, 1 fixed, 0 wontfix; suggestion 0; nit 0 open, 1 fixed, 0 wontfix. Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`. Build, test, and audit were not re-run; the fix-pass record above covers the delta.

### How to validate

Smoke:

1. `./bin/dev run` and open http://localhost:5290/repo-explorer in a window about 1886 by 1030.
2. Scroll with the mouse wheel to the last project. Switch the theme (dark and light) and scroll again.
3. Type `tests/fixtures/repo-explorer` as an absolute path, press **Browse...**, walk into `sample-repository`, and press **Open this folder**.
4. Type a path that does not exist and press Enter. Then open `tests/fixtures/repo-explorer/browse/without-solution`.
5. Reload the browser tab.
6. Start the host with an empty `RepoExplorer__RepositoryRoot` (`dotnet run --project source/timewarp-dev-tools-host`) and open `/repo-explorer`.
7. With the host on any repository, type this repository's path and press Enter, then type `/tmp/typed-during-load` and press Enter before the map loads.

Expect:

1. The map loads. A scroll bar shows at the right edge of the content area.
2. The page scrolls to the last project. The header and navigation do not move, and the scroll bar is drawn dark in the dark theme and light in the light theme.
3. The browse control lists `browse/` and `sample-repository/` (marked `.slnx`), no files, and then the fixture map (2 projects, `sample-repository.slnx`) loads in place.
4. "does not exist" for the missing path, then "No .slnx file at the repository root" for `without-solution`. In both cases the path box, **Open**, and **Browse...** still work.
5. The page shows the repository chosen last, not the configured one.
6. The chooser (path box, **Open**, **Browse...**) shows above "No repository is configured...".
7. (Review M1) The second Enter is ignored while "Loading the repository..." shows. This repository's map loads, and the path box keeps `/tmp/typed-during-load`.

Gates (run one after another, in the foreground):

- `./bin/dev build`: green, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/folder-browser.list.cs` (new): 5/5 pass.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.open.cs` (new): 5/5 pass.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer.references.cs` (package set changed): 2/2 pass. No HTTP client or AI package came in through TimeWarp.State.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs` (edited): 12/12 pass.
- `dotnet run --file tests/timewarp-dev-tools-tests/state-plugin.render.cs` (State inspector layout): 4/4 pass.
- `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs` (edited): 6/6 pass.
- Old-layout check: with the old shell CSS restored and the chooser kept, `ShellContent_Should_ScrollWithHeaderAndNavigationInPlace` fails. With the old tokens too, it fails on `color-scheme` ("normal", not "dark"). With the new tokens and the old grid, it fails on "The content area does not scroll: it grew to fit the page." (scrollHeight 5378, not greater than clientHeight 5378). With the new CSS it passes.
- Review round 1 fix pass (M1, M2): `./bin/dev build`: green, 0 warnings, 0 errors.
- Fix pass: `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.open.cs` (edited, adds `OverlappingOpens_Should_SettleOnTheLaterChoice`): 6/6 pass.
- Fix pass: `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs` (covers RepoExplorerPage): 12/12 pass.
- Fix pass: `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs` (covers the page in a browser): 6/6 pass.
- Fix pass browser check (Playwright against `./bin/dev run`): Enter during a 5.9 s load of this repository was ignored, the map is this repository, and the path box kept `/tmp/typed-during-load`.
- `./bin/dev deps check`: not run. This repository's dev CLI has no `deps` command (`./bin/dev --capabilities`).
- `./bin/dev test` (full): not run, per the walk rules. CI runs it.
- CI fix (`./bin/dev` has no file argument, so the runfile is the gate): `./bin/dev build`: green, 0 warnings, 0 errors.
- CI fix: `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-ingest-cors.cs`: 8/8 pass.
- CI fix, same class on the collection assembly CI runs: `timewarp-dev-tools-tests --filter-class DevToolsIngestCors`: 8/8 pass.
- `./bin/dev deps check`: not run. No package reference changed, and this repository's dev CLI has no `deps` command.

Evidence (see [evidence/readme.md](evidence/readme.md)):

- [evidence/repo-explorer-dark.png](evidence/repo-explorer-dark.png)
- [evidence/repo-explorer-light.png](evidence/repo-explorer-light.png)
- [evidence/repo-explorer-browse.png](evidence/repo-explorer-browse.png)
- [evidence/repo-explorer-no-repository.png](evidence/repo-explorer-no-repository.png)
- [evidence/about.png](evidence/about.png)
- [evidence/dev-tools-shell.png](evidence/dev-tools-shell.png)
- [evidence/plugin-nav.png](evidence/plugin-nav.png)
- [evidence/devtools-tokens.png](evidence/devtools-tokens.png)
- [evidence/repo-explorer-page.png](evidence/repo-explorer-page.png)
- [evidence/imports.png](evidence/imports.png)
- [evidence/repo-explorer-typed-during-load.png](evidence/repo-explorer-typed-during-load.png)

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 5b2b3be7-434c-4da0-a576-04b5e2b25052, max-turns 500, Done — 2026-12-11T07:23:46Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 76b848f7-a1df-4d2f-acd0-aadb844131c6, max-turns 500, Done — 2026-12-11T07:26:18Z
- Review oracle: round 1 by general (grok, session 01a263fe-e6c4-7af3-b48e-6cb86bdc06c3), effort 3, roster general, max-turns 200, 2026-12-11. Open findings M1 and M2. Disposition waits on a fix pass.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a263fe-e6c4-7af3-b48e-6cb86bdc06c3, max-turns 200, artifacts general.md, merged.md — 2026-12-11T07:37:54Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 924e6dc4-bedd-44e5-82be-f8ae2e7975da, max-turns 500, Done — 2026-12-11T07:42:00Z
- Review oracle: round 2 by general (grok, session 01a2640d-42b7-74c0-9d30-3b1b1f7e4ef3), effort 2, roster general, max-turns 120, 2026-12-11. M1 and M2 fixed. No new findings. Disposition clean.
- Installed ganda changed during this walk: was 12288 bytes c4209af9cb4654e09c2226424bb33bad3b59a25fb513052d10a40daef3c63990; now 12288 bytes d182007203eb13c48d807702edf766048ffefde4d4ca63d12876e7c2ea8affa9
- CI fix: implementer-grok (grok, session 01a26418-278b-7983-933b-f9b8bb1c400e), 2026-12-11. Run 48739529588 failed seven Development ingest CORS tests because `RepositoryExplorer` was not registered. The host now calls `AddRepoExplorer` after `AddState`.

## Review

- Round 1: Blocked — open M1, M2
- Fix pass for round 1: M1 and M2 fixed (see `## Results`). Review round 2 follows.
- Round 2: Done
## Notes

- Origin: Steven 2026-12-11, with a screenshot: "no scroll bar showing up so can't see below. And if only takes a folder input why not let me choose one?"
- The shell change ships in `TimeWarp.DevTools.Shell`. A release after this task needs a version bump first.
- `./bin/dev test` takes no file arguments. Run each test file with `dotnet run --file`, one after another.
