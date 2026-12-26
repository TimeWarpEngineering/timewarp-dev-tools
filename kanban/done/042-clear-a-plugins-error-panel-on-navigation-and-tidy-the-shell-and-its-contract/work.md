## Goal (implementer restatement)

Clear a plugin's error panel on navigation, and tidy the shell and its contract
- **RR-shell-02:** A plugin's error panel stays after navigation within that plugin.
- **RR-shell-03:** An unknown plugin icon name is replaced silently.
- **RR-shell-04:** `RelatedLinkRequest` holds two shapes behind an enum and nullable members.
- **RR-shell-05:** `DevToolsShell` cascades itself and nothing receives it.
- **RR-shell-06:** Two identical `_Imports.razor` files in the shell.
- **RR-shell-07:** Documentation drift: the builder's Design region names `AddStatePlugin`, which does not exist.

Two contract changes break callers on purpose: an unknown icon name throws at registration, and `RelatedLinkRequest`
  becomes a closed set of types. timewarp-ganda uses the icon name `Inbox`, which does not exist, so it must change that name
  when it takes the new version.

- **Fix:** in `PluginHost.OnParametersSet`, call `Boundary?.Recover()` when `SubPath` differs from
  the previous value. Do not key by sub path: that would rebuild the page on every deep link.

- **Fix:** resolve the icon in `DevToolsBuilder.Validate` and throw with the unknown name.
  `DefaultIcon` still covers a plugin that sets none. The fallback branch in `PluginIcon.Resolve` can
  then be deleted. ganda changes `Inbox` to a name that exists when it takes the new version.

- **Fix:** a closed hierarchy with a shared `RepositoryRoot` and `Key`: a type request with a
  non-null `TypeFullName`, and a folders request with `Folders`. Delete `RelatedNodeKind` and the
  null check. No sibling repository uses these types yet, so the break stays in this repository.

- **Fix:** delete the `CascadingValue` element and keep its content.

- **Fix:** move one copy to the project root, where it covers both folders, and delete the other.

- **Fix:** change the example to `AddState()`.

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.
### Round 1 fixes

- M1. Document the default icon, registration failure and both request types.
- M2. Run the Diagrams contributor tests and record the result.
- M3. Use a closed class and an exhaustive switch if the SDK supports them.
- M4. Identify the plugin and icon in the registration error and test both names.

## Session

Task 042 implementation in the claimed worktree.

Confirmed all six findings in the claimed checkout. The first build flagged TWA0023 names in the tests. Renamed the variables and cascading parameter to match their types.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T18:27:16Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 075f3f91-a528-480b-a7d9-9076d94390fd, max-turns 120, artifacts verdict.json — 2026-12-26T18:29:25Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T18:31:48Z

## Results

Navigation to a new path within a plugin now clears its error panel while preserving the plugin host. Registration names the plugin and unknown icon in the error and keeps Apps as the default. Related-link contributors receive distinct type and folder requests with the same keys and path normalization as before. The compiler checks that Diagrams handles both request kinds. The plugin guide describes both contracts. The shell shares one imports file, drops its unused cascade and documents AddState(). When timewarp-ganda upgrades, it must replace Inbox with a supported icon.

### How to validate

- Smoke with `./bin/dev run` and open `/about`. Expect the shell header, both navigation icons and the installed plugin table as shown in the [Playwright screenshot](evidence/dev-tools-shell.png). Captured at 1280 × 800.
- Smoke the same-plugin navigation regression below. Expect the failing page to recover at the working subpath with the same host instance.
- `./bin/dev build` passed with zero warnings and zero errors with the closed request hierarchy.
- `dotnet run --file tests/timewarp-dev-tools-tests/plugin-host.error-boundary.cs` passed 4/4.
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-builder.add-plugin.cs` passed 12/12, including the plugin id, icon and parameter name in the registration error.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-related-links.render.cs` passed 10/10.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-related-links.render.cs` passed 7/7, including type and folder requests through the real Diagrams contributor.
- `ganda repo audit --fix` passed 48 checks with zero failures and three advisory warnings covering build code style, OIDC scope and the unmatched `_Imports.cs` pattern in `.editorconfig`.

### Review disposition

- Disposition: clean. Two rounds, effort 2, roster `general`.
- Final counts: 3 suggestions fixed (M1, M2, M3), 1 nit fixed (M4), 0 open, 0 wontfix.
- Records: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
