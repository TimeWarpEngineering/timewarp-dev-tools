# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: f0f9110f25357309941414485dbff3eb002ead83..5c7276e3996a4f01d9809e356a11145c41f33aaf
- Round: 2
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
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:112

Violation, fixed. Live reload left a model that depends on another file wrong after that file changed, and a multi-file save could bind it to old text. RereadBatch now reads all changed files, updates every retained compilation, and only then reads the changed files plus the existing models in changed compilations. DiagramWorkspace passes the whole debounced batch in one call. The tests cover a batch with the model path first and a helper-only edit that repairs an unresolved model. The Design regions and readme match.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:283

Violation, fixed. Edits in a referenced project never reached the compilation a reader gets. UpdateCompilation now updates referenced compilations first and replaces each changed reference, keeping its aliases and embed setting. A map shares one updated compilation across all dependents, so the direct and transitive references to a project stay the same instance. ReferencedHelper_Should_UpdateAcrossDeletionAndRestore covers it with two projects and a project reference.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:309

Opportunity, fixed. A deleted and restored file lost its project until a manual Reload. A deleted file's tree is now replaced with empty text instead of being removed, so its path stays known and the restored text binds again. An unreadable file keeps its last tree. The same two-project test covers delete and restore of a helper.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:143

Violation, constructed. After a live edit, a model file linked into two retained projects can be read from the second project, although the Design region and readme say the first owning project is used. Trigger (constructed): projects A and B both compile model z.cs, and B also owns a model of its own. If B's own model sorts first, B is retained first and sources.TryAdd takes z.cs from B when it is edited. A helper edit that changes only B also re-reads z.cs from B. The linked -model.cs files in timewarp-architecture and timewarp-dev-tools-app (web-domain and web-infrastructure) do not trigger it, because I found no model file under their container apps that only one of the two projects compiles. Impact: the model binds to the other project's types until Reload. Fix: retain each model file's owning project with its compilation and take the source from that owner. Recurrence: a catalog test with a linked model and a second project that has its own model. Wontfix rationale: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 2 review of task 040 at 5c7276e, covering the fix delta since round 1. M1, M2 and M3 are fixed and nothing is open.

RereadBatch now applies every changed file to the retained compilations before any reader runs. It then re-reads the changed files plus every existing model in a project whose compilation changed. Edits in a referenced project are carried into its dependents. A deleted file keeps an empty tree, so restoring it binds again without a Reload. New tests cover the model-first batch, the helper-only edit, and delete and restore in a referenced project.

I recorded one new nit, M4, as wontfix: a linked model file can be read from its second project after a live edit. It needs a project layout I did not find in the org repos I checked, so the disposition is accepted-exceptions.

I ran no build, test or audit. The findings come from reading the code. The implementer recorded all 7 reread tests passing in fix pass 2. The 5 catalog build tests were recorded only for the initial pass, so CI is the check for those after the fix. The restatement matches the task, so there is no misread to record. I updated the Review section of work.md and left it unstaged.

Follow-ups: Ramani still has to adopt SourceFile.Compilation before its machines draw. The branch is 12 commits behind master.
