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

## Acceptance criteria

- [ ] The cause of the missing scroll bar is named in `## Results`.
- [ ] In a browser at about 1886 by 1030, the Repo Explorer page for this repository scrolls to its last project, with a visible scroll bar in both themes, and the header and navigation stay in place.
- [ ] A browser test fails on the old layout and passes on the new one.
- [ ] The page changes repository from a typed path and from the browse control, without a host restart.
- [ ] A folder with no `.slnx`, and a path that does not exist, each render the message and leave the chooser usable.
- [ ] The host started with no configured path shows the chooser.
- [ ] `./bin/dev build` is green and the standalone host, repo explorer, and state plugin runfiles are green.

## Checklist

- [ ] Reproduce the scroll problem and record the cause
- [ ] Shell layout: fixed header and navigation, scrolling content
- [ ] Repository path box and server-side folder browse
- [ ] Tests, evidence shots in both themes, readme

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11)

## Notes

- Origin: Steven 2026-12-11, with a screenshot: "no scroll bar showing up so can't see below. And if only takes a folder input why not let me choose one?"
- The shell change ships in `TimeWarp.DevTools.Shell`. A release after this task needs a version bump first.
- `./bin/dev test` takes no file arguments. Run each test file with `dotnet run --file`, one after another.
