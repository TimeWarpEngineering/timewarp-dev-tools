# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a8c634f38aabae5bee83bd6e349bb16ef513f9e6..b328c1b1c0f9895680d16bfac48cb8f6ec2aa480
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerJumpBox.razor:175

Opportunity. A scope chip click returns focus to the query with all its text selected, so the next letter typed erases the query. ToggleScope sets FocusInputPending, which calls focusInput in repo-explorer-jump.js, and that function always runs input.select(). Trigger (produced): open the jump box, type Get, click the Types chip, then type Todo. The query becomes Todo, not GetTodo. Impact: the card asked for focus to return so the text lands where the user expects, but continued typing discards the query. Selecting everything is right when the box opens, not after a chip. Fix: focus the input without select() after a chip click, for example with a select argument on focusInput that only OpenBox passes as true. Recurrence: in repo-explorer-jump.browser.cs, type after the chip click without the Control+A and assert that the query was extended. The current test presses Control+A first, so it cannot see this.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor:44

Opportunity. The Design regions still describe the old jump and reveal flow. RepoExplorerPage.razor:44-46 says a jump result is a deep link through NavigateToNode that the page follows like any other URL. JumpAsync now dispatches FollowRoute first, raises RevealRequest, and navigates only when the URL differs. RepoExplorerTree.razor:48-51 says the tree scrolls when SelectedNodeKey changes and the tree did not choose it, and omits the new RevealRequest trigger. The page Design also omits the popover focus rule (path box on open, button on close). The repo-explorer-tree.js Design (line 9) omits the modal guard on slash, and the repo-explorer-jump.js Design says focusInput runs only after the render that opened the box. Trigger (produced): anyone reading these regions as intent for the next change. Impact: Design is an intent source in this repo, and it now contradicts the code. Fix: update those sentences, and move the RevealRequest parameter in RepoExplorerTree.razor:75 up beside the other parameters with a one-line comment, since it now sits among private fields. Recurrence: none automatic; this is reviewer judgment.

## Reviewer notes

Checked the diff against the card, the goal restatement, the state actions it calls, both scripts and the changed tests.

RR-explorer-ui-03: a key that neither moves nor folds no longer touches the pending focus fields. The large-tree test sends End and two Arrow Downs in one burst, which exercises the reported case.

RR-explorer-ui-04: a jump always dispatches FollowRoute, which reopens the ancestors, then raises RevealRequest so the tree scrolls an unchanged selection. It navigates only when the URL differs. The test folds the parent, jumps again, checks the reveal, and shows with Back that no history entry was added.

RR-explorer-ui-07: slash is ignored while an aria-modal element is on the page, and the test presses it on a scope chip. Chip clicks return focus to the query but select its text (M1).

RR-explorer-ui-13: the path box takes focus on open and the button on close, including after a load closes the popover. The code uses Blazor FocusAsync, not the jump box helpers the card suggested, with the same result. I suspected a focus call on an element not yet rendered. Decompiled TimeWarp.State re-renders in the same circuit turn as the state change, so I raised no finding.

The Design regions were not updated for the new flow (M2).

Recorded gates cover the change: a clean build, both edited browser test files, and the audit. I ran no gates.

Screenshots: the Repo explorer page title matches its content, the popover sits under its button with the path box visibly focused, and the selected type is highlighted in the open tree. The jump box shows a focused query, one exact match, its facts and clear key hints. No page or copy problem found.
