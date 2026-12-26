## Session

- Implementer, task 050, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T18:30:31Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 94e7ee6f-5209-4198-b555-833a4e0bfdb3, max-turns 80, artifacts verdict.json — 2026-12-26T18:32:11Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T18:33:56Z

## Goal (implementer restatement)

- List the right types and projects in the map, and give each one a link that opens it.
- RR-explorer-core-01 — Skip ExtensionBlockDeclarationSyntax in DeclarationsAsync.
- RR-explorer-core-02 — Give a later handwritten type its own slug too, for example `{slug}-2`. The first type keeps its link.
- RR-explorer-core-04 — Use the project file's name without its extension when the project has a file path. The framework leaves the name and URL.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

Round 1 M1 — Updated the Deep links section to explain which handwritten type keeps the original link and how later links are numbered.

Confirmed the declaration filter included extension blocks, the route allocator let handwritten duplicates reuse the first slug, and both scan returns used Roslyn's target-specific name. Kept anchors separate because existing generated links use a different suffix.

## Results

Repo Explorer now lists the containing type once without listing its extension blocks. The first handwritten type keeps its URL and later namesakes get numbered links that open their own declarations. Multi-targeted projects use the project filename without its extension for the display name and URL, so links containing a framework change.

### Review disposition

- Outcome: clean. Two rounds, effort 1, roster general.
- Final counts: 1 suggestion fixed (M1, readme Deep links), 0 open, 0 wontfix.
- Trail: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.

### How to validate

- Smoke — Build the in-memory map for two targets of app-a and one of app-b, then follow each project and Clock link.
- Expect — Two projects and two types. The links `projects/app-a` and `projects/app-b` open the corresponding projects. The links `types/app-shared-clock` and `types/app-shared-clock-2` open their respective Clock declarations.
- `./bin/dev build` passed with zero warnings and errors on implementation and the M1 fix pass.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-map-builder.links.cs` passed 1/1 on implementation and the M1 fix pass.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-generated.render.cs` passed 13/13.
- `ganda repo audit --fix` passed on retry after GitHub rate-limited the visibility lookup. 47 passed, 0 failed, 4 warnings. The M1 fix pass had 48 passed, 0 failed and 3 warnings.
