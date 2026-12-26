# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 880b6bab2b8e9501168e6138974880a6c1d90ced..c1b825833c5617a770c10ef24792f094f9376c61
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/writing-a-plugin.md:72

Opportunity (documentation drift caused by this change). The guide says of Icon: "An unknown name shows a generic icon." Registration now throws ArgumentException for an unknown name. Trigger (produced): a plugin author follows the guide, or ganda upgrades with Inbox. Impact: the host fails at startup although the guide promises a fallback. The task 036 disposition for RR-shell-03 says the guide's line 72 changes with the fix, and task 070 leaves such edits to the task that causes them. Fix: say that Icon is optional and defaults to Apps, and that an unknown name throws when the host adds the plugin. In the same file, lines 133-134 describe TypeFullName, DeclaringFile and Folders as members of RelatedLinkRequest; name RelatedLinkRequest.TypeRequest and RelatedLinkRequest.FoldersRequest there. Recurrence: none automated; these are two prose lines.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/042-clear-a-plugins-error-panel-on-navigation-and-tidy-the-shell-and-its-contract/work.md

Opportunity (validation record does not cover the change). The change rewrites the dispatch in source/timewarp-dev-tools-diagrams/diagrams-related-link-contributor.cs:69-79, but no recorded test runs that class. The recorded repo-explorer-related-links.render.cs uses a fake contributor, and its Design region says the real one is tested in diagrams-related-links.render.cs. That file is not listed in How to validate, and neither is a full test run. Trigger (produced): this walk's record. Impact: the only production consumer of the new request types has no recorded evidence for its type and folder branches. Fix: run `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-related-links.render.cs` and record the result under How to validate. Recurrence: record a run of the consumer's tests when a contract type changes.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-abstractions/related-link-request.cs:19

Opportunity. The hierarchy is closed only by its private constructor, which the compiler does not use for exhaustiveness. The consumer therefore tests for FoldersRequest and then hard-casts to TypeRequest (diagrams-related-link-contributor.cs:69-74). Trigger: a third request kind is added. Impact: every contributor still compiles, and this one throws InvalidCastException at run time. Task 036 accepted RR-shell-04 because a new kind would pass with no compiler error, and that gap remains. Fix: declare the base `public closed class RelatedLinkRequest` (C# 15; source targets net11.0 with LangVersion latest, and `closed` replaces `abstract`), and replace the `is` test and cast with a switch expression over the two cases and no default arm. Add a line to the Design region saying the set is closed. I did not compile this; if the SDK or an analyzer rejects it, record that and keep the current shape. Recurrence: the compiler reports CS8509 at each switch that misses a new kind.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-shell/dev-tools-builder.cs:50

Opportunity. The unknown-icon error names the icon but not the plugin, and its parameter name is `name` from PluginIcon.Resolve. The other errors in Validate name the plugin id and use nameof(devToolsPlugin). Trigger (produced): a host with several plugins, such as ganda with Inbox, takes this version. Impact: the startup message does not say which plugin to fix, and a blank icon prints only ''. Fix: have Validate throw "DevTools plugin '{Id}' has unknown icon '{Icon}' (FluentUI Regular, size 20)." with nameof(devToolsPlugin), for example through a TryResolve on PluginIcon that both callers use. Extend UnknownIcon_Should_ThrowWithName to assert the plugin id as well. Recurrence: that test assertion.

## Evidence

- dev-tools-shell.png

## Reviewer summary

Round 1 review of task 042 at c1b8258. All six checklist items are implemented and match both the task and the implementer's restatement, so there is no misread to record. I found no runtime bug. Four findings are open and need a fix pass.

- M1: the plugin guide still promises a generic icon for an unknown name, but registration now throws.
- M2: the recorded results do not include the test file for the changed Diagrams contributor.
- M3: the new request types are closed only by a private constructor, so the consumer ends in a hard cast and a new kind would still compile.
- M4: the unknown-icon error does not say which plugin is wrong, unlike the other registration errors.

I did not run the build, full tests or audit. I relied on the recorded results: a clean build, 4/4, 12/12 and 10/10 on three test files, and an audit with zero failures. I ran one targeted check, a temporary script outside the repo (since deleted) that read type names from the FluentUI 5.1.0 Regular icons assembly. The reason was that a bad icon name now stops a host at startup. Apps, Info, Map, Diagram, History, Beaker and the guide's Flowchart all exist at size 20, and Inbox does not.

Follow-up: timewarp-ganda must replace Inbox when it takes the new version, as the card says.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
