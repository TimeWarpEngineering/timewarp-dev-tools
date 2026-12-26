# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 32629c741ba6a39f3e64869cc08d2db544cc2cd4..468b906454459e2c3bc41db2afbde66cb900bfd1
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tests/timewarp-dev-tools-tests/repo-explorer-layout.browser.cs:317

Opportunity. The task asks for one contrast test over all the color tokens, but the test skips text and background pairs the pages draw. On paper-2, selected and init it checks only twe-ink. ActionLogList.razor.css draws twe-muted, twe-status-ok and twe-status-error on selected and init rows, and StateTreeView.razor.css draws twe-muted and the twe-json-* colors on the paper-2 hover. devtools-danger-border is never checked, though RepoExplorerDetail.razor.css:202 uses it as the text color of 'no handler'. Trigger (produced): a later edit to one of these tokens. Impact: the text can drop below 4.5 to 1 while the test stays green. Nothing fails today: a read-only calculation from the token hex values, run to see whether the skipped pairs hide a real failure, gave twe-status-ok on twe-selected 4.85 in light, and danger text on the dark surface 5.74. Fix: in the loop over paper-2, selected and init, check every text token those rows use (ink, muted, status-ok, status-error, json-key, json-string, json-number, json-bool) instead of ink alone, and add devtools-danger-border on devtools-surface. Do not add danger on devtools-hover or devtools-selected: those are 4.32 and 3.99 in dark, and I found no danger text drawn on them. Recurrence: the widened test is the check.

### M2 — Severity: nit — Status: open

- Location: tests/timewarp-dev-tools-tests/repo-explorer-layout.browser.cs:9

Opportunity. The Purpose region still describes only the Repo Explorer layout, popover and route checks. The file now also checks the contrast of the shell, Repo Explorer and State inspector color tokens. Trigger (produced): someone looks for the test that guards tokens.css. Impact: the Purpose of this file does not lead them to it, and the region no longer matches the file. Fix: add one clause to Purpose saying the file also checks text contrast of the shell, Repo Explorer and State inspector tokens in both themes. Recurrence: none needed beyond the tw-agent-context-regions rule to reconcile regions with each edit.

## Reviewer notes

Reviewed the product and test diff from 449750f to 468b906, the consumers of the changed tokens, the shell theme script and tokens, the task, the restatement and the recorded Results.

RR-state-01: tokens.css now has the light palette on :root and the dark one on body[data-theme="dark"], the same rule as devtools-tokens.css. devtools-theme.js always sets the attribute on first paint, and a missing attribute now means light. The media query is deleted.

RR-state-13: --twe-warning is #8a4e08 in light and #e0a045 in dark. All three hint selectors read it.

RR-explorer-ui-08: the verb tokens sit on .repo-explorer, the page section that encloses both the tree and the route pane. Both CSS files read them and no per-file verb hex value remains. The spec correction from RepoExplorerDetail to RepoExplorerRoute matches the code.

The contrast test reads the real token values, composites translucent layers over an opaque base, throws on a missing token, and covers the light theme with the attribute removed on a dark OS. Its gaps are M1, and the stale Purpose region is M2.

Screenshots: the light route page shows the same dark green GET in the tree, heading and chain card. The dark page shows readable POST, DELETE and GET verbs, including GET on the selected row. The State page shows a readable dark amber hint on white with Light chosen. Titles, placement and copy fit the content. The links under 'Other verbs on this template' use the link color for their verbs; that markup is unchanged and outside this card.

The Results record a clean build, four passing tests in the changed browser file and an audit with no failures. I did not rerun them.
