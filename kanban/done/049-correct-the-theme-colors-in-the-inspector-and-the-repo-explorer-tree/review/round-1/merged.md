# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 32629c741ba6a39f3e64869cc08d2db544cc2cd4..468b906454459e2c3bc41db2afbde66cb900bfd1
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-dev-tools-tests/repo-explorer-layout.browser.cs:317

Opportunity. The task asks for one contrast test over all the color tokens, but the test skips text and background pairs the pages draw. On paper-2, selected and init it checks only twe-ink. ActionLogList.razor.css draws twe-muted, twe-status-ok and twe-status-error on selected and init rows, and StateTreeView.razor.css draws twe-muted and the twe-json-* colors on the paper-2 hover. devtools-danger-border is never checked, though RepoExplorerDetail.razor.css:202 uses it as the text color of 'no handler'. Trigger (produced): a later edit to one of these tokens. Impact: the text can drop below 4.5 to 1 while the test stays green. Nothing fails today: a read-only calculation from the token hex values, run to see whether the skipped pairs hide a real failure, gave twe-status-ok on twe-selected 4.85 in light, and danger text on the dark surface 5.74. Fix: in the loop over paper-2, selected and init, check every text token those rows use (ink, muted, status-ok, status-error, json-key, json-string, json-number, json-bool) instead of ink alone, and add devtools-danger-border on devtools-surface. Do not add danger on devtools-hover or devtools-selected: those are 4.32 and 3.99 in dark, and I found no danger text drawn on them. Recurrence: the widened test is the check.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: tests/timewarp-dev-tools-tests/repo-explorer-layout.browser.cs:9

Opportunity. The Purpose region still describes only the Repo Explorer layout, popover and route checks. The file now also checks the contrast of the shell, Repo Explorer and State inspector color tokens. Trigger (produced): someone looks for the test that guards tokens.css. Impact: the Purpose of this file does not lead them to it, and the region no longer matches the file. Fix: add one clause to Purpose saying the file also checks text contrast of the shell, Repo Explorer and State inspector tokens in both themes. Recurrence: none needed beyond the tw-agent-context-regions rule to reconcile regions with each edit.

## Evidence

- repo-explorer-route.png
- repo-explorer-tree-row.png
- tokens.png

## Reviewer summary

Round 1 review of task 049 at 468b906. All three named defects are fixed. The inspector palette is now light on :root and dark on body[data-theme="dark"], and the prefers-color-scheme block is gone. The hint token is #8a4e08 in light and #e0a045 in dark. The four verb colors are defined once on .repo-explorer with a value per theme, and both the tree rows and the route pane read them. The implementer restatement matches the task, so there is no misread to record.

Two findings are open, both in the browser test file. M1 (suggestion): the contrast test does not cover all the color tokens the task asked for. On selected, init and hover rows it checks only the plain ink, and it never checks the shell danger color used for the "no handler" text. M2 (nit): the test file's Purpose region does not mention the new contrast check. No product color fails today on the pairs I calculated for the State inspector or on the surfaces where I found danger text.

I did not run a build, test suite or audit; those rest on the recorded Results. I ran two small read-only contrast calculations over the token hex values to check whether the pairs the test skips hide a real failure. I opened all three screenshots.

## Reviewer detail

fix pass needed for open findings M1, M2
