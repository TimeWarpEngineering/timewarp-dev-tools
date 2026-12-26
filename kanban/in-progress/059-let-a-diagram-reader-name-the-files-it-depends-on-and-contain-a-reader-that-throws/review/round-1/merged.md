# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 365373c712af73114f46cad6b7bdf8fe850d7b01..b9cfbb82138134cc7b678e6eb7ee88fb066e1804
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 2 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:245

Violation, constructed. The workspace load catch now excludes OperationCanceledException, but the load always passes CancellationToken.None, so any such exception there is a failure and not a requested cancellation. Trigger (constructed): a reader or loader throws OperationCanceledException or TaskCanceledException, for example from its own internal timeout. No org provider does this, and Roslyn's build-host client reports a disconnect as a plain Exception. Impact: before this change the page showed a load-failed message. Now the shared load task is cancelled, the snapshot stays null, Loading is never cleared, and the page's Open and Reload both return early while loading. This also contradicts the file's Design line that loader errors become page messages. Fix: restore the plain catch (Exception) here; the reader boundary in DiagramCatalogBuilder.ReadEntries already lets cancellation through. Recurrence: a workspace test with a reader that throws OperationCanceledException and expects a page message. Constructed trigger, recorded once; does not block.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:272

Violation, constructed. A reader that throws before its first successful read gets a reader-error entry with no DependencyPaths, so repairing the other file does not re-read the model. Trigger (constructed): the page loads while a dependency is malformed and the reader throws because of it. No org provider is known to throw; the one that reads other files (DomainClassModelReader in timewarp-architecture) still returns readings when they are missing. Impact: the error stays until the model file is edited or Reload is pressed. A model that was drawn before keeps its dependencies and does recover. Fix: say in readme.md and the ModelReading Design region that a reader should return an error reading that lists its dependencies, because a throw on the first read names none. Recurrence: a workspace test that starts with a broken dependency. Constructed trigger, recorded once; does not block.

## Reviewer summary

The change does what the card asks, and no finding is open. I recorded two nits as wontfix because no provider in the org can trigger either one today.

Readers can now list other files in `ModelReading.DependencyPaths`, and editing one of those files re-reads each model that names it. A reader that throws becomes an error on its own input file while the other readers continue. The implementer's goal restatement matches the card, so there is no misread to record.

I reviewed by reading only: the diff, the code around it, the page and its actions, and the three org providers (Ramani, Muundo and the timewarp-architecture host reader). I ran no build, tests or audit. The implementer's record covers the change: a clean build, 8 of 8 and 10 of 10 tests in the two catalog files, and an audit with zero failures. I also decompiled Roslyn's build-host client to see whether a crash there surfaces as a cancellation; it does not.

**Wontfix nits**
- **M1:** the workspace load now lets a cancellation exception escape, although nothing ever cancels that load. If a reader threw one, the page would stay on "loading" and refuse Open and Reload.
- **M2:** a reader that throws before its first successful read has no known dependencies, so fixing the other file does not refresh it.

**Risks and follow-ups**
- No test covers a solution reader that declares dependencies. That path looks correct from reading.
- The branch is 17 commits behind master, which also changed the catalog builder and workspace. A trial merge showed no conflicts, but CI should run on the merged result.
- The timewarp-architecture host's `DomainClassModelReader` must set `DependencyPaths` before its stale-profile problem goes away. That work belongs in that repo.

I added the review disposition to `work.md` and wrote `review/disposition.md`. Both are unstaged.
