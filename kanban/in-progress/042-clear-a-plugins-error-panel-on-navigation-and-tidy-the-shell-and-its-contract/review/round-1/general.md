# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 880b6bab2b8e9501168e6138974880a6c1d90ced..c1b825833c5617a770c10ef24792f094f9376c61
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/writing-a-plugin.md:72

Opportunity (documentation drift caused by this change). The guide says of Icon: "An unknown name shows a generic icon." Registration now throws ArgumentException for an unknown name. Trigger (produced): a plugin author follows the guide, or ganda upgrades with Inbox. Impact: the host fails at startup although the guide promises a fallback. The task 036 disposition for RR-shell-03 says the guide's line 72 changes with the fix, and task 070 leaves such edits to the task that causes them. Fix: say that Icon is optional and defaults to Apps, and that an unknown name throws when the host adds the plugin. In the same file, lines 133-134 describe TypeFullName, DeclaringFile and Folders as members of RelatedLinkRequest; name RelatedLinkRequest.TypeRequest and RelatedLinkRequest.FoldersRequest there. Recurrence: none automated; these are two prose lines.

### M2 — Severity: suggestion — Status: open

- Location: kanban/in-progress/042-clear-a-plugins-error-panel-on-navigation-and-tidy-the-shell-and-its-contract/work.md

Opportunity (validation record does not cover the change). The change rewrites the dispatch in source/timewarp-dev-tools-diagrams/diagrams-related-link-contributor.cs:69-79, but no recorded test runs that class. The recorded repo-explorer-related-links.render.cs uses a fake contributor, and its Design region says the real one is tested in diagrams-related-links.render.cs. That file is not listed in How to validate, and neither is a full test run. Trigger (produced): this walk's record. Impact: the only production consumer of the new request types has no recorded evidence for its type and folder branches. Fix: run `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-related-links.render.cs` and record the result under How to validate. Recurrence: record a run of the consumer's tests when a contract type changes.

### M3 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-abstractions/related-link-request.cs:19

Opportunity. The hierarchy is closed only by its private constructor, which the compiler does not use for exhaustiveness. The consumer therefore tests for FoldersRequest and then hard-casts to TypeRequest (diagrams-related-link-contributor.cs:69-74). Trigger: a third request kind is added. Impact: every contributor still compiles, and this one throws InvalidCastException at run time. Task 036 accepted RR-shell-04 because a new kind would pass with no compiler error, and that gap remains. Fix: declare the base `public closed class RelatedLinkRequest` (C# 15; source targets net11.0 with LangVersion latest, and `closed` replaces `abstract`), and replace the `is` test and cast with a switch expression over the two cases and no default arm. Add a line to the Design region saying the set is closed. I did not compile this; if the SDK or an analyzer rejects it, record that and keep the current shape. Recurrence: the compiler reports CS8509 at each switch that misses a new kind.

### M4 — Severity: nit — Status: open

- Location: source/timewarp-dev-tools-shell/dev-tools-builder.cs:50

Opportunity. The unknown-icon error names the icon but not the plugin, and its parameter name is `name` from PluginIcon.Resolve. The other errors in Validate name the plugin id and use nameof(devToolsPlugin). Trigger (produced): a host with several plugins, such as ganda with Inbox, takes this version. Impact: the startup message does not say which plugin to fix, and a blank icon prints only ''. Fix: have Validate throw "DevTools plugin '{Id}' has unknown icon '{Icon}' (FluentUI Regular, size 20)." with nameof(devToolsPlugin), for example through a TryResolve on PluginIcon that both callers use. Extend UnknownIcon_Should_ThrowWithName to assert the plugin id as well. Recurrence: that test assertion.

## Reviewer notes

I reviewed the full diff against master, the changed files in full, the callers of the changed contract, the plugin guide and package readme, the task 036 disposition, task 070, and the recorded results.

RR-shell-02: PluginHost sets the new Context before it calls Recover, so the recovered content renders with the new sub path. Recover runs only when the sub path changes, and the host is still keyed by plugin id. The new test checks recovery at the working sub path and that the host instance is the same.

RR-shell-03: Validate resolves the icon before the plugin is added or its services are configured, and the silent fallback is gone. A targeted metadata check of the FluentUI 5.1.0 Regular icons assembly confirmed that every icon used in this repository, and Flowchart in the guide, exists at size 20, while Inbox does not. I ran it because a bad name now stops startup. The error text omits the plugin (M4), and the guide still promises the fallback (M1).

RR-shell-04: the two request types carry only their own members, the keys and path normalization are unchanged, and no reference to RelatedNodeKind remains outside the kanban folder. The consumer still ends in a hard cast because the compiler does not know the set is closed (M3), and its own test file is not in the record (M2).

RR-shell-05, 06 and 07: the unused cascade is removed with its content kept, one imports file at the project root covers both folders, and the Design example names AddState().

The restatement matches the task. The screenshot of /about reads well as a product page: the heading matches the selected navigation item, both navigation icons render, and the plugin table and JSON link are placed and worded clearly. It does not show the error panel recovering; the new test covers that.

Conclusion: the behavior is correct as read, with four small findings open.
