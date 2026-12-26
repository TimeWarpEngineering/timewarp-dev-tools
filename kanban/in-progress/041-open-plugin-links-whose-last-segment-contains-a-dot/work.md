## Session

- Task 041, implementer-codex, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T18:12:02Z

## Goal (implementer restatement)

- Open plugin links whose last segment contains a dot.
- RR-shell-01: The shell refuses deep links ending in a dotted segment that the contract's `Link` builds.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- First remove `:nonfile` in a test host and request `_framework/blazor.web.js`, one `_content` file, and `/probe/a.b`.
- If a missing asset then reaches the page, keep the constraint and have `Link` refuse the path.
- If `:nonfile` is removed, change the comment in DevToolsPage.razor, the Design regions in node-route.cs and diagram-route.cs, and documentation/writing-a-plugin.md.
- Change only what this card names. Stop before a release.

## Notes

Confirmed the route, Link implementation, Router and four references from the review. Temporarily removed the constraint in the Probe test host with UseStaticWebAssets and MapStaticAssets. The results below determined which fix to keep.

| Request | Without nonfile | With nonfile |
| --- | --- | --- |
| `/_framework/blazor.web.js` | 200 HTML, plugin-not-found | 404 |
| `/_content/TimeWarp.DevTools.Shell/devtools-tokens.css` | 200 CSS | 200 CSS |
| `/probe/a.b` | 200 probe page | 404 |
| `/_content/TimeWarp.DevTools.Shell/missing.css` | 200 HTML, plugin-not-found | 404 |

The literal framework URL was unavailable in this host. The missing stylesheet reaching the page triggered the card's fallback. The constrained host also served `/probe/a.` and `/probe/a.b/` and rejected `/probe/a.b.` and `/probe/a%2Eb`.

## Results

DevToolsPluginContext.Link now throws ArgumentException for paths the shell reserves for static files. Keeping the nonfile constraint preserves HTTP 404 for missing assets. The plugin guide describes the exception and the test host checks link generation against routing.

### How to validate

- Smoke — call Link with `a.b` and `/v1.2/runs.?file=a.b#item.c`, then request the corresponding probe paths and a missing stylesheet.
- Expect — the first call throws for relativePath and its URL returns 404. The second preserves the query and fragment and opens the probe page. The missing stylesheet returns 404.
- `./bin/dev build` passed with zero warnings and errors after moving a comment into Design to resolve TWA0053.
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-shell.test-host.cs` passed all 13 tests.
- `ganda repo audit --fix` passed with 47 checks passed, zero failures and four advisories (build code style, task 040 in another walk, OIDC scope and the unmatched _Imports.cs pattern).
