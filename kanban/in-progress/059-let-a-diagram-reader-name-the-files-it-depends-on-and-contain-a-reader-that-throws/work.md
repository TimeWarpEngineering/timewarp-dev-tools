## Goal (implementer restatement)

- Let a diagram reader name the files it depends on, and contain a reader that throws.
- RR-diagrams-07: add a list of dependency paths to ModelReading.
- When one of them changes, re-read the model files that name it.
- RR-diagrams-11: catch the exception around each Read call and turn it into an error diagnostic on that file.
- The rule "must not throw" can then leave the contract and each provider.
- Cancellation must pass through the new error handling.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Session

Confirmed both reader loops enumerate unguarded, ModelReading has no dependency paths, and the watcher filters events by model and solution conventions.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T21:00:49Z

## Results

Diagram readers can list other files in `ModelReading.DependencyPaths`. Live reload resolves absolute and repository-relative paths and rereads each affected model once per batch. A reader failure now produces a diagnostic on its input file while other readers continue. Previously drawn models retain their last drawing and dependencies for recovery. Cancellation passes through the reader boundary.

### How to validate

- Smoke — edit a declared profile under the watched repository, make the reader throw, then repair the profile.
- Expect — affected drawings update, the failed drawing stays visible with a file error until recovery, and unrelated entries stay unchanged.
- `./bin/dev build` passed with zero warnings and errors after correcting naming, comment placement and test file length.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.build.cs` passed 8 of 8 including watcher dependency edits, reader failures and cancellation.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.reread.cs` passed 10 of 10 including stale drawings and watcher recovery.
- `ganda repo audit --fix` passed with 48 checks, zero failures and three advisories (build-code-style, pull-request-id-token, written-paths).
