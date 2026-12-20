# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6c0b537555e7f110487a4b38bb0fbd3f6215b89a..b7aaec29c57b93c214efa3a9798ea0d43d77aab2
- Round: 1
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/diagrams-related-link-contributor.cs:54

Violation, produced. DiagramWorkspace converts repository loading exceptions and loader failures into DiagramCatalogResult.FromMessage. The contributor returns an empty list whenever the catalog is null, so a failed load for the repository on screen silently removes the Diagrams group. Distinguish a same-repository load failure from an unconfigured or unrelated repository and propagate the failure through the existing contributor failure handling. Add a render test that makes the catalog loader fail and checks for the note alongside the intact pane.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/features/explorer/repo-explorer-state.load-related-links.cs:99

Violation, produced. GetLinksAsync runs inline before WaitAsync starts. With a warm catalog and repository map, the real Diagrams contributor performs its catalog traversal and type resolution synchronously, including repeated repository scans. If that work exceeds the timeout, the renderer remains occupied and a completed task can still return success. Other contributors also wait for that synchronous work to finish before starting. Run contributor invocation off the renderer and apply the timeout to the entire invocation. Add a regression test using a contributor that blocks before returning its task and verify that the pane remains responsive and the timeout note appears.

## Evidence

- evidence/repo-explorer-types-door-parts-lock.png

## Reviewer summary

Reviewed task 029 against the original requirements and implementer restatement, inspected the screenshot, and checked the recorded build, audit, and targeted test results. Two open bugs require a fix pass. Catalog failures disappear as empty results, and synchronous contributor work can bypass the timeout. The full runfile suite remains for CI. Recorded the review disposition in work.md.

## Reviewer detail

fix pass needed for open findings M1, M2
