# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9971f778cbfdc64b5a38ff3927a361aa40c33284..8e7f40314b6e747202167b2168e386aeac77b46c
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-state/wwwroot/tokens.css:15

Opportunity. This change leaves two tokens with no consumer: --twe-purple-active (line 15) and --twe-header (line 26). Trigger (produced): at the merge base their only uses were .theme:hover and .mast in Inspector.razor.css, and this diff deletes both rules. A git grep outside kanban now finds only the two definitions. Impact: the task removes unused tokens but creates two new ones. Fix: delete both lines. Keep --twe-header-ink, which InspectorToolbar.razor.css and TabStrip.razor.css use. Recurrence: a small test or proposed audit check that every --twe-* definition in tokens.css has a var() use in source/.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-dev-tools-state/components/pages/Inspector.razor.css:29

Opportunity. The button:focus-visible rule is dead, left over from the standalone inspector like the rules this change deletes. The card's list did not name it. Trigger (produced): Inspector.razor contains no button element, CSS isolation limits the rule to that component's own markup, and there is no ::deep. The child components that render buttons (ActionLogList, InspectorToolbar, StateDiffView, StateTreeView, TabStrip) each carry their own copy. Impact: none at run time; it is unused CSS in the file being cleaned. Fix: delete lines 29-32. Recurrence: none proposed for a single rule.

## Reviewer notes

Reviewed the whole source and test diff against the card and the goal restatement, which match, so there is no misread to record.

Deletions: a search outside kanban finds no remaining reference to SetNodeExpanded, SelectStoreActionSet, FollowDefaultStore, FoldCurrent, InspectorManifest.Set, SnapshotKind, raiseChanged or InspectorState.Paused. The pause toggle now flips the shared InspectorLog flag, which the toolbar already read, so the stale per-circuit copy is gone. Clear() still raises Changed only when something was dropped. SetAll keeps the replace and cap behavior that Set had. Trim's callers ignored its return value. The Design regions were updated to match.

Tests: store tests moved to SelectStoreOption, with StoreOptionUntagged for the empty store id. Fold tests use FoldStore with an explicit store or StoreSelection.Default, so they still cover default-store choice. Manifest tests keep the replace and cap assertions through SetAll. The new inspector.render.cs checks headers, cell text, titles, aria wiring and the store picker on rendered markup, then drives selection, raw view, tabs, filter, pause and resume. The removed text checks are covered there, and the grid width check remains.

Screenshot: inspector.png shows the /state page with State active in the navigation, seven aligned columns, Increment selected, Resume on the paused toolbar, and count 1 under 'State after action'. Title, placement and copy fit the content. The panel ending partway down the page and the unlabelled row count come from code this change does not touch, so they are not findings.

Record: Results and How to validate cover the changed tests, the build and the audit. No full test-suite run is listed. No gates were run in this review.

Conclusion: correct, with two leftover-CSS deletions open (M1, M2).
