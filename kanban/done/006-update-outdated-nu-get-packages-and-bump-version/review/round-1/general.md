# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** branch vs `master`, all 43 files, plus the kitchen `## Results` and
`### How to validate` record and the evidence screenshots.

## Summary

The pin moves in `Directory.Packages.props` match the task table one for one (19 packages, each on
its own line: prereleases to the newer prerelease, stables to the newer stable). Both
`Directory.Build.props` files move to `1.0.0-beta.2`. The rest of the diff is the fallout of
TimeWarp.SourceGenerators `1.0.0-beta.22`: TWA0023 renames (public and local) and TWA0053 removal
of XML doc comments, with CS1591 turned off. The renames are mechanical and consistent across
source, tests, readmes, and `documentation/writing-a-plugin.md`. No stale reference to an old
public name remains in the repo. Test assertions are unchanged (46 `Should*` lines removed, 46
added, each a rename), and no skip, pragma, or suppression was added to tests. Removed `//`
comments in tests were folded into the files' Design regions. Risk is low; the one real cost is
downstream.

## Issues

### Issue 1 — Severity: nit
- File: source/timewarp-dev-tools-abstractions/dev-tools-plugin.cs:25
- Description: The release renames public members of the plugin contract:
  `DevToolsPlugin.RootComponent` → `RootComponentType`, `IDevToolsBuilder.Services` →
  `ServiceCollection`, `IDevToolsPluginRegistry.Default` → `DefaultDevToolsPlugin`,
  `DevToolsPluginContext.Plugin` → `DevToolsPlugin`, `ShellState.Theme` → `ActiveThemeMode`, plus
  parameter names. The commit is marked `build!`, but `## Results` does not call this a breaking
  change or name the one org consumer: timewarp-ganda pins `TimeWarp.DevTools.Abstractions` and
  `TimeWarp.DevTools.Shell` `1.0.0-beta.1`, and its board and intake plugins override
  `RootComponent` (`source/timewarp-ganda-board-plugin/board-plugin.cs:28`,
  `source/timewarp-ganda-intake-plugin/intake-plugin.cs:30`). Those stop compiling when ganda
  bumps to `1.0.0-beta.2`.
- Suggestion: Name the breaking renames and the timewarp-ganda migration (one property rename per
  plugin) in `## Results`, so the release and the ganda bump know.
- Status: open (see `merged.md` M1 for the final status)

## Considered, not raised

- **CS1591 set to `none` and XML doc comments removed** (`.editorconfig:426`). Checked against the
  TimeWarp.SourceGenerators `1.0.0-beta.22` readme in the local NuGet cache: TWA0053 does report an
  XML doc comment outside Purpose, Design, or Open Questions, and is on by default. The two rules
  cannot both pass on a public member, so one of them has to give. The change says which one and
  why in `.editorconfig` and in `## Results`, which is the documented-change exception, not a silent
  suppression. The contract text the XML docs carried (id pattern, duplicate and `about` ids,
  when `ConfigureServices` and `MapEndpoints` run, `SubPath` without a leading slash, `/` opens the
  first plugin, the mediator requirement, run-mode-only Aspire resource) is in
  `documentation/writing-a-plugin.md` and the package readmes. Opting out of TWA0053 instead would
  silence the org's newer default rule.
- **`./bin/dev test` not run.** `## Results` lists each of the seven test runfiles in
  `tests/timewarp-dev-tools-tests/` with pass counts; that is every test file in the directory.
  CI runs the full suite. Not a gap.
- **`base.ConfigureServices` / `base.MapEndpoints` calls** added in overrides and in the docs
  example. The base bodies are empty; the calls are harmless and match the stated analyzer need.
- **`DevToolsPluginContext.DevToolsPlugin` property of type `DevToolsPlugin`** (same name as its
  type). Legal C# ("Color Color"); the build record is green.
