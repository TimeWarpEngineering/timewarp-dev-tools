# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a8c634f38aabae5bee83bd6e349bb16ef513f9e6..b328c1b1c0f9895680d16bfac48cb8f6ec2aa480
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
- Location: source/timewarp-dev-tools-repo-explorer/components/RepoExplorerJumpBox.razor:175

Opportunity. A scope chip click returns focus to the query with all its text selected, so the next letter typed erases the query. ToggleScope sets FocusInputPending, which calls focusInput in repo-explorer-jump.js, and that function always runs input.select(). Trigger (produced): open the jump box, type Get, click the Types chip, then type Todo. The query becomes Todo, not GetTodo. Impact: the card asked for focus to return so the text lands where the user expects, but continued typing discards the query. Selecting everything is right when the box opens, not after a chip. Fix: focus the input without select() after a chip click, for example with a select argument on focusInput that only OpenBox passes as true. Recurrence: in repo-explorer-jump.browser.cs, type after the chip click without the Control+A and assert that the query was extended. The current test presses Control+A first, so it cannot see this.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor:44

Opportunity. The Design regions still describe the old jump and reveal flow. RepoExplorerPage.razor:44-46 says a jump result is a deep link through NavigateToNode that the page follows like any other URL. JumpAsync now dispatches FollowRoute first, raises RevealRequest, and navigates only when the URL differs. RepoExplorerTree.razor:48-51 says the tree scrolls when SelectedNodeKey changes and the tree did not choose it, and omits the new RevealRequest trigger. The page Design also omits the popover focus rule (path box on open, button on close). The repo-explorer-tree.js Design (line 9) omits the modal guard on slash, and the repo-explorer-jump.js Design says focusInput runs only after the render that opened the box. Trigger (produced): anyone reading these regions as intent for the next change. Impact: Design is an intent source in this repo, and it now contradicts the code. Fix: update those sentences, and move the RevealRequest parameter in RepoExplorerTree.razor:75 up beside the other parameters with a one-line comment, since it now sits among private fields. Recurrence: none automatic; this is reviewer judgment.

## Evidence

- repo-explorer-jump-box.png
- repo-explorer-page.png

## Reviewer summary

Round 1 review of task 062 at b328c1b. All four card items (RR-explorer-ui-03, 04, 07 and 13) are fixed at the places the card names, and the goal restatement matches the card, so there is no misread to record. I found no bugs, but two suggestions are open.

M1: clicking a scope chip now returns focus to the query but also selects all its text, so the next letter typed erases the query. M2: the Design regions still describe the old jump and reveal flow.

I read the diff, the state actions, both scripts, the changed tests and both screenshots. I also decompiled TimeWarp.State to check when it re-renders, because I suspected the popover could focus an element that was not on the page yet. On the circuit the state change and the render run together, so I raised no finding.

I ran no build, tests or audit. The implementer recorded a clean build, both browser test files passing 2/2, and an audit with no failures. The branch is 2 commits behind master and git merge-tree reports no conflicts. I added a round 1 line to Results in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2
