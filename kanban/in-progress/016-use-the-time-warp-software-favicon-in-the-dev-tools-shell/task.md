# Use the TimeWarp Software favicon in the DevTools shell

## Description

`source/timewarp-dev-tools-shell/components/App.razor` currently defines no `<link rel="icon" ...>` tag, so browser tabs for DevTools hosts show a generic default icon.

Add the same favicon used by `https://timewarp.software/` (`public/assets/logos/logo.png` in `timewarp-software`) to `TimeWarp.DevTools.Shell` so every host built on the shell inherits it automatically.

## Requirements

- Copy `public/assets/logos/logo.png` from `/home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-software/master/public/assets/logos/logo.png` (64x64 RGBA PNG, 4,778 bytes, SHA-256 `1b48c88c93c4d7dcf2944556884a17ba41fe4acfa6f6c68680019a5429da1bd8`) to `source/timewarp-dev-tools-shell/wwwroot/favicon.png`.
- Reference it in `source/timewarp-dev-tools-shell/components/App.razor` inside `<head>`:
  `<link rel="icon" type="image/png" href="@Assets["_content/TimeWarp.DevTools.Shell/favicon.png"]" />`
- Keep `favicon.png` packed inside `TimeWarp.DevTools.Shell`'s static web assets so downstream hosts (standalone host, Aspire template hosts, `timewarp-ganda` host) serve it via `MapStaticAssets()` with zero extra configuration.
- Add or extend a Jaribu test in `tests/timewarp-dev-tools-tests/` asserting that:
  - The rendered page HTML contains `<link rel="icon" type="image/png" ...>`.
  - Fetching the resolved `href` from the host returns HTTP 200 with `image/png` content type and non-empty PNG bytes matching `source/timewarp-dev-tools-shell/wwwroot/favicon.png`.
- Do not bump the repo version and do not cut a release.

## Acceptance criteria

- [x] `source/timewarp-dev-tools-shell/wwwroot/favicon.png` matches `timewarp-software`'s `public/assets/logos/logo.png` (SHA-256 `1b48c88c93c4d7dcf2944556884a17ba41fe4acfa6f6c68680019a5429da1bd8`).
- [x] `source/timewarp-dev-tools-shell/components/App.razor` emits `<link rel="icon" type="image/png" href="@Assets["_content/TimeWarp.DevTools.Shell/favicon.png"]" />`.
- [x] A Jaribu test verifies the `<link rel="icon">` tag and a `200 OK` `image/png` response for its `href`.
- [x] `./bin/dev build` and the affected shell/host Jaribu runfile tests pass.

## Goal (implementer restatement)

Browser tabs for every DevTools host should show the TimeWarp Software logo, not a default icon. The shell (`TimeWarp.DevTools.Shell`) owns the page head, so the icon ships there and every host gets it through `MapStaticAssets()` without any setup of its own.

Done means:
- `source/timewarp-dev-tools-shell/wwwroot/favicon.png` is a byte copy of timewarp-software's `public/assets/logos/logo.png` (SHA-256 `1b48c88c…1bd8`).
- `App.razor` has `<link rel="icon" type="image/png" href="@Assets["_content/TimeWarp.DevTools.Shell/favicon.png"]" />` in `<head>`.
- A Jaribu test renders the page, finds that link, fetches its href, and gets 200, `image/png`, and the same bytes as the repo file.
- `./bin/dev build` and the affected runfile tests pass. No version bump, no release.

## Checklist

- [x] Copy `logo.png` from `timewarp-software` to `source/timewarp-dev-tools-shell/wwwroot/favicon.png`
- [x] Add `<link rel="icon" type="image/png" ...>` in `source/timewarp-dev-tools-shell/components/App.razor`
- [x] Add test verifying the icon link and `image/png` response
- [x] Verify `./bin/dev build` and shell/host tests pass

## Session

- Created: 369028 (2026-12-14)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 27c81da4-b8a4-4708-b224-351f8d19bbea, max-turns 500, Done — 2026-12-14T01:44:03Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ce1b66eb-ee39-40f0-91d9-81478529ae11, max-turns 500, Done — 2026-12-14T01:45:05Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 01a27239-93b5-7842-8acc-188d1b7e1783, effort 2, roster general, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-14
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27239-93b5-7842-8acc-188d1b7e1783, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-14T01:52:07Z
- CI fix: collection project now writes the static web assets manifest `MapStaticAssets` needs (run 49195257391, head b8cbd259)

## Results

The DevTools shell carries the TimeWarp Software favicon, and the favicon tests pass in CI's collection host. `wwwroot/favicon.png` is a byte copy of timewarp-software's `public/assets/logos/logo.png` (SHA-256 `1b48c88c93c4d7dcf2944556884a17ba41fe4acfa6f6c68680019a5429da1bd8`). `App.razor` links it through `@Assets[...]`, so a host that calls `MapStaticAssets()` serves `_content/TimeWarp.DevTools.Shell/favicon.<hash>.png`. CI failed both favicon tests because that call looks for `timewarp-dev-tools-tests.staticwebassets.endpoints.json`, and the collection project was not a web app, so the file was never written. The collection project now imports the static web assets SDK in Root mode, which writes that manifest and the runtime manifest, including the shell favicon's `_content` route. No version bump, no release.

Gates:
- `./bin/dev build`: succeeded, 0 warnings, 0 errors
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-shell.favicon.cs`: 2/2 passed (`dev test` has no files parameter)
- `dotnet tests/timewarp-dev-tools-tests/bin/Release/net11.0/timewarp-dev-tools-tests.dll --filter-class Favicon_Given_`: 2/2 passed (the CI collection host; this is the path that threw on the missing manifest)
- `./bin/dev deps check`: not run, no package reference changed

Evidence (from `./bin/dev run`, see `evidence/readme.md`):
- [evidence/app.png](evidence/app.png): the `/` page rendered by the edited `App.razor`, with the icon link in its head
- [evidence/about.png](evidence/about.png): the `/about` page with the icon link in its head
- [evidence/favicon-png.png](evidence/favicon-png.png): the logo served from the link's href (200, `image/png`)

### How to validate

Smoke:
1. `./bin/dev build`
2. `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-shell.favicon.cs`
3. `dotnet test tests/timewarp-dev-tools-tests/timewarp-dev-tools-tests.csproj -c Release -- --filter-class Favicon_Given_`
4. `./bin/dev run`, open http://localhost:5290/, and look at the browser tab.

Expect:
1. The build succeeds with no warnings, and `tests/timewarp-dev-tools-tests/bin/Release/net11.0/timewarp-dev-tools-tests.staticwebassets.endpoints.json` lists `_content/TimeWarp.DevTools.Shell/favicon.png`.
2. Both tests pass: `Page_Should_LinkPngIcon` and `IconHref_Should_ServeShellFaviconPng`.
3. The same two tests pass inside the collection assembly, which is what CI runs.
4. The tab shows the TimeWarp Software logo (the purple and blue figure eight). `curl -I` on the link's href returns `200` with `Content-Type: image/png`.

### Review disposition

- Rounds: 1. Roster: general. Effort: 2.
- Final counts: bug 0, suggestion 0, nit 0. Open 0.
- Disposition: clean. The restatement matches the task. No wontfix. No escalation.
- Paths: `review/review-framework.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done

## Notes

- Origin: Steven 2026-12-14: "Give the fave icon for the dev tools use same as https://timewarp.software/".
- Source asset on `https://timewarp.software/`: `<link rel="icon" href="/assets/logos/logo.png" type="image/png" />` in `timewarp-software/public/index.html`.
