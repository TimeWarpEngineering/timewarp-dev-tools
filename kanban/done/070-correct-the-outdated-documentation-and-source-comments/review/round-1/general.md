# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8a90fc40ba87d4a0301ddf7385097c1cb439d0c8..17782415c6af926f65adeda65f0540b080ff26d0
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/writing-a-plugin.md:120

Opportunity (documentation drift). The edit removed "The shell's own state (theme) is not part of the contract." That sentence was still true, and RR-delivery-12 asked only to add that the shell registers the plugin assembly's states. Trigger (produced): a plugin author reads the guide, sees that the shell registers states, and is no longer told not to depend on ShellState. A search of documentation/, readme.md and source/ found no other statement of this rule for plugin authors. Impact: a contract boundary is undocumented, and the card says to change only what it names. Fix: restore the sentence at the start of this bullet and keep the new registration text after it. Recurrence: none proposed.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-diagrams/readme.md:9

Opportunity (documentation drift). RR-diagrams-13 found one false claim in this passage: "never runs the repository's code". The edit fixed it, but also removed "Localhost only" and "It makes no network call". The plugin still makes no network call (Design region, diagrams-plugin.cs:18-19). Its page can also open another repository through a typed path or the server-side folder browser, so the localhost limit still matters. Trigger (produced): someone reads this package's readme on its own. It now has no localhost, authentication or exposure guidance, while the Repo Explorer readme has it. Impact: safety guidance is lost for a page that browses the host machine's folders. Fix: keep the new MSBuild text and restore the true parts, for example "For local development only. Keep the host on localhost. The plugin itself makes no network call." Recurrence: none proposed.

### M3 — Severity: bug — Status: wontfix

- Location: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor.css:80

Violation, predates this change. In evidence/repo-explorer-page.png the in-place chooser runs past the right edge: the path box and the Recent path are cut off, and the Open and Browse... buttons, which the markup always renders there, are not visible. Trigger (produced): a long recent path, here this task's own worktree path, with no repository mapped. Likely cause, from reading the CSS and not measured: .chooser-panel.in-place is flex: 1 0 100% with the default min-width: auto, so the nowrap .recent-root text widens the panel, and .repo-explorer has overflow: hidden. The stylesheet's own comment says a long root ellipsizes. Impact: a mouse user cannot reach Open or Browse in that state; Enter in the path box still opens a path. Fix: set min-width: 0 (or max-width: 100%) on .chooser-panel.in-place so the root ellipsizes. Recurrence: a browser test with a long recent path that checks the Open button is inside the viewport. Wontfix on this card: the diff does not touch this CSS, and the card says to change only what it names. It needs its own task.

## Reviewer notes

Reviewed the product diff from 8a90fc4 to 1778241 against the card, the original findings in task 036, and the code each passage describes.

Delivery: the template host in the local timewarp-architecture checkout calls AddState() and does not register the run graph. AddTimeWarpDevTools passes every plugin assembly to AddTimeWarpState. The Nuru releasing guide lists .tools/timewarp/dev-cli/dev.jsonc first and .timewarp/dev.jsonc last. The plugin guide lost a true contract sentence (M1).

Diagrams: the builder gives solution diagrams the .slnx path, and DiagramRoute and DiagramTypeLink treat it as the new comments say. A live reload batch takes one version number. The route test entry now has the builder's shape. The null-path assertion in ForElement was replaced by an app.slnx one; the builder always sets a path, so I raised no finding. The readme's MSBuild warning is correct, but true localhost and network statements were dropped (M2).

Repo Explorer: arrow, Home, End, / and Escape behave as the readme says. The recent list holds at most eight distinct roots, most recent first, in memory. LoadRelatedLinks rejects null and the page dispatches ClearRelatedLinks. The prerender starts the load and reads only a finished result. The moved slice and route bullets are unchanged and now sit under the page section. Existing tests match only the unchanged start of the shortened message.

Screenshot: the title matches the navigation entry, and the message ends after the folder path as intended. The chooser is clipped at the right edge and hides Open and Browse (M3, predates this change).

Record: Results cover the build, the changed test file, a browser smoke check and the audit. That is enough for text edits, one message and one test. No full test run is recorded. The restatement matches the card.
