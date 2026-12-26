# Move the remaining copied test setup into the shared test project, and check dependency rules in one test

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 038

## Checklist

- [ ] **RR-tests-03:** About 2,400 lines of test setup are copies, and fixes in one copy do not reach the others.
- [ ] **RR-tests-05:** Dependency rules are checked in five partial tests, and three intended rules have no complete check.
- [ ] **RR-tests-06:** Four small test leftovers can be corrected or deleted.

## What to do

Write the dependency rules as a small table in the test. Ramani's `PackageConformance` would add a domain package, which rule
  I4 in `architecture.md` forbids.

## Findings

### RR-tests-03

- **Where:** counted by method or class body in the 56 test files (15,232 lines):

  | Repeated part | Copies | Lines |
  |---------------|--------|-------|
  | Browser host start, stop, readiness wait, and free port | 10 files | 1,143 |
  | `RoutedPage`, the router stand-in | 7 | 520 |
  | bUnit `NewContext` | 17 methods in 16 files | 393 |
  | `RepoRoot` | 16 | 160 |
  | `FolderRepositoryLoader` and `FileRepositoryLoader` | 6 | 142 |
  | `AddProject` for in-memory repositories | 6 | 79 |

  The copies are close, not identical: fixtures, ports, and environment values differ. The in-process test server is also
  set up separately in several State and ingest files.
- **Fix:** add one non-packable test support project, next to the diagram test providers. It holds a browser host fixture
  with the host project, fixture folder, and environment as parameters, plus `RoutedPage`, one bUnit context factory, the
  repository loaders, and the repository root lookup. Keep each file runnable on its own. Make the shared wait asynchronous.

### RR-tests-05

- **Where:** `dev-tools-contract.references.cs:33-52`; `repo-explorer.references.cs:55-82`; `state-plugin.render.cs:87-95`;
  `diagrams-plugin.render.cs:169-178`; `repo-explorer-plugin.render.cs:240-248`
- **Fix:** write one test over the observed project and package edges, with one table of allowed directions for I1, I2, I4,
  I6, and I8 and the host's allowed plugins. Use Ramani's `PackageConformance.Check` if it can be referenced from the test
  project alone, because I4 forbids domain packages here; otherwise a small table is enough. Then delete the three text
  tests and the second graph reader. Keep the two compiled-assembly checks, which see types and not only packages.

### RR-tests-06

- **Where:** - `store-badge.label.cs:43-52`: `OneStore_Should_KeepAStableHue` compares `Hue(id)` with itself in one process. A hash
    seeded per process would pass, although the source promises a stable one. Compare with a fixed number.
  - `diagram-catalog.reread.cs:186`: the first `Replace` swaps `"door"` for `"door"`. Delete it.
  - `diagrams-host.browser.cs:218`: a fixed 100 ms pause comes before the check that the mouse wheel zoomed. Poll the
    scale instead. No failure was seen in the logs read.
  - `tests/.gitkeep`: the folder has 153 other files. Delete it.
- **Fix:** as listed.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T32 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
