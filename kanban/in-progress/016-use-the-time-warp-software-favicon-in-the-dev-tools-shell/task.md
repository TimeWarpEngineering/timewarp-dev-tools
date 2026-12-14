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

- [ ] `source/timewarp-dev-tools-shell/wwwroot/favicon.png` matches `timewarp-software`'s `public/assets/logos/logo.png` (SHA-256 `1b48c88c93c4d7dcf2944556884a17ba41fe4acfa6f6c68680019a5429da1bd8`).
- [ ] `source/timewarp-dev-tools-shell/components/App.razor` emits `<link rel="icon" type="image/png" href="@Assets["_content/TimeWarp.DevTools.Shell/favicon.png"]" />`.
- [ ] A Jaribu test verifies the `<link rel="icon">` tag and a `200 OK` `image/png` response for its `href`.
- [ ] `./bin/dev build` and the affected shell/host Jaribu runfile tests pass.

## Checklist

- [ ] Copy `logo.png` from `timewarp-software` to `source/timewarp-dev-tools-shell/wwwroot/favicon.png`
- [ ] Add `<link rel="icon" type="image/png" ...>` in `source/timewarp-dev-tools-shell/components/App.razor`
- [ ] Add test verifying the icon link and `image/png` response
- [ ] Verify `./bin/dev build` and shell/host tests pass

## Session

- Created: 369028 (2026-12-14)

## Notes

- Origin: Steven 2026-12-14: "Give the fave icon for the dev tools use same as https://timewarp.software/".
- Source asset on `https://timewarp.software/`: `<link rel="icon" href="/assets/logos/logo.png" type="image/png" />` in `timewarp-software/public/index.html`.
