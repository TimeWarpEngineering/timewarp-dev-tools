# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 75801fb1acc77285e25654d114e2bfd0dde25dd7..4c22bc9e2ecc94467f6fe8479aa059b840c2ae9a
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:147

Violation, fixed. Live reload left a model that depends on another file wrong after that file changed, and a multi-file save could bind it to old text. After the master merge, RereadChanges still reads all changed files and updates every retained compilation before any reader runs. It then re-reads the changed files, the models that declared a changed dependency, and the known models in changed compilations. DiagramWorkspace passes the whole debounced batch in one call. The model-first batch test and the helper-only edit test are kept in diagram-catalog.compilation.cs.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:397

Violation, fixed. Edits in a referenced project never reached the compilation a reader gets. UpdateCompilation updates referenced compilations first and replaces each changed reference, with one shared result per compilation. The merge left this method unchanged, and ReferencedHelper_Should_UpdateAcrossDeletionAndRestore still covers it.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:419

Opportunity, fixed. A deleted and restored file lost its project until a manual Reload. A deleted file's tree is replaced with empty text, so its path stays known and the restored text binds again. The merge extends this to folder moves: DiagramWorkspace adds the compiled files under a moved folder to the batch, and HelperFolderRename_Should_RefreshTheCompilationAcrossMoveAndRestore covers it.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:187

Violation, constructed. After a live edit, a model file linked into two retained projects can be read from the second project, although the Design region and readme say the first owning project is used. Trigger (constructed): projects A and B both compile model z.cs, and B also owns a model of its own that sorts first, so B is retained first and sources.TryAdd takes z.cs from B. Round 2 found no org repo with that layout. Impact: the model binds to the other project's types until Reload. Fix: retain each model file's owning project with its compilation and take the source from that owner. Recurrence: a catalog test with a linked model and a second project that has its own model. Wontfix rationale: constructed trigger, recorded once; does not block. The merge did not change this behavior.

## Reviewer summary

Round 3 review of task 040 at 4c22bc9 covers the changes since round 2, mainly the merge of master in 2b242fe. There are no new findings, and nothing is open.

The merge keeps the intent of both sides. A batch of edits updates the retained compilations first. It then re-reads the changed files, the models that declared a changed dependency, and the known models in affected projects, once each. Master's reader error handling, solution redraws, folder scans and shared load are intact. Moving a folder now also refreshes the compiled helper files under it, and a new test covers that. Master's test files are unchanged, and this task's three earlier tests moved to diagram-catalog.compilation.cs.

M1, M2 and M3 are still fixed. M4 stays wontfix because its trigger is constructed, so the disposition is accepted-exceptions.

PR #38 cannot pass CI yet, and the cause is on master, not in this task. Pull requests #67 and #68 merged close together. #67 removed InspectorState.DetailTabDiff, but inspector-view.cs line 56 on master still uses it. Master's own CI run fails with the same CS0117 error. Master needs its own fix, then CI must run again here.

GitHub also reports PR #38 as conflicting. At the pushed commit ad6a72a the only conflict is in this task's work.md. The local commit 4c22bc9 merges cleanly with current master in a read-only check, so pushing it should clear the conflict.

I ran no build, test or audit. The recorded results cover the merged code: a clean build and 65 tests in 7 files at 2b242fe. The implementer's restatement matches the task. I added round 3 to the Review section of work.md and left it unstaged.

Follow-up: Ramani still has to adopt SourceFile.Compilation before its machines draw.
