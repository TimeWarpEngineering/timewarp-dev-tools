# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5ec61944a7eb61438bd3cd36eb19116be3aaad37..ec2bf5969ec4fb28804b08d2585e0f7ebcdda59d
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/timewarp-dev-tools-tests/standalone-host.browser.cs:151

Violation. RootPage_Should_ShowTheMissingPathMessageAndTheChooser read the first response from a fresh standalone host, which now holds the loading line, so the test failed. Fixed in 6da1e7b: the test requests `/` every 100 ms until data-qa="repo-explorer-message" appears, with one 30-second cancellation deadline over all requests and delays. The original assertions run unchanged on that HTML. The file's Design region records why it polls. The recorded run is 5 of 5 passed.

### M2 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/064-show-a-loading-line-on-the-first-visit-instead-of-a-blank-page/work.md:43

Opportunity. The recorded validation listed only repo-explorer-plugin.render.cs. Fixed: `### How to validate` now records standalone-host.browser.cs and all 17 repo-explorer render and browser files, each with its command and pass count. Compared with the test folder, no render or browser file for this page is missing.

## Reviewer notes

Reviewed the delta since round 1 (aeabf1f..ec2bf59): the standalone host test and the work.md record. Read the full product diff again for context.

M1: the polling loop is bounded, because the same cancellation token covers every request and delay. A host that never finishes its load fails the test and cannot hang it. The assertions are unchanged, so the check is not weakened.

Other first-response readers: a search of the tests for direct HTTP reads of this page found only the standalone root test and repo-explorer-plugin.render.cs. The plugin tests load the host first, except the held-load test, which checks the loading line on purpose. The Diagrams browser test that follows a link into the Repo Explorer waits for the pane, so the loading line does not break it.

M2: the recorded list matches the files in the test folder.

Merge with master: the branch is 15 commits behind, and master changed RepoExplorerPage.razor. A read-only trial merge had no conflicts. In the merged page, master's selection code accepts a missing map, which is the state the loading prerender produces. The merged code was read, not built or tested.

Page screenshot: the title 'Repo explorer' matches the selected navigation item. 'Loading the repository...' sits directly under the repository chooser, where the map or message later appears, and the copy is clear. Reload and Open are disabled during the load.

The restated goal matches the task. Conclusion: no open findings.
