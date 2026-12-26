# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b02d6ea9d1c3f88ea96e960da3b483492d832ec0..a1e308c1d5e198b153fd44465e82a5c045834d15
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
- Location: source/timewarp-dev-tools-state/inspector-log.cs:132

Opportunity (deletion). InspectorView.DiffFor now reads ActionLogEntry.PreviousFoldedState, so TryGetPreviousSnapshot has no caller in source/. Only inspector-log.entries.cs calls it (lines 81, 84, 86, 175, 294), and no other org repo's master checkout references it. The change also added a branch (lines 144-147) that searches the visible rows when the asked state differs from the row's own state, plus a test for it at lines 84-85. Trigger (produced by a full log, but reachable only from tests today): ask about another state whose only snapshot row was trimmed. The method returns false, which is the RR-state-05 defect again. Impact: a public method with two different answers for trimmed history, kept only for tests. Task 043 removed test-only log members for the same reason, and this card says the diff needs no search. Fix: delete TryGetPreviousSnapshot and the Design line 'A caller can ask about another state at this sequence. Only the row's own diff is cached.' Make ActionLogEntry.PreviousFoldedState public, because the tests have no InternalsVisibleTo, and assert on that property from Snapshot(). Drop the OtherState assertion. Recurrence: with one stored value per row there is no second lookup to disagree with it.

### M2 — Severity: suggestion — Status: open

- Axis: general

Opportunity. The '### How to validate' record in work.md does not cover the whole change. It lists only inspector-log.entries.cs (14) and inspector-view.create.cs (3). The change also rewrites the pause buffer, Clear and store listing, and it rewires the toolbar's pause and refused-batch values in Inspector.razor. Trigger (produced): a regression in the toolbar, pause, Clear, ingest or store selection would not show in the recorded runs. Impact: the record gives no test evidence for those paths. The smoke covers only the paused toolbar and one diff. Fix: run these files from tests/timewarp-dev-tools-tests and record each result in work.md: inspector.render.cs, inspector-state.actions.cs, inspector-state.loop.cs, span-ingest-endpoint.cs, store-selection.effective.cs and state-plugin.render.cs. A recorded ./bin/dev test run also satisfies this. Recurrence: CI runs the full suite, and the record should name the test files that use the changed type.

## Evidence

- inspector.png

## Reviewer summary

Round 1 review of task 044 at a1e308c. All five named findings are fixed in the code, and I found no correctness bug. Store order now comes from a first sequence kept until Clear or eviction. The store count is capped at 500, and invisible prerender stores are evicted first. Pausing forks the log buffer, and Resume publishes it whole, so snapshots from overflowed rows survive. Each row carries its previous snapshot, and one locked read supplies the whole page.

Two suggestions are open. M1: TryGetPreviousSnapshot is now called only by tests, and it gained a new search branch that still misses trimmed rows. M2: the recorded validation leaves out the other inspector test files that use the rewritten log, including the page render test.

I read the diff, call sites, tests, the recorded results and the screenshot. I ran no build, tests or audit. The implementer's restatement matches the task, so there is no misread to record. origin/master is 4 commits ahead with kanban landings only.

## Reviewer detail

fix pass needed for open findings M1, M2
