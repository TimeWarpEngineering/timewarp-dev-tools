# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e7c5d942796d7fca24c10969e925078d2c441f7d..a5d2ebbaed3b04b16e274dc876bc458a00fc8a9c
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
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-state/span-ingest-endpoint.cs:98

Opportunity. The change copies the removed InspectorTagName constant in as the literal "timewarp.state.inspector" and keeps a filter branch on it. Nothing sets that tag. Decompiled TimeWarp.State.Telemetry beta.26 only declares the constant, and beta.28 has no mention of it. The beta.26 Export and Wasm packages only read it, to drop spans before posting, and beta.28 Export deleted it. Trigger: none is produced; only the hand-written span in tests/timewarp-dev-tools-tests/inspector-state.loop.cs:225 reaches the branch. Impact: a dead path and an unowned wire string, repeated in source and test, for a tag that upstream retired. Fix: delete the inspectorTag local and its condition, keep the nameof(InspectorState) check, and delete the tagged CounterState span from InspectorSpan() in the loop test. State in Results that the tag was dropped because State retired it, so the test change is not a silent weakening. Recurrence: use only InspectorCapture constants for wire tag names, so a retired tag fails to compile.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-state/features/inspector/inspector-state.cs:10

Opportunity. The Design region still says the actions "are InspectorState, so InspectorCapture drops them if they are ever exported". State beta.28 removed InspectorCapture.ShouldCapture and the exporter's filter, so that is now false. The only filter left is SpanIngestEndpoint.TryMap in this repo. Trigger: the State 12.0.0-beta.28 bump in this change. Impact: Design is an intent source, and a reader could delete the ingest check believing the Export package still filters. Fix: change lines 9-10 to say that SpanIngestEndpoint drops InspectorState spans at ingest. Recurrence: the loop test already guards the behavior; no new check is needed.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/075-refresh-outdated-nu-get-packages-in-time-warp-engineering-timewarp-dev-tools/work.md:18

Opportunity. The recorded validation does not cover the change. It lists five test files: inspector-state.actions, inspector-state.loop, span-ingest-endpoint, dev-tools-ingest-cors and state-plugin.render. The diff also moves TimeWarp.Jaribu and Jaribu.TestingPlatform from beta.27 to beta.32, which affects every test file. State beta.28 raises IngestSchema.CurrentVersion from 1 to 2, which manifest-ingest-endpoint.cs asserts against, and that file is not in the record. Results says the audit updated DevCli and State dependencies, but does not name the Jaribu, Nuru and Amuru bumps or the .editorconfig and BannedSymbols.txt changes. Trigger: reading Results to decide whether beta.11 can be released. Impact: a failure in an unrecorded test would first show in CI, and the release record is incomplete. Fix: the implementer runs ./bin/dev test, or at least manifest-ingest-endpoint.cs plus the remaining non-browser tests, records the counts under How to validate, and lists all package bumps and audit-written files in Results. Recurrence: none needed beyond the CI test run.

## Reviewer summary

I reviewed task 075 at a5d2ebb against the task spec and the implementer's restatement. The restatement matches the task, so there is no misread to record.

The requested work is correct:
- Both Mediator pins are at 15.0.0-beta.14, the generator stays PrivateAssets=all, and the version is 1.0.0-beta.11.
- The extra package, .editorconfig and BannedSymbols changes match audit-fix output, which is policy.
- The new CI run lookup in the release workflow keeps the same workflow, commit and success filters. It also handles a missing gh CLI the way the packaged pipeline does.
- State beta.28 removed the inspector filter from its exporter and moved the ingest schema to version 2. The endpoints still accept versions 1 and 2, and the ingest filter still drops InspectorState spans by name.

I found no bugs. Three suggestions are open:
- M1: the retained inspector-tag check reads a tag that no State package I decompiled sets.
- M2: a Design note still says InspectorCapture drops inspector spans, which is no longer true.
- M3: the recorded tests cover five files and leave out the manifest ingest tests and the full suite. Results also omits the Jaribu, Nuru and Amuru bumps.

I ran no build, test or audit. I read the diff and the kitchen record, and decompiled the State packages to compare beta.26 with beta.28. The release path has no test and was not run. No pull request exists yet, so there is no CI result. Backlog tasks 066 (replace the local release code with the shared pipeline) and 071 (show the new telemetry data) already cover the larger follow-ups.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
