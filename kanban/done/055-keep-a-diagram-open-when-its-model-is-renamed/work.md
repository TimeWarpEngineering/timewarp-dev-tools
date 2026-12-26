## Session

- Fix pass 2: Codex, task 055 (2026-12-27)

- Implementation: Codex, task 055 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T20:10:18Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 99ad9e23-18cb-4c6c-9fde-a4a26c46641b, max-turns 80, artifacts verdict.json — 2026-12-26T20:12:28Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T20:18:17Z

## Goal (implementer restatement)

- Keep a diagram open when its model is renamed, even when a second model takes the old name (M1).
- Document the live rename exception and history replacement in both Design regions (M2).

- Keep a diagram open when its model is renamed.
- Depends on 053.
- RR-diagrams-04: Renaming a model while its diagram is open replaces the diagram with a "not found" note.
- Change only what happens when a new catalog arrives.
- A wrong URL that the user opened must still clear the selection.
- In `Adopt`, keep the selection when its id is still in the catalog, and have the page replace the URL with the entry's new link.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

Task 053 is in done. Verified that DiagramCatalogBuilder.Reread retains the id for a single same-kind rename, DiagramRoute.DiagramSlug includes the model name, and Adopt reapplies the old link.

## Results

When a live catalog update renames a model with the same ID, the Diagrams page keeps the diagram open and replaces its history entry with the new link. If another model later takes the old ID, the page keeps the diagram named by the open link. It checks the element against the updated diagram and still clears the selection when the user opens an unknown URL.

### Review

- Round 1, effort 1, roster general: 1 bug open (M1), 1 nit open (M2). Fix pass 2 addressed M1 by matching the link before falling back to the selected id and M2 by documenting live rename behavior in the state and page Design sections. Findings are in `review/round-1/`.
- Round 2, effort 1, roster general: M1 and M2 fixed, no new findings. Final counts: 1 bug fixed, 1 nit fixed, 0 open, 0 wontfix. Disposition: clean. The round is in `review/round-2/`.

### How to validate

- `./bin/dev build` passed with zero warnings and errors after moving the regression test comment into Design (TWA0053).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.browser.cs` passed all seven tests, including the rename, reuse of the old id, Back navigation and invalid links.
- Smoke the Diagrams test host with a copy of sample-repository. From door-parts, select door and click Closed. Rename the machine to gate in door-machine.cs and save. Add a second machine named door in that file and save again.
- Expect gate to stay open with Closed highlighted and the URL ending in door-machine-gate/elements/closed. Back returns to door-parts. Opening an unknown diagram link directly shows the not-found note and no diagram.
- Playwright CLI verified the live rename and unchanged gate URL after adding the new door on the test host. See [the renamed diagram](evidence/diagrams-page.png) and [evidence notes](evidence/readme.md).
- `ganda repo audit --fix` reported 48 passed, zero failures and three warnings.
