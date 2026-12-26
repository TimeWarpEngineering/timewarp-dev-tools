# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 87ba243049fe3e75c6dfe56115544befc816d3e7..5ec61944a7eb61438bd3cd36eb19116be3aaad37
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/timewarp-dev-tools-tests/standalone-host.browser.cs:151

Violation. An existing test that reads the first response was not updated, and it now fails. The card says the tests that read the first response need a loaded host. Trigger (produced): RootPage_Should_ShowTheMissingPathMessageAndTheChooser sends the first GET to `/` on a fresh standalone host with no configured repository. Prerender starts the load and reads the snapshot before it finishes, so the HTML has the loading line and not data-qa="repo-explorer-message". Impact: the test fails, and the repository test run is expected to fail with it. Checked with one targeted command, `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs`, run because this file was not in the recorded validation: 4 passed, 1 failed, and the failure was the missing repo-explorer-message. Fix: the host is a separate process, so the test cannot await RepositoryExplorer.GetAsync(). Warm it over HTTP instead: request `/` until repo-explorer-message appears, with a bounded timeout, then run the existing assertions unchanged on that HTML. Do not loosen or delete the assertions. Recurrence: this test, once it warms the host first, covers the out-of-process first response.

### M2 — Severity: suggestion — Status: open

- Location: kanban/in-progress/064-show-a-loading-line-on-the-first-visit-instead-of-a-blank-page/work.md:35

Opportunity. The recorded validation does not cover the change. Trigger (produced): `### How to validate` lists only repo-explorer-plugin.render.cs, but the change alters the first response of every host that serves RepoExplorerPage, including the standalone host. Impact: the failure in M1 was not seen or recorded. Fix: after fixing M1, run standalone-host.browser.cs and the other Repo Explorer render and browser test files, or `./bin/dev test`, and record the commands and results under `### How to validate`. Recurrence: the full test run in CI catches a missed file.

## Reviewer notes

Reviewed the full product diff (RepoExplorerPage.razor, the LoadRepository action, repo-explorer-plugin.render.cs) and the code it reaches: RepositoryExplorer, RepositoryLoadOwner, RepoExplorerState, RefreshLoadStatus and RefreshRepository, plus the tests that render or request the page.

Correctness: LoadRun.Finish stores the result under the lock before the load task completes, so a host whose load was awaited always prerenders its map or message. An unfinished load leaves the result null, which the page already shows as loading. A replacement load in progress also gives the loading line and does not delay the response. The circuit passes WaitForLoad true and keeps the old LatestAsync behaviour, so it still follows replacements. The bUnit tests that render the page set an interactive renderer, so they still wait for the load. The LoadRepository Design region matches the code.

Tests: the new held-load test proves the response returns before the load ends, and the in-process fixture and message tests now warm the host first. The Repo Explorer browser tests I read wait for the map or pane after opening the page. The exception is the standalone host's root page test, which reads the first response directly and now fails (M1). The recorded validation did not run that file (M2).

Page screenshot: the title 'Repo explorer' matches the selected navigation item. The loading line sits directly under the repository chooser, where the map or message later appears, and its copy is clear. Reload and Open are disabled while loading. The path box is empty until the load finishes, which is how the page already behaved during a load.

The restated goal matches the task. Conclusion: the product change is sound, and a fix pass is needed for the broken test and the validation record.
