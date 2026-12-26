# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f4934116a5a3adfa36ead02da53d94bcf218a1ff..2c8ad72f9879b69d1b9a7b9cb7d0f4718131767a
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/features/explorer/repo-explorer-state.cs:136

Violation. Clicking the tree row that is already selected redraws the detail pane, which undoes the skip added by task 063. Trigger (produced): open a slice or project, then click its row to fold it. SelectTreeNode always creates a new NodeRouteMatch with a null SubPath. RepoExplorerDetail.PaneInputs compares that class by reference, so the inputs always look changed. Check run: a probe in repo-explorer-related-links.render.cs, in scratch copies, to count detail renders for that click. HEAD gave 2 extra renders and merge base f493411 gave 0. Impact: folding a selected project redraws its full, unvirtualized type table. From reading the code, a click on a new node also draws twice, once for the click and once when FollowRoute replaces the instance. The click also erases the applied SubPath although the URL did not change, so the next parameter set runs FollowRoute again and can reopen ancestors the user folded. Fix: in SelectTreeNode keep the current match when its Key already equals the clicked key, and compare the pane by value in PaneInputs (case plus key, message or label) instead of by instance. Recurrence: add a render-count test for folding the selected slice, beside FilteringTree_Should_SkipRedrawingSlicePaneWithRelatedLinks.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/features/explorer/repo-explorer-state.cs:176

Violation. A map reload briefly shows the wrong pane. Adopt sets CurrentNodeRouteMatch to null, and RepoExplorerDetail.razor:122 draws null as the overview until FollowRoute lands. Before this change only RouteSubPath was cleared, so the node, label or matrix stayed on screen. Trigger (produced): another tab reloads the same repository while this page shows a type or the matrix. The Reload button goes through the same Adopt. Check run: the same scratch probe, recording the pane at each markup update during RepositoryExplorer.ReloadAsync. HEAD gave type > overview > type and matrix > overview > matrix. Merge base f493411 stayed on type and on matrix throughout. Impact: the overview flashes, the matrix component is destroyed and rebuilt, and the pane's scroll position can be lost. Fix: when the repository root is unchanged, resolve the current pane against the new map inside Adopt, and still let the page follow the URL again. Do not treat null as the overview once a map has been followed. Recurrence: a render test that reloads on a type and on the matrix and asserts the overview pane never appears.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerDetail.razor:4

Opportunity. The rationale for the panes was deleted instead of moved. RepoExplorerDetail lost its Purpose and Design notes, and RepoExplorerLabel, RepoExplorerNode, RepoExplorerOverview, RepoExplorerRoute and RepoExplorerUnknown have no Purpose. The other components in this folder have one, and tw-agent-context-regions asks for Purpose on every new file. Trigger (produced): the next person editing a pane. Impact: decisions that the code does not state are gone, such as related links being shown but never requested by the pane, View source being raised to the page, and Routes and area breadcrumbs being plain text because they have no pane. Fix: add a one-line Purpose to each new component and to RepoExplorerDetail, and move the still-true design reasons to the component that now owns them, without task numbers. Recurrence: the Purpose analyzer (TWA0004) covers this where a repo enables it.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerDetail.razor.css:36

Opportunity. Nearly every rule in RepoExplorerDetail.razor.css was changed to .detail ::deep, so the file now styles all of its child components. tw-blazor-css-strategy puts each component's CSS in its own .razor.css and keeps ::deep targeted. Trigger (produced): a style edit to one pane. Impact: the header, breadcrumb and selection rules lost isolation although RepoExplorerDetail authors that markup itself, and rules for one pane, such as the .chain block at line 275, live in another component's file. Fix: return .pane-header, .breadcrumbs and .selection to plain isolated selectors. Move the chain rules to RepoExplorerRoute.razor.css, and the declaration, generated-source and related rules to RepoExplorerNode.razor.css. Keep ::deep only for classes several panes share, such as .pane, .facts, .grid, .muted and .mono. Move the .chain container query with its rules; .detail stays the size container. Recurrence: none needed beyond the skill.

### M5 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/features/explorer/repo-explorer-state.fold-node.cs:8

Opportunity. The Design note now says a fold only moves the tree, like FoldNode, inside FoldNode itself. It came from replacing the name ToggleArea. Purpose and Design also still describe FoldNode as keyboard only, but an area row click now dispatches it too (RepoExplorerTree.razor, ActivateAsync). Trigger (produced): reading the file. Impact: the note is circular and leaves out a caller. Fix: say that FoldNode serves the Left and Right keys and a click on a route area row, and that it never selects or changes the URL. Recurrence: none.

## Evidence

- repo-explorer-page.png
- repo-explorer-jump-box.png
- repo-explorer-label.png
- repo-explorer-matrix.png
- repo-explorer-node.png
- repo-explorer-route.png
- repo-explorer-unknown.png

## Reviewer summary

I reviewed 2c8ad72 against the task, the goal restatement and the recorded results. The refactor does what the card asks. NodeRoute.Match returns six closed cases, the state stores one value, and each case has its own component. ToggleArea and Flip are gone, and there is one path check, one link helper and one Bool helper. The restatement matches the task, so there is no misread to record.

A fix pass is needed: 5 findings are open (2 bugs, 2 suggestions, 1 nit).
- M1: clicking the tree row that is already selected now redraws the whole detail pane. This undoes part of task 063.
- M2: when the map reloads, the page briefly shows the repository overview before the node or matrix comes back.
- M3: the new components have no Purpose comment, and the detail pane's Purpose and Design notes were deleted.
- M4: all of the detail pane's CSS was switched to ::deep, including rules that belong to one component.
- M5: a comment in fold-node.cs now compares FoldNode to itself.

I confirmed M1 and M2 with one targeted check: a probe added to repo-explorer-related-links.render.cs, run in scratch copies of HEAD and of merge base f493411. The first attempt did not compile because of analyzer rules in my probe; the second ran, and all 12 tests, including the probe, passed on both copies. I did not run the full build, the full test suite, the audit or the hooks. I viewed all seven screenshots and found no title, placement or copy problems.

Follow-ups:
- The scratch folder /tmp/review065-VNF3 is still there. The command that included its removal was denied, so it can be deleted by hand.
- Master has since changed RepoExplorerPage.razor and load-repository.cs (task 064). I read that diff and saw no overlap with this change, but I did not test the merge.
- I added one review line to Session in work.md.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
