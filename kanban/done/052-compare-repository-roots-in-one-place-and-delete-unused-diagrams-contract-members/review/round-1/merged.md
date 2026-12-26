# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f11b877e9dd576e0052e4c54a2eef72d60d53ee2..16e176cda138decdef72dae2a0f41f770a6e28b5
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/readme.md:56

Opportunity (documentation drift). The provider guide says "A reader declares its `DiagramKind`", but this change removes DiagramKind from IDiagramModelReader and ISolutionDiagramReader. Trigger (produced): a provider author follows the packaged readme, which ships in the NuGet package. Impact: they add a reader property that nothing reads, and are not told that the kind must be set on each ModelReading. Fix: say that each ModelReading names its DiagramKind, keep the constructor example and the slug and Order advice, and note that one reader may return more than one kind. Recurrence: none proposed; this is a single prose line.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/052-compare-repository-roots-in-one-place-and-delete-unused-diagrams-contract-members/work.md

Opportunity (thin validation record). Results record only diagram-route.match.cs and diagrams-plugin.render.cs. The change also edits TestProjectRule.IsTestPath and the recent-roots comparison in RepositoryExplorer, and the existing files that cover them, tests/timewarp-dev-tools-tests/test-project-rule.classify.cs and tests/timewarp-dev-tools-tests/repository-explorer.recent.cs, are not recorded as run. Trigger (produced): this task's Results section. Impact: the record does not show that the tests-suffix rule and the recent-repository de-duplication still hold after the refactor. Fix: run those two files standalone and add their results under How to validate. No defect is suspected in either place. Recurrence: none proposed.

## Reviewer summary

I reviewed task 052 at 16e176c against master and found no bugs, but two suggestions are open, so it needs a short fix pass. The code does what the card asks. RepositoryRoots.AreEqual is the one comparer at all four named sites and handles trailing separators and null. Both DiagramKind interface members are gone, the duplicate configuration key is gone, and only the tests-folder check is shared. The implementer's restatement matches the task, so there is no misread to record.

M1: the packaged Diagrams readme still tells provider authors that a reader declares its DiagramKind, which this change removed from the contract. M2: the recorded test runs leave out the two existing test files that directly cover the changed TestProjectRule and RepositoryExplorer code.

I ran no build, tests or audit; I relied on the recorded results (build clean, 16 of 16 and 13 of 13 tests passed, audit with no failures). I added the review disposition to work.md and left it unstaged.

Not a finding: repo-explorer-state.cs:164 and RepoExplorerPage.razor:336 still compare roots ordinally. The card does not name them and the implementer noted them. The DiagramKind properties on readers in the Ramani, Muundo, timewarp-dev-tools-app and timewarp-architecture repositories are public members, so they should still compile, but the interface no longer needs them.

## Reviewer detail

fix pass needed for open findings M1, M2
