# Disposition — task 005

**Date:** 2026-12-10
**Outcome:** accepted-exceptions
**Rounds:** 1
**Final open count:** 0

## Summary

This is a docs-only change. It writes the emitter/viewer placement, the ingest `SchemaVersion` rule, and the app-owned thin-host rule into `readme.md` and `documentation/writing-a-plugin.md`, adds the three new terms to `glossary.md`, and files the follow-ups. Follow-up tasks timewarp-state 176, timewarp-architecture 595 (with 422 depending on it), and timewarp-dev-tools 007 all exist on their masters. Every code claim in the docs matches source: the `InspectorCapture` constants, the PascalCase envelopes, `StateManifest.Version`, the run-mode-only hosting, and `ShellState`. The restatement matches the task, so there is no misread. The review raised one nit and marked it wontfix.

## Exception log

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M1 | nit | The readme summary leaves out the "or 0" case. The plugin guide and the glossary state the full rule, and a missing int deserializes to 0 anyway. It does not justify a fix pass. | review oracle |

## Escalations

- None.
