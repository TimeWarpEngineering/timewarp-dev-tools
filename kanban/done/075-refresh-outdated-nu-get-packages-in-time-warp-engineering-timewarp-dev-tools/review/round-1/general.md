# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e7c5d942796d7fca24c10969e925078d2c441f7d..a5d2ebbaed3b04b16e274dc876bc458a00fc8a9c
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-state/span-ingest-endpoint.cs:98

Opportunity. The change copies the removed InspectorTagName constant in as the literal "timewarp.state.inspector" and keeps a filter branch on it. Nothing sets that tag. Decompiled TimeWarp.State.Telemetry beta.26 only declares the constant, and beta.28 has no mention of it. The beta.26 Export and Wasm packages only read it, to drop spans before posting, and beta.28 Export deleted it. Trigger: none is produced; only the hand-written span in tests/timewarp-dev-tools-tests/inspector-state.loop.cs:225 reaches the branch. Impact: a dead path and an unowned wire string, repeated in source and test, for a tag that upstream retired. Fix: delete the inspectorTag local and its condition, keep the nameof(InspectorState) check, and delete the tagged CounterState span from InspectorSpan() in the loop test. State in Results that the tag was dropped because State retired it, so the test change is not a silent weakening. Recurrence: use only InspectorCapture constants for wire tag names, so a retired tag fails to compile.

### M2 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-state/features/inspector/inspector-state.cs:10

Opportunity. The Design region still says the actions "are InspectorState, so InspectorCapture drops them if they are ever exported". State beta.28 removed InspectorCapture.ShouldCapture and the exporter's filter, so that is now false. The only filter left is SpanIngestEndpoint.TryMap in this repo. Trigger: the State 12.0.0-beta.28 bump in this change. Impact: Design is an intent source, and a reader could delete the ingest check believing the Export package still filters. Fix: change lines 9-10 to say that SpanIngestEndpoint drops InspectorState spans at ingest. Recurrence: the loop test already guards the behavior; no new check is needed.

### M3 — Severity: suggestion — Status: open

- Location: kanban/in-progress/075-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-dev-tools/work.md:18

Opportunity. The recorded validation does not cover the change. It lists five test files: inspector-state.actions, inspector-state.loop, span-ingest-endpoint, dev-tools-ingest-cors and state-plugin.render. The diff also moves TimeWarp.Jaribu and Jaribu.TestingPlatform from beta.27 to beta.32, which affects every test file. State beta.28 raises IngestSchema.CurrentVersion from 1 to 2, which manifest-ingest-endpoint.cs asserts against, and that file is not in the record. Results says the audit updated DevCli and State dependencies, but does not name the Jaribu, Nuru and Amuru bumps or the .editorconfig and BannedSymbols.txt changes. Trigger: reading Results to decide whether beta.11 can be released. Impact: a failure in an unrecorded test would first show in CI, and the release record is incomplete. Fix: the implementer runs ./bin/dev test, or at least manifest-ingest-endpoint.cs plus the remaining non-browser tests, records the counts under How to validate, and lists all package bumps and audit-written files in Results. Recurrence: none needed beyond the CI test run.

## Reviewer notes

Scope: the full master...HEAD diff, the kitchen spec and record, and the State Export, Telemetry and Wasm and Nuru DevCli packages the change depends on.

Packages: the Mediator pair moves together to beta.14, the generator reference stays private in the host project, and the DevTools version is beta.11 as asked. State, State.Blazor and State.DevTools.Export are aligned at beta.28. The .editorconfig, suppression-baseline and BannedSymbols edits match audit-fix output and are policy, not findings.

Release workflow: CiRunLookup.ListRunsAsync queries the same workflow.yml, commit and success status as the old code, and Candidates applies the same ordering and pull_request exclusion. The new Output.NotFound check maps a missing gh to GhUnavailable, matching the packaged ReleasePipeline. This path has no test and was not run. The local copy of the release code duplicates the shared pipeline, which backlog task 066 already covers, so I raise no finding.

Span ingest: I decompiled Export beta.26 and beta.28 and compared them. The filter and its constants were removed upstream, the schema version went from 1 to 2, and IsAccepted takes both. Moving the filter into TryMap preserves the behavior by state name. The tag half of that filter is dead because none of the State packages I decompiled sets the tag (M1). One Design note still credits the Export package with the filtering (M2). New beta.28 data such as the full state name and snapshot reason is not shown yet; backlog task 071 covers that.

Record: the build and audit results are recorded, but the test record is narrower than the change (M3).

Conclusion: no bugs, three open suggestions.
