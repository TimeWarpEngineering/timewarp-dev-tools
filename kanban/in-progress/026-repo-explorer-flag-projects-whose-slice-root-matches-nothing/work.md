# Task 026 — work

## Goal (implementer restatement)

Many projects have a slice root (`TimeWarpSliceRoot`, or the default `{RootNamespace}.Features`)
that no namespace in the project sits at or under. Today they read as "Outside slices" with no
comment, so the map looks like the repository has few slices when the real fault is a missing
`TimeWarpSliceRoot`. This task reports the miss as a fact of the map.

Acceptance, in my words:

- `ProjectMap` carries `SliceRootMatched`: true only when at least one type's namespace is the slice
  root or sits under it (a non-Outside slice). A project with no types, or one whose compilation did
  not load, is not matched: the builder never assumes a match.
- The overview's project row and the tree's project row show a flag only on unmatched projects, with
  a hint that names the slice root it looked for and says "set `TimeWarpSliceRoot`".
- The overview states "N of M projects" outside slices.
- The "Outside slices" slice grouping and tiers are unchanged.
- A fixture test shows a matched project unflagged and an unmatched one flagged.
- `## Results` records the counts for this repository and `timewarp-architecture`.
- Screenshot evidence of a flagged project in light and dark themes.
- `./bin/dev build` green; the affected runfiles pass. No version bump, no release.

## Results

The Repo Explorer now records, per project, whether its slice root matched any namespace
(`ProjectMap.SliceRootMatched`), and flags the projects where it did not. The builder sets the
fact from the slices `SliceRule` already produced: true only when some type sits at or under the
slice root; a project with no types or no compilation is not matched. `RepositoryMap` gains
`UnmatchedSliceRootProjectCount`. The overview gets an "Unmatched slice roots: N of M projects" fact,
and each flagged project gets a dashed "unmatched root" mark on its overview row and tree row, with
the hint "Slice root X matches no namespace in this project; set TimeWarpSliceRoot." (title on the
marks, inline under the slice root in the overview, and as a "Slice root match" fact in the project
pane). The "Outside slices" grouping and the slice rule are unchanged; `glossary.md` separates that
group from an unmatched slice root. No version bump, no release.

Counts (measured with `SolutionRepositoryLoader` + `RepositoryMapBuilder` on 2026-12-16):

- `timewarp-dev-tools` (this repository): **6 of 10** projects outside slices — abstractions,
  host, hosting, diagrams-test-host, diagrams-test-providers, timewarp-dev-tools-tests.
- `timewarp-architecture` (master): **43 of 55** projects outside slices; the 12 matched are the
  api/grpc/web application, contracts, domain, ids, infrastructure, server and spa projects, all
  with slice root `TimeWarp.Architecture.Features`. The design doc's 43-of-55 figure holds.

Evidence: [evidence/repo-explorer-light.png](evidence/repo-explorer-light.png),
[evidence/repo-explorer-dark.png](evidence/repo-explorer-dark.png),
[evidence/repo-explorer-project-pane.png](evidence/repo-explorer-project-pane.png) (lines in
[evidence/readme.md](evidence/readme.md)).

Gates:

- `./bin/dev build` — passed, 0 warnings, 0 errors (final tree).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs` — 9/9 passed (two new: builder flag on the in-memory fixture incl. a no-types project, and the flag/hint in the overview, tree and project pane).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs` — 14/14 passed (covers the overview on the sample fixture, both projects matched).
- `dotnet run --file tests/timewarp-dev-tools-tests/node-route.match.cs` — passed (constructor gained the flag).
- `dotnet run --file tests/timewarp-dev-tools-tests/test-project-rule.classify.cs` — passed (constructor gained the flag).
- `./bin/dev test <files>` — not used: the dev CLI's `test` has no files parameter.
- Fix pass 1 (review round 1 M1): `./bin/dev build` — passed, 0 warnings, 0 errors (final tree).
- Fix pass 1: `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs` — 9/9 passed (asserts the renamed mark, the "Unmatched slice roots" overview label and the "Slice root match" pane label).
- `./bin/dev deps check` — not run: no package reference changed.

