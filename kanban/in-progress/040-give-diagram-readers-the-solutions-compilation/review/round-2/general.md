# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: f0f9110f25357309941414485dbff3eb002ead83..5c7276e3996a4f01d9809e356a11145c41f33aaf
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:112

Violation, fixed. Live reload left a model that depends on another file wrong after that file changed, and a multi-file save could bind it to old text. RereadBatch now reads all changed files, updates every retained compilation, and only then reads the changed files plus the existing models in changed compilations. DiagramWorkspace passes the whole debounced batch in one call. The tests cover a batch with the model path first and a helper-only edit that repairs an unresolved model. The Design regions and readme match.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:283

Violation, fixed. Edits in a referenced project never reached the compilation a reader gets. UpdateCompilation now updates referenced compilations first and replaces each changed reference, keeping its aliases and embed setting. A map shares one updated compilation across all dependents, so the direct and transitive references to a project stay the same instance. ReferencedHelper_Should_UpdateAcrossDeletionAndRestore covers it with two projects and a project reference.

### M3 — Severity: suggestion — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:309

Opportunity, fixed. A deleted and restored file lost its project until a manual Reload. A deleted file's tree is now replaced with empty text instead of being removed, so its path stays known and the restored text binds again. An unreadable file keeps its last tree. The same two-project test covers delete and restore of a helper.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:143

Violation, constructed. After a live edit, a model file linked into two retained projects can be read from the second project, although the Design region and readme say the first owning project is used. Trigger (constructed): projects A and B both compile model z.cs, and B also owns a model of its own. If B's own model sorts first, B is retained first and sources.TryAdd takes z.cs from B when it is edited. A helper edit that changes only B also re-reads z.cs from B. The linked -model.cs files in timewarp-architecture and timewarp-dev-tools-app (web-domain and web-infrastructure) do not trigger it, because I found no model file under their container apps that only one of the two projects compiles. Impact: the model binds to the other project's types until Reload. Fix: retain each model file's owning project with its compilation and take the source from that owner. Recurrence: a catalog test with a linked model and a second project that has its own model. Wontfix rationale: constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the delta 7de5668..5c7276e: the catalog builder, the workspace, the readme, the reread tests and work.md. Checked M1, M2 and M3 against the new code and tests, and all three are fixed. Traced update order, shared references across dependents, unreadable files, deleted and restored files, stale drawings and entry ids, and found no produced defect. Checked linked model files in timewarp-architecture, timewarp-dev-tools-app and timewarp-amuru, which left one constructed nit, M4, marked wontfix. The recorded results cover the change: 7 reread tests in fix pass 2, with the 5 catalog build tests recorded for the initial pass only. The implementer's restatement matches the task. No gates or targeted commands were run.
