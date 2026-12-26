# Review round 5 — general

Written by the host from review/round-5/verdict.json.

- Scope reviewed: eda9450f55458af6c8da85bc764cce84bca3e83c..aab04d9bfd00270da3609c83d6c335cf58b6c67e
- Round: 5
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.cs:106

Violation. An idle Diagrams tab on a deep link showed a not-found note when another tab opened a different repository. Fixed in 52f920b: Adopt clears the selection when the root changes, and SettleCatalogAsync navigates to BasePath. The round 5 delta changes no product code.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor:209

Violation. Reload lost the deep link when the tab had not mapped a repository yet. Fixed in 52f920b: SettleRepositoryAsync navigates to the overview only when previousRoot is not null. The round 5 delta changes no product code.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/components/pages/DiagramsPage.razor:267

Opportunity. The out-of-date message did not say which repository failed. Fixed: both pages name the failed path and say Reload retries it when the failed result has a path. The round 5 delta changes no product code.

### M4 — Severity: suggestion — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/features/explorer/repo-explorer-state.refresh-repository.cs:23

Opportunity. A tab showing a failed load never listed a replaced load that finished later. Fixed in 52f920b: RefreshRepository copies RecentRepositories before the generation check. The round 5 delta changes no product code.

### M5 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs:106

Opportunity. RR-explorer-ui-06 had no automated test and the recorded results missed four test files. Fixed in 52f920b: ReopeningAfterFailure_Should_KeepTheFilterOpenProjectAndLink covers it, and work.md records the missing files. The round 5 delta does not touch this test.

### M6 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.refresh-catalog.cs:34

Violation. A failed open with an empty path did not mark idle tabs as out of date. Fixed in 405a303: both plugins keep the failed result itself in state, and the warning and the Live badge test the result and not its path. Both idle-page tests cover OpenAsync(""). The round 5 delta changes no product code.

### M7 — Severity: suggestion — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor:427

Opportunity. The Repo Explorer empty-path warning named a path box and an Open button that were hidden while a map was on screen. Fixed in 64faa30: the warning now says 'Click Change repository… to enter a repository path.', and that button is visible in the screenshot. The round 5 delta changes no product code.

## Reviewer notes

Reviewed the delta 711e3eb..aab04d9. Its only change outside the task kitchen is d52bd22, in tests/timewarp-dev-tools-tests/repository-explorer.open.cs. I compared it with the CI log for run 51997194395, RepositoryExplorer.LatestAsync and StartLocked, the task and the goal restatement.

I checked first whether the fix weakens a test to turn CI green. It does not. The removed assertion, earlier.IsCompleted is false, described the old behaviour in which a waiter stayed on the replaced load. RR-explorer-core-05 asks for the opposite. StartLocked completes the replacement signal, so the earlier waiter moves to the newer load and may finish at any moment around the later one, which is why the old assertion failed. The new test awaits both waiters before releasing the first load, asserts that the replaced load itself is still pending, releases it in a finally block, awaits its late finish and checks the selection again. The gate keeps the replaced load pending, so the new assertion does not depend on timing. work.md states the reason for the change. The same pattern in repository-explorer.recent.cs already asserts on the held load and not on the waiter, so it does not have this race.

The work.md record covers the delta: a clean build and 6/6 for the changed file in fix pass 5. The CI log shows that this was the only failure of 350 tests.

Screenshots, judged as product pages. repo-explorer-page.png: the title matches the content, the warning sits between the header and the retained map, and the Change repository… button it names is visible at the top right. diagrams-page.png: the title matches the content, the warning sits directly above the path box and Open button it mentions, and no Live badge is shown.

No gate and no targeted test command was run. No new findings.
