# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8a90fc40ba87d4a0301ddf7385097c1cb439d0c8..17782415c6af926f65adeda65f0540b080ff26d0
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 1 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/writing-a-plugin.md:120

Opportunity (documentation drift). The edit removed "The shell's own state (theme) is not part of the contract." That sentence was still true, and RR-delivery-12 asked only to add that the shell registers the plugin assembly's states. Trigger (produced): a plugin author reads the guide, sees that the shell registers states, and is no longer told not to depend on ShellState. A search of documentation/, readme.md and source/ found no other statement of this rule for plugin authors. Impact: a contract boundary is undocumented, and the card says to change only what it names. Fix: restore the sentence at the start of this bullet and keep the new registration text after it. Recurrence: none proposed.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/readme.md:9

Opportunity (documentation drift). RR-diagrams-13 found one false claim in this passage: "never runs the repository's code". The edit fixed it, but also removed "Localhost only" and "It makes no network call". The plugin still makes no network call (Design region, diagrams-plugin.cs:18-19). Its page can also open another repository through a typed path or the server-side folder browser, so the localhost limit still matters. Trigger (produced): someone reads this package's readme on its own. It now has no localhost, authentication or exposure guidance, while the Repo Explorer readme has it. Impact: safety guidance is lost for a page that browses the host machine's folders. Fix: keep the new MSBuild text and restore the true parts, for example "For local development only. Keep the host on localhost. The plugin itself makes no network call." Recurrence: none proposed.

### M3 — Severity: bug — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/components/pages/RepoExplorerPage.razor.css:80

Violation, predates this change. In evidence/repo-explorer-page.png the in-place chooser runs past the right edge: the path box and the Recent path are cut off, and the Open and Browse... buttons, which the markup always renders there, are not visible. Trigger (produced): a long recent path, here this task's own worktree path, with no repository mapped. Likely cause, from reading the CSS and not measured: .chooser-panel.in-place is flex: 1 0 100% with the default min-width: auto, so the nowrap .recent-root text widens the panel, and .repo-explorer has overflow: hidden. The stylesheet's own comment says a long root ellipsizes. Impact: a mouse user cannot reach Open or Browse in that state; Enter in the path box still opens a path. Fix: set min-width: 0 (or max-width: 100%) on .chooser-panel.in-place so the root ellipsizes. Recurrence: a browser test with a long recent path that checks the Open button is inside the viewport. Wontfix on this card: the diff does not touch this CSS, and the card says to change only what it names. It needs its own task.

## Evidence

- evidence/repo-explorer-page.png

## Reviewer summary

Round 1 review of task 070 at 1778241. The corrections match the code: template host AddState(), plugin state registration, dev.jsonc location, solution diagram paths, catalog version, null related links, prerender loading, tree keys, recent repositories and the shortened missing-solution message. The implementer's restatement matches the task, so there is no misread.

Two findings are open. Both are true statements that were deleted along with the outdated text. M1: the plugin guide no longer says the shell's own state is not part of the contract. M2: the Diagrams package readme no longer says to stay on localhost or that the plugin makes no network call. Each needs about one sentence restored.

The screenshot also shows a layout bug that predates this change (M3). With a long recent path, the in-place repository chooser grows wider than the page, and the Open and Browse buttons are not visible. This card allows only the named text fixes, so M3 is wontfix here. It needs its own task, which I did not file.

I ran no build, test, audit or hook. I read the diff, the surrounding code, the recorded Results, and the template host in the local timewarp-architecture checkout. Results record a clean build, the 16 route tests, a browser smoke check and the audit. They do not record a full test run. The tests that name the missing-solution message match only its unchanged beginning. I wrote no files.

## Reviewer detail

fix pass needed for open findings M1, M2
