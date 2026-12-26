## Goal (implementer restatement)

Highlight the right participant box and the right source line.

- RR-diagrams-06. Look for an exact `data-id` on a `.pele-node` first, mark every match, and fall back to the looser rule only when there is none.
- RR-diagrams-10. Highlight only diagnostics whose `RelativePath` is the entry's.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Session

Task 060 implementation. Confirmed the viewport takes the first token or text match and the source pane collects line numbers across all files. The existing outline applies to every selected shape.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T19:20:07Z

## Results

The viewport highlights every participant box with the selected ID and pans to the first one. Drawings without an exact Pele node keep the first token or text match. The source pane shows all diagnostics and marks only lines referenced in the displayed file.

### How to validate

- Smoke — Open the [Lock deep link with source](evidence/diagram-source-pane.png) in the Diagrams test host against the sample repository. Load the [sequence SVG fixture](evidence/diagrams-viewport.png) as in the browser test. The standalone host omits Diagrams, and the test host supplies class drawings, so Playwright replaced the drawing in the live viewport to exercise sequence selection.
- Expect — Both Lock boxes are outlined. The earlier label and lifeline stay plain. The original class drawing still highlights Lock. The render test supplies two diagnostics from different files and checks that both are listed and only the local line is marked.
- `./bin/dev build` passed with zero warnings and errors after correcting analyzer findings in the tests.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs` passed 14/14.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.browser.cs` passed 6/6.
- `ganda repo audit --fix` passed 48 checks with zero failures and three advisories (build code style, workflow OIDC scope and written paths).
