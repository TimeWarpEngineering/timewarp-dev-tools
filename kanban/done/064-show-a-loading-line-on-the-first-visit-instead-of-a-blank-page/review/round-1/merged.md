# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 87ba243049fe3e75c6dfe56115544befc816d3e7..5ec61944a7eb61438bd3cd36eb19116be3aaad37
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-dev-tools-tests/standalone-host.browser.cs:151

Violation. An existing test that reads the first response was not updated, and it now fails. The card says the tests that read the first response need a loaded host. Trigger (produced): RootPage_Should_ShowTheMissingPathMessageAndTheChooser sends the first GET to `/` on a fresh standalone host with no configured repository. Prerender starts the load and reads the snapshot before it finishes, so the HTML has the loading line and not data-qa="repo-explorer-message". Impact: the test fails, and the repository test run is expected to fail with it. Checked with one targeted command, `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs`, run because this file was not in the recorded validation: 4 passed, 1 failed, and the failure was the missing repo-explorer-message. Fix: the host is a separate process, so the test cannot await RepositoryExplorer.GetAsync(). Warm it over HTTP instead: request `/` until repo-explorer-message appears, with a bounded timeout, then run the existing assertions unchanged on that HTML. Do not loosen or delete the assertions. Recurrence: this test, once it warms the host first, covers the out-of-process first response.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/064-show-a-loading-line-on-the-first-visit-instead-of-a-blank-page/work.md:35

Opportunity. The recorded validation does not cover the change. Trigger (produced): `### How to validate` lists only repo-explorer-plugin.render.cs, but the change alters the first response of every host that serves RepoExplorerPage, including the standalone host. Impact: the failure in M1 was not seen or recorded. Fix: after fixing M1, run standalone-host.browser.cs and the other Repo Explorer render and browser test files, or `./bin/dev test`, and record the commands and results under `### How to validate`. Recurrence: the full test run in CI catches a missed file.

## Evidence

- repo-explorer-page.png

## Reviewer summary

The fix does what the card asks, but it breaks one existing test, so this round needs a fix pass.

What works: during prerender, the page starts the shared load and shows a result only if one has already finished. Otherwise it shows "Loading the repository...". The interactive page still waits for the latest load. The restated goal matches the task, so there is no misread to record.

M1 (bug): `RootPage_Should_ShowTheMissingPathMessageAndTheChooser` in `standalone-host.browser.cs` still expects the finished message in the first response from a fresh host. It now gets the loading line and fails.

M2 (suggestion): the recorded validation ran only one test file, so it missed this failure.

I ran one targeted command to check M1: `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs`. Four tests passed and that one failed. I did not run the full build, full test suite or audit. `git status` shows no product files changed.

Risk: `dev test` runs `dotnet test` for the repository, so I expect CI to fail until M1 is fixed.

## Reviewer detail

fix pass needed for open findings M1, M2
