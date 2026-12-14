# Round 1 — merged findings
**Date:** 2026-12-14
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings were raised.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Gates were not re-run. The PNG on disk was checked with `sha256sum` and `file` because the acceptance criterion is a byte copy of a named hash. It is a 64×64 8-bit RGBA PNG, 4,778 bytes, SHA-256 `1b48c88c93c4d7dcf2944556884a17ba41fe4acfa6f6c68680019a5429da1bd8`. The Debug static-asset endpoint list, already on disk from the implementer's build, names `_content/TimeWarp.DevTools.Shell/favicon.lo3h3aciny.png` as `image/png` with length 4778, and `staticwebassets.pack.json` packs `wwwroot/favicon.png`. That matches the href in `evidence/readme.md`. `App.razor` carries the required `<link rel="icon" type="image/png" href="@Assets["_content/TimeWarp.DevTools.Shell/favicon.png"]" />` inside `<head>`. `MapRazorComponents<App>()` is the document, so every host that maps the shell gets the link. The diff does not touch a version.

### evidence/app.png

The page title is Repo explorer, and Repo explorer is the selected nav item. The content is that page: the worktree path, Reload, the repository field with Open and Browse, `timewarp-dev-tools.slnx: 8 projects, 264 types, 0 routes, loaded in 8,084 ms.`, Routes with `No [ApiRoute] routes found.`, and project cards starting with timewarp-dev-tools-abstractions and timewarp-dev-tools-diagrams. The title matches the content. The header reads TimeWarp DevTools and Theme: System on a light page. Placement is the shell: sidebar, then the main column. The long worktree path wraps in the heading and in the repository field; the folder name is still on the page. `Outside slices` followed by `Outside` is the existing slice group and tier (`repository-map.cs` maps `SliceTier.Outside` to "Outside slices"; the render test expects `data-slice="Outside slices" data-tier="Outside"`). Playwright is headless, so this shot has no tab strip and does not show the icon. The page itself is the shell the link lives on.

### evidence/about.png

Also viewed. The page title is About TimeWarp DevTools, and About is selected. The table lists repo-explorer, diagrams, and about, each at 1.0.0-beta.6, with the shell version on the same line and a link to `/_devtools/plugins`. Theme reads System on a light page. The title matches the content. No tab icon is in the shot.

### evidence/favicon-png.png

Also viewed. This is the image response, not an app page. A small white square holds the purple and blue figure eight, centered on a large dark viewport, which is how a browser draws a 64×64 PNG in a full window. That is the TimeWarp Software logo the task names. There is no page title and no copy.
