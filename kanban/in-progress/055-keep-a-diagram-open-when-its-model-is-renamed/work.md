## Session

- Implementation: Codex, task 055 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T20:10:18Z

## Goal (implementer restatement)

- Keep a diagram open when its model is renamed.
- Depends on 053.
- RR-diagrams-04: Renaming a model while its diagram is open replaces the diagram with a "not found" note.
- Change only what happens when a new catalog arrives.
- A wrong URL that the user opened must still clear the selection.
- In `Adopt`, keep the selection when its id is still in the catalog, and have the page replace the URL with the entry's new link.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Notes

Task 053 is in done. Verified that DiagramCatalogBuilder.Reread retains the id for a single same-kind rename, DiagramRoute.DiagramSlug includes the model name, and Adopt reapplies the old link.

## Results

When a live catalog update renames a model with the same ID, the Diagrams page keeps the diagram open and replaces its history entry with the new link. It checks the element against the updated diagram and still clears the selection when the user opens an unknown URL.

### How to validate

- `./bin/dev build` passed with zero warnings and errors after correcting two local names flagged by TWA0023.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.browser.cs` passed all seven tests, including the rename, Back navigation and invalid links.
- Smoke the Diagrams test host with a copy of sample-repository. From door-parts, select door and click Closed. Rename the machine to gate in door-machine.cs and save.
- Expect gate to stay open with Closed highlighted and the URL ending in door-machine-gate/elements/closed. Back returns to door-parts. Opening the old door link directly shows the not-found note and no diagram.
- Playwright CLI verified the live rename and the old URL on the test host. See [the renamed diagram](evidence/diagrams-page.png) and [evidence notes](evidence/readme.md).
- `ganda repo audit --fix` passed with 47 checks, zero failures and four warnings.
