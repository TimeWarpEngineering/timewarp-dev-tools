# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 365373c712af73114f46cad6b7bdf8fe850d7b01..b9cfbb82138134cc7b678e6eb7ee88fb066e1804
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:245

Violation, constructed. The workspace load catch now excludes OperationCanceledException, but the load always passes CancellationToken.None, so any such exception there is a failure and not a requested cancellation. Trigger (constructed): a reader or loader throws OperationCanceledException or TaskCanceledException, for example from its own internal timeout. No org provider does this, and Roslyn's build-host client reports a disconnect as a plain Exception. Impact: before this change the page showed a load-failed message. Now the shared load task is cancelled, the snapshot stays null, Loading is never cleared, and the page's Open and Reload both return early while loading. This also contradicts the file's Design line that loader errors become page messages. Fix: restore the plain catch (Exception) here; the reader boundary in DiagramCatalogBuilder.ReadEntries already lets cancellation through. Recurrence: a workspace test with a reader that throws OperationCanceledException and expects a page message. Constructed trigger, recorded once; does not block.

### M2 — Severity: nit — Status: wontfix

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:272

Violation, constructed. A reader that throws before its first successful read gets a reader-error entry with no DependencyPaths, so repairing the other file does not re-read the model. Trigger (constructed): the page loads while a dependency is malformed and the reader throws because of it. No org provider is known to throw; the one that reads other files (DomainClassModelReader in timewarp-architecture) still returns readings when they are missing. Impact: the error stays until the model file is edited or Reload is pressed. A model that was drawn before keeps its dependencies and does recover. Fix: say in readme.md and the ModelReading Design region that a reader should return an error reading that lists its dependencies, because a throw on the first read names none. Recurrence: a workspace test that starts with a broken dependency. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the full diff against both card findings and the goal restatement, then traced the code it reaches: catalog build, single-file and solution re-reads, watcher queueing, debounce and folder handling, the page's load actions, and the three org providers.

RR-diagrams-07 is met. Dependency paths resolve against the repository root. Each affected model is re-read once per batch, solution diagrams redraw when their own dependencies change, and folder moves and deletes include the dependencies beneath them. Events during the initial load are queued because dependencies are not known yet.

RR-diagrams-11 is met. Readings are materialized inside the guard, so an iterator that fails part way is caught. Drawings from an earlier read stay visible and stale with their dependencies, other readers continue, and the must-not-throw rule is gone from both contracts and the readme.

Cancellation passes through the reader boundary as the card requires. The extra filter on the outer workspace catch was not needed and is recorded as M1.

The new tests cover a watcher-driven dependency edit, retained drawings, recovery through the builder, failures of both reader kinds, and cancellation. A solution reader with declared dependencies is not tested. No check was weakened or silenced. The recorded results cover the change. Conclusion: approve with two wontfix nits on constructed triggers.
