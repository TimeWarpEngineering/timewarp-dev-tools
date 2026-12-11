# Pin TimeWarp.State 12.0.0-beta.23 and use the Export IngestSchema

## Description

timewarp-state task 176 shipped in `12.0.0-beta.23`. `TimeWarp.State.DevTools.Export` now has a public `IngestSchema` type (`CurrentVersion`, `MissingVersion`, `Normalize`, `IsAccepted`), and `SpanIngestDocument` and `ManifestIngestDocument` carry `SchemaVersion`.

Task 007 pinned `12.0.0-beta.22`, which had none of that. The State plugin holds its own copy of the rule in `source/timewarp-dev-tools-state/ingest-schema.cs` (`IngestSchemaAcceptance`, with `CurrentVersion` as a const 1). A guard test, `PinnedExportPackage_Should_DeclareNoSchemaVersionWhileTheConstIs1` in `tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs`, fails once the pin declares a version. This task moves the pin and removes the copy.

This repo's version is `1.0.0-beta.3` and is not released yet, so this change ships in that release. Do not bump the repo version.

## Requirements

- In `Directory.Packages.props`, move `TimeWarp.State`, `TimeWarp.State.Blazor`, and `TimeWarp.State.DevTools.Export` from `12.0.0-beta.22` to `12.0.0-beta.23`. The three stay on one pin.
- The plugin takes the accepted-version rule from `TimeWarp.State.DevTools.Export.IngestSchema`. Remove the `IngestSchemaAcceptance.CurrentVersion` const. Prefer calling `IngestSchema.IsAccepted` and deleting `IngestSchemaAcceptance` when nothing else needs it. Do not keep a second copy of the rule.
- Read `SchemaVersion` from the Export document types where the plugin now parses it by hand, if that removes code. Keep the wire behavior the same.
- Replace the guard test with tests that hold against the Export constant: a missing `SchemaVersion`, 0, and `IngestSchema.CurrentVersion` are accepted; `CurrentVersion + 1` is 400; an unknown field is ignored. Cover both routes.
- Status codes, the 1 MiB body cap, and the CORS rule do not change.
- `TimeWarp.DevTools.Abstractions` still has no `TimeWarp.State` reference.
- Do not bump this repo's version and do not cut the release.

## Acceptance criteria

- [ ] The three `TimeWarp.State*` pins read `12.0.0-beta.23`.
- [ ] No const in this repo restates the ingest schema version; the plugin reads it from `IngestSchema`.
- [ ] `./bin/dev build` is green with 0 warnings.
- [ ] The ingest, plugin render, and contract reference runfiles are green.
- [ ] `./bin/dev pack` still produces the four `1.0.0-beta.3` packages.

## Checklist

- [ ] Move the three pins
- [ ] Replace `IngestSchemaAcceptance` with the Export `IngestSchema`
- [ ] Replace the guard test
- [ ] Build, test runfiles, pack

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11)

## Notes

- Origin: task 007 `## Notes` named this follow-up. Steven reported the `12.0.0-beta.23` release on 2026-12-11.
- `./bin/dev test` takes no file arguments. Run each test file with `dotnet run --file`, one after another.
