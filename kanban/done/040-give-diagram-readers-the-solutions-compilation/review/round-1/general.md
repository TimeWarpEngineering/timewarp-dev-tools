# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: dd4966184dc67bc1be308827a71239b1f12c37d0..f0f9110f25357309941414485dbff3eb002ead83
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:118

Violation. Live reload leaves a model that depends on another file wrong after that file changes. Reread updates the retained compilation but only calls ReadModels for the edited file, and DiagramWorkspace.Reread (diagram-workspace.cs:325-328) handles a debounced batch one path at a time in ordinal order. Trigger (produced), two forms. (a) One save, rename refactor or git switch changes door-machine.cs and guards.cs together: door-machine.cs sorts first and binds against the old guards.cs, then guards.cs updates the compilation and the machine is never read again. (b) The author saves the machine naming Guards.Close, then adds Close to guards.cs. In timewarp-ganda, task-machine-definition.cs sorts before task-state.cs, which declares the states it names. Impact: a valid model shows false errors and a stale drawing, or keeps an outdated one, until the model file is saved again or the user clicks Reload. This matters now because readings depend on other files. The new test hides it by re-reading the helper before the machine. Fix: apply every changed path to the compilations first, then read the changed files plus the files of existing model entries whose compilation changed, keeping the stale-drawing rules. Update the Design regions and the readme sentence that says only the edited file is redrawn. Recurrence: add tests for a batch where the model path sorts before the helper, and for a helper-only edit that must re-read the model.

### M2 — Severity: bug — Status: open

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:246

Violation. Edits in a referenced project never reach the compilation a reader gets. UpdateCompilations only replaces a tree in a compilation that directly contains the file. A Roslyn workspace compilation holds a project reference as a reference to that project's own compilation snapshot, which is not replaced, and a referenced project with no marker file is not retained at all. Trigger (produced): timewarp-architecture tests/container-apps/web/web-domain-tests/domain-model/widgets-model.cs applies DomainProfile, which is declared in the referenced web-domain project. Edit domain-profile-model.cs, then save widgets-model.cs. Impact: the model still binds to the old profile, so a new or renamed member reports a false error until Reload. The readme does not state this limit. Fix: propagate the edit to dependent compilations. One way is to retain the immutable Solution snapshot, apply the new document text to it and take the project compilation from that, which also covers linked files; check that the snapshot works after the workspace is disposed. The other is to retain the referenced compilations and replace the references in their dependents. Recurrence: add a catalog test with two projects and a project reference that edits the helper in the referenced project and then re-reads the model. The test's FolderRepositoryLoader adds no project references today.

### M3 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:256

Opportunity. A file that is deleted and then restored loses its project until a manual Reload. The delete branch calls RemoveSyntaxTrees, and the tree's path is the only record of which project owns the file, so the later re-read finds no tree and falls back to a SourceFile with no Compilation. Trigger (produced): git switch to a branch without the file and back while the host runs, with the two events in separate debounce windows. Impact: a restored model file is read as syntax only and its cross-file methods stop resolving; a restored helper stays missing for every model that names it. The readme sends project membership changes to Reload, but here membership has not changed. Fix: on delete, replace the tree with empty text instead of removing it. Its declarations disappear, the path stays known, and the separate delete branch goes away. If M2 is fixed by retaining the Solution, keep the document there with empty text. Recurrence: add a test that deletes the helper, re-reads, restores it, re-reads, and expects the method to bind.

## Reviewer notes

Reviewed the full product diff (catalog builder, catalog record, SourceFile, the reader interface notes, the readme and the re-read test), plus DiagramWorkspace, which drives live reload, DiagramsState, which clones the catalog, and the originating Ramani card 051.

The load path is correct. Only projects with a marker file are compiled, disk text replaces the workspace text when they differ, and the tree handed to a reader belongs to the compilation handed with it. Parsing now uses the project's own options, and files outside the loaded projects still fall back to syntax only. An unreadable file leaves the compilation alone and keeps the last drawing. Sharing the compilations by reference across state clones is safe because they are immutable.

The problems are in live reload. Readings now depend on other files, but the re-read still treats each file as independent (M1), does not follow project references (M2), and forgets the owner of a deleted file (M3).

The recorded validation covers the load path and a helper-then-model edit in one project. It does not cover the orders and project layouts in the findings. The implementer's goal restatement matches the card, and the need for Ramani to adopt the contract separately is recorded. No targeted command was run; the findings rest on reading the code and on model files in timewarp-ganda and timewarp-architecture.
