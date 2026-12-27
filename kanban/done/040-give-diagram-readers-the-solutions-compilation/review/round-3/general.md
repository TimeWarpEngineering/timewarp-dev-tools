# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 75801fb1acc77285e25654d114e2bfd0dde25dd7..4c22bc9e2ecc94467f6fe8479aa059b840c2ae9a
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:147

Violation, fixed. Live reload left a model that depends on another file wrong after that file changed, and a multi-file save could bind it to old text. After the master merge, RereadChanges still reads all changed files and updates every retained compilation before any reader runs. It then re-reads the changed files, the models that declared a changed dependency, and the known models in changed compilations. DiagramWorkspace passes the whole debounced batch in one call. The model-first batch test and the helper-only edit test are kept in diagram-catalog.compilation.cs.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:397

Violation, fixed. Edits in a referenced project never reached the compilation a reader gets. UpdateCompilation updates referenced compilations first and replaces each changed reference, with one shared result per compilation. The merge left this method unchanged, and ReferencedHelper_Should_UpdateAcrossDeletionAndRestore still covers it.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:419

Opportunity, fixed. A deleted and restored file lost its project until a manual Reload. A deleted file's tree is replaced with empty text, so its path stays known and the restored text binds again. The merge extends this to folder moves: DiagramWorkspace adds the compiled files under a moved folder to the batch, and HelperFolderRename_Should_RefreshTheCompilationAcrossMoveAndRestore covers it.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:187

Violation, constructed. After a live edit, a model file linked into two retained projects can be read from the second project, although the Design region and readme say the first owning project is used. Trigger (constructed): projects A and B both compile model z.cs, and B also owns a model of its own that sorts first, so B is retained first and sources.TryAdd takes z.cs from B. Round 2 found no org repo with that layout. Impact: the model binds to the other project's types until Reload. Fix: retain each model file's owning project with its compilation and take the source from that owner. Recurrence: a catalog test with a linked model and a second project that has its own model. Wontfix rationale: constructed trigger, recorded once; does not block. The merge did not change this behavior.

## Reviewer notes

Reviewed the delta since round 2 (5c7276e..4c22bc9): the conflict resolution in merge 2b242fe, the resulting difference from merged master 75801fb, and the kitchen commits after it. Read the merged catalog builder, workspace, folder scan, reader contract, SourceFile, readme and compilation tests.

Traced batch order, declared dependencies, unreadable, deleted and restored files, folder moves, reader exceptions, solution redraws and events queued during the first load. Found no new defect. Master's reread tests are unchanged, and all three of this task's earlier tests survive in the new file with a fourth for folder moves.

A helper file moved to a new path inside a project still needs Reload, because project membership changes. The readme states that limit, so it is not a finding.

The recorded results cover the merged code, and only kitchen files changed after it. The restatement matches the task, so there is no misread to record.

Checked PR #38. Its CI build error is in the State inspector code on master, which this task does not touch, and master's own run fails with the same error. A read-only merge check shows that 4c22bc9 merges cleanly with current master. No build, test, audit or targeted code check was run.
