# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 51a0fec679e9089ba5707a2e6955bd2c67caf379..a65d70af25db2ccf323d34366058e6fdc58448eb
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.cs:116

Violation. Adopt follows SelectedId whenever that entry's link changed, even when the open link still names a diagram in the new catalog, so the page can jump to a different model. Trigger (produced, ordinary live edits): open door in a one-model file, rename it to gate and save, then add a second state machine named door to the same file and save. After the first save the gate entry keeps the id made from door (diagram-catalog-builder.cs:98-104). On the second save the file has two models, so the new door matches that id and gate gets a new id (diagram-catalog-builder.cs:97). Adopt then finds SelectedId on door, sees a different link, applies door's link, and SettleCatalogAsync replaces the URL. Impact: the user viewing gate is moved to door although gate is still in the catalog and its link is still valid. Before this change Adopt matched the gate link and stayed on gate. Found by tracing the code, not reproduced in a running app. Fix: match RouteSubPath first and follow SelectedId only when that match has no DiagramEntry. That condition can replace the comparison of the previous and current links, and previousDiagramEntry can then be deleted. Recurrence: extend the rename browser test, or add a sibling, that adds a second model with the old name after the rename and expects gate to stay selected with its URL unchanged.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.follow-route.cs:12

Opportunity. Two Design regions do not describe the new behavior. diagrams-state.follow-route.cs:12 says Adopt applies the same match to every later catalog, but Adopt now rewrites the link first when the model was renamed. The deep-link paragraph in DiagramsPage.razor:20-28 lists when the page adds or replaces a history entry and omits the replacement after a rename. Trigger (produced): anyone reading either region to learn how a live reload treats the URL. Impact: a Design region is the local intent source, so a later change could remove the rename handling as unintended. Fix: add the rename exception to the follow-route sentence, and one sentence to the page's Design saying that a live reload that renames the open model replaces the entry with its new link. Recurrence: none needed beyond updating the regions with the M1 fix.

## Reviewer notes

Reviewed the product diff (DiagramsPage.razor, diagrams-state.cs, the new browser test) and the code it reaches: DiagramCatalogBuilder.Reread, DiagramRoute, DiagramEntry ids, DiagramWorkspace's live reload, and the Navigate, FollowRoute, RefreshCatalog, ReloadRepository and SelectDiagram actions. The single rename works as the card asks: the id is kept, the link is rebuilt with its element segment, the element is matched against the new drawing, and the page replaces the history entry only when the user has not navigated during the load. A wrong URL still clears the selection because FollowRoute is unchanged and SelectedId is then null. A changed repository still goes back to the base path. A removed model still shows the not-found note. A full Reload after a live rename still finds the diagram through its new link. The defect is M1: the id is trusted ahead of a link that still matches, and the builder can hand that id to a different model. M2 covers Design regions that lag the change. The goal restatement matches the task. The recorded results cover the build, the seven deep-link browser tests and the audit; they do not mention a full test run, and I ran no gates. In the screenshot the heading, sidebar selection, source reference and highlighted Closed element all agree on gate, and the placement and copy are fine.
