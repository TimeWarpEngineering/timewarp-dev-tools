## Session

- Implementation under ganda task work, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T22:03:47Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8c92fa43-e014-4938-8532-78ac99388ea0, max-turns 80, artifacts verdict.json — 2026-12-26T22:05:04Z

## Goal (implementer restatement)

- Measure the map scan, and run it in parallel if that saves enough time.
- RR-explorer-core-06: Projects are compiled and scanned one at a time.
- If the measured gain is small, close the task without a code change.
- Scan projects in parallel with a limit, and keep the results in project order.
- Each scan would return its own generated sources instead of writing to the shared dictionary.
- Anchors and slugs are already assigned after the loop.
- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Measurement

Tasks 050 and 051 are done. The claimed builder still awaited one scan per project and passed the same writable source dictionary to every scan. Anchor, slug and handler selection already followed the loop.

A temporary runfile compared the original builder (copied as SerialMapBuilder) with the bounded implementation in one process on this checkout using .NET SDK 11.0.101. Both saw the same solution including that temporary class. After restoring timewarp-dev-tools.slnx, each trial opened a fresh SolutionRepositoryLoader load. Stopwatch covered only BuildAsync with no progress sink, including compilation and map assembly. Loading, serialization and disposal were outside the timer. The temporary files were removed before the build gate.

- Warm-up in milliseconds, excluded from medians, was S 13342 and P 5278.
- Measured pairs in execution order, in milliseconds, were S 2556 / P 1398, P 1242 / S 2474, S 1520 / P 1240, P 1189 / S 1846, P 1697 / S 1744.
- S was serial. P used four workers on a 24-CPU host. All five pairs improved despite variable host load. The median saving of 604 ms (32.7%) justifies the change for this solution. This measures the mapping stage alone. Smaller solutions may benefit less.
- Serialized projects, diagnostics and generated source entries sorted by key matched the first result in every trial. Each map had 11 projects, 738 types, 181 generated sources and no diagnostics.

## Results

Repository Explorer now scans up to four projects concurrently, limited by processor count. The median time to build the map of this solution fell from 1,846 ms to 1,242 ms. Each scan owns its generated sources and writes to its project slot. Merging in project order preserves diagnostics and link assignment while serialized progress reports count completed projects.

### How to validate

- Smoke — Open the restored timewarp-dev-tools.slnx repository in Repository Explorer and reload it. Follow a generated declaration and links to namesake types.
- Expect — Mapping advances from zero to the project count. Projects stay in path order, links select the same declarations after reload and generated source text opens for the selected project.
- `./bin/dev build` passed with zero warnings and errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-generated.render.cs` passed 13/13.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs` passed 9/9.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-explorer.progress.cs` passed 3/3.
- `dotnet run --file tests/timewarp-dev-tools-tests/repository-map-builder.links.cs` passed 1/1.
- `ganda repo audit --fix` passed 48 checks with zero failures and three warnings (build code style, pull request OIDC scope and one unmatched path).

### Review disposition

- Outcome: clean, after 1 round at effort 1 (general reviewer, claude-opus-5-6).
- Findings: 0 bugs, 0 suggestions, 0 nits. None open, fixed or wontfix.
- Reviewed commit f6304a001c0e8673e35ec1476161f7c06ad60ea8 by reading the code and the recorded results. The reviewer ran no build, tests or audit.
- Files: `review/review-framework.md` and `review/round-1/`.

## Review

- Round 1: Done
