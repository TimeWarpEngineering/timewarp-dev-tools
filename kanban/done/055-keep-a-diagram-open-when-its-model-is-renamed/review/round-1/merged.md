# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 51a0fec679e9089ba5707a2e6955bd2c67caf379..a65d70af25db2ccf323d34366058e6fdc58448eb
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.cs:116

Violation. Adopt follows SelectedId whenever that entry's link changed, even when the open link still names a diagram in the new catalog, so the page can jump to a different model. Trigger (produced, ordinary live edits): open door in a one-model file, rename it to gate and save, then add a second state machine named door to the same file and save. After the first save the gate entry keeps the id made from door (diagram-catalog-builder.cs:98-104). On the second save the file has two models, so the new door matches that id and gate gets a new id (diagram-catalog-builder.cs:97). Adopt then finds SelectedId on door, sees a different link, applies door's link, and SettleCatalogAsync replaces the URL. Impact: the user viewing gate is moved to door although gate is still in the catalog and its link is still valid. Before this change Adopt matched the gate link and stayed on gate. Found by tracing the code, not reproduced in a running app. Fix: match RouteSubPath first and follow SelectedId only when that match has no DiagramEntry. That condition can replace the comparison of the previous and current links, and previousDiagramEntry can then be deleted. Recurrence: extend the rename browser test, or add a sibling, that adds a second model with the old name after the rename and expects gate to stay selected with its URL unchanged.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.follow-route.cs:12

Opportunity. Two Design regions do not describe the new behavior. diagrams-state.follow-route.cs:12 says Adopt applies the same match to every later catalog, but Adopt now rewrites the link first when the model was renamed. The deep-link paragraph in DiagramsPage.razor:20-28 lists when the page adds or replaces a history entry and omits the replacement after a rename. Trigger (produced): anyone reading either region to learn how a live reload treats the URL. Impact: a Design region is the local intent source, so a later change could remove the rename handling as unintended. Fix: add the rename exception to the follow-route sentence, and one sentence to the page's Design saying that a live reload that renames the open model replaces the entry with its new link. Recurrence: none needed beyond updating the regions with the M1 fix.

## Evidence

- evidence/diagrams-page.png

## Reviewer summary

Round 1 review of the rename fix. The main case is correct by reading: when a live edit renames the file's only model, Adopt follows the kept id, the element is matched again, and the page replaces the history entry. A wrong URL still clears the selection. The implementer's restatement matches the task, so there is no misread to record.

One bug is open (M1). Adopt follows the id even when the open link still names a diagram. After door is renamed to gate, adding a new model named door to the same file gives the old id to the new door. The page then moves from gate to door and rewrites the URL, although gate is still in the catalog. Before this change the page stayed on gate. One nit is open (M2): two Design regions do not describe the new behavior.

I found M1 by tracing the code and did not reproduce it in a running app. I ran no build, tests or audit. The recorded results cover the build, the seven deep-link browser tests and the audit, and they do not mention a full test run. I opened the screenshot and the page reads correctly. I added a short review note to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2
