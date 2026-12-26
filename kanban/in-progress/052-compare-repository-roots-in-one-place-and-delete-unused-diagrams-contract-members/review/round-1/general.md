# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f11b877e9dd576e0052e4c54a2eef72d60d53ee2..16e176cda138decdef72dae2a0f41f770a6e28b5
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-diagrams/readme.md:56

Opportunity (documentation drift). The provider guide says "A reader declares its `DiagramKind`", but this change removes DiagramKind from IDiagramModelReader and ISolutionDiagramReader. Trigger (produced): a provider author follows the packaged readme, which ships in the NuGet package. Impact: they add a reader property that nothing reads, and are not told that the kind must be set on each ModelReading. Fix: say that each ModelReading names its DiagramKind, keep the constructor example and the slug and Order advice, and note that one reader may return more than one kind. Recurrence: none proposed; this is a single prose line.

### M2 — Severity: suggestion — Status: open

- Location: kanban/in-progress/052-compare-repository-roots-in-one-place-and-delete-unused-diagrams-contract-members/work.md

Opportunity (thin validation record). Results record only diagram-route.match.cs and diagrams-plugin.render.cs. The change also edits TestProjectRule.IsTestPath and the recent-roots comparison in RepositoryExplorer, and the existing files that cover them, tests/timewarp-dev-tools-tests/test-project-rule.classify.cs and tests/timewarp-dev-tools-tests/repository-explorer.recent.cs, are not recorded as run. Trigger (produced): this task's Results section. Impact: the record does not show that the tests-suffix rule and the recent-repository de-duplication still hold after the refactor. Fix: run those two files standalone and add their results under How to validate. No defect is suspected in either place. Recurrence: none proposed.

## Reviewer notes

Reviewed the full product diff against master, the task card, the implementer restatement and the recorded results, plus call sites, Design regions, the packaged readme, and reader implementations in other org repositories.

Correctness: RepositoryRoots.AreEqual keeps the earlier platform case rule, trims trailing separators, treats two nulls as equal and null against a value as different. DiagramTypeLink still guards a missing map or catalog before comparing, so two missing sides do not offer a link. The refresh handler now uses the shared rule in place of a plain ordinal compare, and the version check is unchanged. RepositoryExplorer uses the shared rule for both recent-root checks. TestProjectRule.IsInTestsFolder keeps the previous path logic, and the -tests project-name rule stays only in IsTestPath, as the card requires.

Deletions: no reference to the removed key or the old private comparers remains in the repository, and no code reads DiagramKind through a reader interface. IsWatching and DiagramWorkspace.RepositoryRoot are untouched. Diagrams already referenced Repo Explorer, so there is no new project edge.

Tests: the new cases cover trimming, platform case, null handling and the tests-folder rule. No assertion was weakened.

Conclusion: the code is sound. One readme line drifted from the contract (M1), and the validation record misses two directly relevant test files (M2).
