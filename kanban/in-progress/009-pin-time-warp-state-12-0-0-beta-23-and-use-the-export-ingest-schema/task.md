# Pin TimeWarp.State 12.0.0-beta.23 and use the Export IngestSchema

## Description

timewarp-state task 176 shipped in `12.0.0-beta.23`. `TimeWarp.State.DevTools.Export` now has a public `IngestSchema` type (`CurrentVersion`, `MissingVersion`, `Normalize`, `IsAccepted`), and `SpanIngestDocument` and `ManifestIngestDocument` carry `SchemaVersion`.

Task 007 pinned `12.0.0-beta.22`, which had none of that. The State plugin holds its own copy of the rule in `source/timewarp-dev-tools-state/ingest-schema.cs` (`IngestSchemaAcceptance`, with `CurrentVersion` as a const 1). A guard test, `PinnedExportPackage_Should_DeclareNoSchemaVersionWhileTheConstIs1` in `tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs`, fails once the pin declares a version. This task moves the pin and removes the copy.

This repo's version is `1.0.0-beta.3` and is not released yet, so this change ships in that release. Do not bump the repo version.

## Goal (implementer restatement)

Move the three `TimeWarp.State*` package pins to `12.0.0-beta.23` and stop restating the ingest
schema rule in this repo. The State plugin asks `TimeWarp.State.DevTools.Export.IngestSchema.IsAccepted`
whether a `SchemaVersion` is accepted, and reads that version from the `SchemaVersion` property the
Export `SpanIngestDocument` and `ManifestIngestDocument` now carry, so the hand JSON parse and the
`IngestSchemaAcceptance` type (with its `CurrentVersion` const) go away. Status codes (415, 413, 400),
the 1 MiB cap, and CORS stay as they are. A missing `SchemaVersion`, 0, and `IngestSchema.CurrentVersion`
are accepted on both routes; `CurrentVersion + 1` and a non-integer are 400; unknown fields are ignored.
The guard test that expected the Export package to declare no version is replaced by tests against the
Export constant. Abstractions keeps no `TimeWarp.State` reference; no version bump, no release.

Done when: pins read beta.23, no const restates the schema version, build is green with 0 warnings,
the ingest, plugin render, and contract reference runfiles pass, and `./bin/dev pack` still yields the
four `1.0.0-beta.3` packages.

## Requirements

- In `Directory.Packages.props`, move `TimeWarp.State`, `TimeWarp.State.Blazor`, and `TimeWarp.State.DevTools.Export` from `12.0.0-beta.22` to `12.0.0-beta.23`. The three stay on one pin.
- The plugin takes the accepted-version rule from `TimeWarp.State.DevTools.Export.IngestSchema`. Remove the `IngestSchemaAcceptance.CurrentVersion` const. Prefer calling `IngestSchema.IsAccepted` and deleting `IngestSchemaAcceptance` when nothing else needs it. Do not keep a second copy of the rule.
- Read `SchemaVersion` from the Export document types where the plugin now parses it by hand, if that removes code. Keep the wire behavior the same.
- Replace the guard test with tests that hold against the Export constant: a missing `SchemaVersion`, 0, and `IngestSchema.CurrentVersion` are accepted; `CurrentVersion + 1` is 400; an unknown field is ignored. Cover both routes.
- Status codes, the 1 MiB body cap, and the CORS rule do not change.
- `TimeWarp.DevTools.Abstractions` still has no `TimeWarp.State` reference.
- Do not bump this repo's version and do not cut the release.

## Acceptance criteria

- [x] The three `TimeWarp.State*` pins read `12.0.0-beta.23`.
- [x] No const in this repo restates the ingest schema version; the plugin reads it from `IngestSchema`.
- [x] `./bin/dev build` is green with 0 warnings.
- [x] The ingest, plugin render, and contract reference runfiles are green.
- [x] `./bin/dev pack` still produces the four `1.0.0-beta.3` packages.

## Checklist

- [x] Move the three pins
- [x] Replace `IngestSchemaAcceptance` with the Export `IngestSchema`
- [x] Replace the guard test
- [x] Build, test runfiles, pack

## Results

Moves `TimeWarp.State`, `TimeWarp.State.Blazor`, and `TimeWarp.State.DevTools.Export` to `12.0.0-beta.23` and drops this repo's copy of the ingest schema rule. `IngestSchemaAcceptance` (with its `CurrentVersion` const 1 and hand `JsonDocument` parse) is deleted. Both ingest endpoints now read `SchemaVersion` from the Export `SpanIngestDocument` / `ManifestIngestDocument` and ask `IngestSchema.IsAccepted`; `IngestRequest` keeps only the 415/413 body checks and returns the bytes. Wire behavior is unchanged: the Export serializer context uses default options (case-sensitive, strict numbers), so a missing version (0), 0, and 1 are accepted, while 2, `"1"`, `null`, a non-object, and malformed JSON are still 400; the 1 MiB cap and CORS are untouched. The guard test `PinnedExportPackage_Should_DeclareNoSchemaVersionWhileTheConstIs1` is removed; the span and manifest tests now cover missing, 0, `IngestSchema.CurrentVersion` (new on the manifest route), `CurrentVersion + 1` (400), non-integer (400), and unknown fields (ignored). One rule change to note: the deleted copy also planned to accept `CurrentVersion - 1` once the version passed 1; the Export rule accepts only the normalized current version, and that is now the single rule.

Gates:

- `./bin/dev build` — green, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs` — 13/13 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/manifest-ingest-endpoint.cs` — 16/16 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-ingest-cors.cs` — 8/8 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/state-plugin.render.cs` — 4/4 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-contract.references.cs` — 2/2 passed.
- `./bin/dev pack` — packed set verified: Abstractions, Hosting, Shell, State at `1.0.0-beta.3`.
- `./bin/dev deps check` — not run; this dev CLI has no `deps` command.

### How to validate

Smoke:

1. `./bin/dev build`
2. `dotnet run --file tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs`, then the same for `manifest-ingest-endpoint.cs`, `dev-tools-ingest-cors.cs`, `state-plugin.render.cs`, `dev-tools-contract.references.cs` (one after another).
3. `./bin/dev pack`
4. `git grep -n IngestSchemaAcceptance -- source tests` and `grep -n "TimeWarp.State" Directory.Packages.props`

Expect: build with 0 warnings; every runfile green; four `1.0.0-beta.3` packages in `artifacts/packages`; `git grep` finds nothing, and the three `TimeWarp.State*` pins read `12.0.0-beta.23`.

### Review

Round 1, effort 2, roster general. Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0 / 0 / 0, nit 0 / 0 / 0. Disposition: clean (no findings, no wontfix, no escalation). Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a90780ce-9d85-46a7-aeb7-1f4450362711, max-turns 500, Done — 2026-12-11T02:31:17Z
- Review oracle: grok (xAI, Grok 4.7), session 01a262f0-cb33-7271-99ca-3a400631807d, effort 2, roster general, turn cap 120, clean — 2026-12-11
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a262f0-cb33-7271-99ca-3a400631807d, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-11T02:35:50Z

## Review

- Round 1: Done

## Notes

- Origin: task 007 `## Notes` named this follow-up. Steven reported the `12.0.0-beta.23` release on 2026-12-11.
- `./bin/dev test` takes no file arguments. Run each test file with `dotnet run --file`, one after another.
