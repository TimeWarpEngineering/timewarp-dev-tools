# Round 1 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: nit — Status: fixed
- File: source/timewarp-dev-tools-abstractions/dev-tools-plugin.cs:25
- Description: Public contract renames (`RootComponent` → `RootComponentType`,
  `IDevToolsBuilder.Services` → `ServiceCollection`, `IDevToolsPluginRegistry.Default` →
  `DefaultDevToolsPlugin`, `DevToolsPluginContext.Plugin` → `DevToolsPlugin`, `ShellState.Theme` →
  `ActiveThemeMode`) are breaking for `1.0.0-beta.2`. `## Results` did not say so or name the
  consumer: timewarp-ganda's board and intake plugins override `RootComponent` and pin
  `1.0.0-beta.1`.
- Suggestion: Name the breaking renames and the timewarp-ganda migration in `## Results`.
- Source: general
- Disposition notes: Fixed in the kitchen by the review oracle. `## Results` now has a
  "Breaking for consumers" line that lists the renames and the two timewarp-ganda files. No product
  change needed; the package is beta and the commit is already marked `build!`.

## Duplicates / conflicts

- None. One reviewer.

## Evidence

Each listed screenshot was opened and judged as a product page.

- `evidence/page.png` (route `/`): header "TimeWarp DevTools", theme switch "Theme: System" at top
  right, About selected in the left nav, heading "About TimeWarp DevTools", "Shell version
  1.0.0-beta.2", a table with one row (about, About, TimeWarp.DevTools.Shell, 1.0.0-beta.2), and a
  link to `/_devtools/plugins`. Heading matches the content; the version bump is visible. Placement
  and copy are fine.
- `evidence/plugin-id.png` (`/about`): same page as `page.png`. Correct: `/` opens the first
  plugin, and About is the only plugin in the standalone host.
- `evidence/plugin-id-sub-path-nonfile.png` (`/about/details`): same page again. The About plugin
  does not show its sub path, so this image cannot tell `/about/details` from `/`; the three files
  are byte-identical (md5 `e8ed5d42…`). That is expected for this host and does not hide a defect:
  sub-path routing is asserted in `dev-tools-page.navigation.cs` ("second /second [items/7]").
  Not raised as a finding.
- `evidence/plugin-host.png`: the plugin content area alone: heading, shell version
  `1.0.0-beta.2`, plugin table, JSON link. Rendered inside the host with no error panel.
- `evidence/theme-switch.png`: the theme switch button reading "Theme: System", matching the
  renamed `ShellState.ActiveThemeMode` default.

No page shows a title that disagrees with its content, misplaced chrome, or wrong copy.
