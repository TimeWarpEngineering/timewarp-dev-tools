# Round 1 — merged findings
**Date:** 2026-12-14
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No issues were raised.

## Evidence

Viewed `evidence/diagrams.png` (described in `evidence/readme.md` as the Diagrams test host with the fake providers, repository `tests/fixtures/diagrams/sample-repository`, route `/diagrams`).

The page title is Diagrams, and the content is a diagram browser for that sample repository. The shell nav shows Repo explorer, Diagrams (selected), and About. That chrome belongs on this test host, which registers Diagrams. It is not the standalone host. The standalone host no longer adds Diagrams, and `standalone-host.browser.cs` asserts the Diagrams nav link is absent there.

Placement: the sidebar is on the left of the content and the viewport is on the right. The toolbar (zoom, Fit, 100%, Copy SVG, Download .svg, Download .png, Copy Mermaid) sits above the drawing. The repository path is under the Diagrams heading and again in the Repository field. The long path wraps. The layout is usable.

Copy and content match the claim. The status line reads `sample-repository.slnx: 3 diagrams, read in 1,497 ms.` The list says `3 of 3` with Hide test models checked. The three entries are `sample-repository.slnx`, `source/door-model/door-machine.cs`, and `source/door-model/door-class-model.cs`, none of them under a tests folder, so the checked filter still shows all three. The groups are Observed Package Diagram, State Machines, and Class Models, in that order, which is `DiagramKind.Order` 0, 10, then 20. Door is selected. The heading and the reference read `door` and `source/door-model/door-machine.cs:14 — door`, which is the fixture's `Machine.Named` line.

The viewport draws the door machine as the fake provider's SVG: three state boxes (Locked, then Opened, then Closed) and four transition lines (UnlockDoor, CloseDoor, LockDoor, OpenDoor). That order follows the fake walking the fluent chain from the outside, so it is the reverse of the fixture's `State()` order. Every state and every `GoTo` is on the page. The platform is showing the provider's drawing. The zoom label reads 200% because Fit scales a small SVG up to a cap of 2. The empty-state sentence is absent, which is right for a repository that has models.

## Duplicates / conflicts

- Single reviewer. Nothing to collapse.
