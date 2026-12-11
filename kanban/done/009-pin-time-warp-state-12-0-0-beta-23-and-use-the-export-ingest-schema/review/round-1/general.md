# Round 1 — general
**Date:** 2026-12-11
**Scope reviewed:** branch `task/009-pin-time-warp-state-12-0-0-beta-23-and-use-the` vs `master` (three-dot), product ingest pin and schema switch, plus the recorded `## Results` and `### How to validate`

## Summary

The three `TimeWarp.State*` pins move together to `12.0.0-beta.23`. `IngestSchemaAcceptance` is deleted, and both ingest routes read `SchemaVersion` from the Export document and call `IngestSchema.IsAccepted`. Decompiling `TimeWarp.State.DevTools.Export` 12.0.0-beta.23 shows `IsAccepted` normalizes 0 to 1 and accepts only that normalized value, `SchemaVersion` is a non-nullable `int`, and both serializer contexts use a default `JsonSerializerOptions`. That matches the kept wire behavior at version 1: missing and 0 accept, `CurrentVersion` accepts, `CurrentVersion + 1` and a non-integer are 400, and unknown fields stay ignored. The guard test is gone, both routes hold those cases against `IngestSchema.CurrentVersion`, Abstractions still has no `TimeWarp.State` reference, and `source/Directory.Build.props` is still `1.0.0-beta.3`. The recorded build, runfile counts (13 span tests and 16 manifest tests, matching the methods in those files), pack, and validate steps cover the change. The goal restatement matches the original task. No issues.