### Review

Round 1, effort 2, roster general. Counts at the end of that round: suggestion 1 open (M1), nit 1 wontfix (M2), bugs 0. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.

Round 2, effort 2, roster general, reviewed the fix delta (`0ddfb49`) and `evidence/repo-explorer-light.png`. Gates were not re-run; the fix-pass record above covers the build and `repo-explorer-tree.render.cs`. Final counts: suggestion 1 fixed (M1), nit 1 wontfix (M2), bugs 0, open 0. Disposition: `accepted-exceptions` (M2 stays wontfix because the overview sentence is already one line and the mid-identifier wrap is the pre-existing `.grid td` rule). Paths: `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

Smoke:

1. `./bin/dev run` (maps this repository), open `/repo-explorer` at 1280 x 800, light theme, then
   switch the OS/browser to dark.
2. Read the overview facts and the Projects table; look at the sidebar tree; untick Hide tests.
3. Click `timewarp-dev-tools-abstractions` in the tree, then `timewarp-dev-tools-diagrams`.
4. Optional: `./bin/dev run ../timewarp-architecture` and read the overview.

Expect: "Unmatched slice roots 6 of 10 projects (slice root matches no namespace; set TimeWarpSliceRoot)".
abstractions, host and hosting (and, with tests shown, the three test projects) carry a dashed
"unmatched root" mark in the tree and the table; hovering it shows "Slice root … matches no namespace in
this project; set TimeWarpSliceRoot.". The table shows "matches no namespace; set TimeWarpSliceRoot"
under those slice roots only. The abstractions pane has a "Slice root match" fact with the hint and still lists
its types under "Outside slices"; the diagrams pane has no hint and no mark. For
timewarp-architecture the overview reads 43 of 55.

## Review

- Round 1: Blocked — open M1
- Fix pass 1: M1 fixed. The mark reads "unmatched root", the pane fact "Slice root match", the
  overview fact "Unmatched slice roots" (`RepositoryMap.UnmatchedSliceRootProjectCount`, data-qa
  `repo-explorer-overview-unmatched-slice-roots`). The hint sentences are unchanged. `glossary.md`
  gains rows for Outside slices (the group) and unmatched slice root (the project fact). M2 stays
  wontfix as the review oracle disposed it.
- Round 2: Done
## Notes

- Port 5290 was held by another session's host; the evidence host ran this branch's Release build on
  port 5391 (`dotnet run -c Release --no-build --project source/timewarp-dev-tools-host --no-launch-profile -- --urls http://localhost:5391`, `RepoExplorer__RepositoryRoot` set). The other host was left running.
- "Matched" is read as at least one type at or under the slice root (any slice that is not Outside),
  so a project with no types is flagged too: its slice root matches nothing, and the task says the
  builder does not invent a match.

## Learnings

Checked `## Goal (implementer restatement)` against `task.md`. No misread. The restatement's `ProjectMap.SliceRootMatched` is the per-project flag the task places on the map: true only when a type sits at or under the slice root, false when the project has no types or no compilation, with the Outside slices grouping left in place and the overview count stated out of the total.

Round 2 checked the same restatement against `task.md` again. Still no misread. The review rename of the overview label to "Unmatched slice roots" keeps the required count out of the total and leaves the Outside slices grouping in place.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 78f2666c-7470-485f-b692-1d1a502ff616, max-turns 500, Done — 2026-12-16T16:47:17Z
- Review oracle: general, grok, session 01a27fc0-be8a-75a3-a975-8368fb7f71e2, effort 2, roster general, round 1, turn cap 120 — 2026-12-16
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27fc0-be8a-75a3-a975-8368fb7f71e2, max-turns 120, artifacts general.md, merged.md — 2026-12-16T16:57:05Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7eedc887-9f08-4915-857f-8847ae016344, max-turns 500, Done — 2026-12-16T17:00:25Z
- Review oracle: review round 2 by reviewer-grok (grok, vendor xai, model grok-4.7), effort 2, roster general, turn cap 120, artifacts round-2/general.md, round-2/merged.md, disposition.md — 2026-12-17
