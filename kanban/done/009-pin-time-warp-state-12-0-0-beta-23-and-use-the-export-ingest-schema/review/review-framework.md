# Review framework — task 009

**Date:** 2026-12-11
**Host task:** kanban/in-progress/009-pin-time-warp-state-12-0-0-beta-23-and-use-the-export-ingest-schema/
**Diff scope:** branch `task/009-pin-time-warp-state-12-0-0-beta-23-and-use-the` vs `master` (three-dot). Product files: `Directory.Packages.props`, `source/timewarp-dev-tools-state/ingest-request.cs`, deleted `ingest-schema.cs`, `span-ingest-endpoint.cs`, `manifest-ingest-endpoint.cs`, and the span and manifest ingest runfiles. Kitchen `task.md` moved from to-do to in-progress on the same branch.
**Plan / brief:** Pin `TimeWarp.State`, `TimeWarp.State.Blazor`, and `TimeWarp.State.DevTools.Export` at `12.0.0-beta.23`, delete the local `IngestSchemaAcceptance` copy, and accept `SchemaVersion` through `TimeWarp.State.DevTools.Export.IngestSchema`. Keep status codes, the 1 MiB cap, and CORS. Do not bump `1.0.0-beta.3` and do not release.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** implementer a90780ce-9d85-46a7-aeb7-1f4450362711; review oracle 01a262f0-cb33-7271-99ca-3a400631807d

## Budget (by-diff)

- Lines changed: 275
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
