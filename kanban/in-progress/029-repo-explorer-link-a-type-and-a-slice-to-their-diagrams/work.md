# Work: Repo Explorer: link a type and a slice to their diagrams

## Goal (implementer restatement)

Goal: the Repo Explorer's type pane and slice pane link to the diagrams that draw that type or that
the slice's folder declares, through a small domain-neutral contribution contract that Diagrams
implements, so the Repo Explorer never references the Diagrams plugin.

- A contract in `TimeWarp.DevTools.Abstractions` lets a plugin contribute related links for a repository node: given a type (full name, declaring file) or a folder, return zero or more links (label, kind, href).
- Abstractions keeps referencing no `TimeWarp.*` assembly.
- The Repo Explorer's type pane and slice pane show a "Diagrams" group from the registered contributors.
- With none registered, or none returned, the group is absent.
- Diagrams implements the contract. For a type it returns each diagram with an element that resolves to that type by `028`'s rule, as a link to that element.
- For a slice it returns each diagram whose model file is in the slice's folder.
- A contributor is asked only for the node being shown.
- A slow or failing contributor does not block or break the pane: the group shows a short failure note.
- Links survive a live reload of either plugin without a page refresh.
- No domain reference in this repository. No version bump and no release.
- Acceptance: the contract is in Abstractions and `dev-tools-contract.references.cs` still passes.
- Acceptance: a type drawn by a diagram shows a Diagrams link that opens the diagram with the element highlighted.
- Acceptance: a slice whose folder declares models lists those diagrams.
- Acceptance: a type and a slice with no diagrams show no Diagrams group, and so does a host without the Diagrams plugin.
- Acceptance: a throwing contributor shows the failure note and the rest of the pane renders.
- Acceptance: bUnit tests with a fake contributor; Playwright test for type to diagram and back.
- Acceptance: evidence screenshots in both themes.
- Acceptance: `./bin/dev build` green and existing runfiles pass.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

- Design: the Repo Explorer asks contributors through TimeWarp.State actions, so the pane stays
  presentational. `RepoExplorerPage` builds the request (`RelatedNode.RequestFor`) for the type or
  slice on screen once a follow, reload or open settles, and dispatches `LoadRelatedLinks` (or
  `ClearRelatedLinks` for any other pane). The prerender asks nothing. The handler asks every
  contributor at once with a per-contributor time-out (`RepoExplorer:RelatedLinksTimeoutMilliseconds`,
  5000 by default) and a generation counter that drops a late answer for a node the page left.
- A slice is a namespace, so its "folder" is the set of folders that hold its types' handwritten
  declarations. A diagram is listed when its model file's folder is one of them, exactly, the same
  folder test as 028's first tier.
- A type is named by full name plus declaring file (first handwritten declaration), so a namesake in
  another project is never offered a link.
- Links whose Href is not site-relative (`javascript:`, `//host`, `https://`) are dropped.
- Diagrams raises `LinksChanged` on `CatalogChanged` (live reload) and when a catalog load it awaited
  finishes after being asked, so the time-out note on a cold first load is replaced by the links.

## Spec corrections

- Original: "given a type (full name, declaring file) or a folder". Change: a folder request carries
  a list of folders (`RelatedLinkRequest.Folders`). A slice is a namespace whose types can sit in
  several folders (`orders/` and `orders/pages/`), so one folder would miss models. The goal (slice
  pane lists diagrams whose model file is in the slice's folder) is unchanged; a one-folder slice
  sends one folder.

## Checklist additions

- The acceptance item "`./bin/dev build` green and existing runfiles pass" is left unticked: the
  build is green and the runfiles this change touches pass (below); the full suite runs in CI on the
  pull request.

## Results

The Repo Explorer's type and slice panes now show a "Diagrams" group that links to the diagrams
drawing that type or declared in that slice's folder. `TimeWarp.DevTools.Abstractions` gains a small
domain-neutral contract, `IRelatedLinkContributor` (`Group`, `LinksChanged`, `GetLinksAsync`) with
`RelatedLinkRequest` (a type by full name and declaring file, or a slice's folders) and `RelatedLink`
(label, kind, href); it still references no `TimeWarp.*` assembly. The Repo Explorer asks every
registered contributor about the node on screen only, through a new `LoadRelatedLinks` /
`ClearRelatedLinks` action pair, waits at most `RepoExplorer:RelatedLinksTimeoutMilliseconds` (5 s)
per contributor (the time-out covers the whole call, run off the renderer), shows a one-line note for a contributor that throws or times out while the rest of
the pane renders, drops links that are not site-relative, and asks again on a contributor's
`LinksChanged`. Diagrams registers `DiagramsRelatedLinkContributor`: for a type it links each diagram
whose element resolves to that type by 028's rule (same full name and declaring file) to the element's
deep link, which opens the diagram with the element highlighted; for a slice it links each diagram
whose model file sits in one of the slice's folders. Diagrams live reload and Repo Explorer Reload
update the links in place, and a failed Diagrams catalog load for the repository on screen shows the failure note rather than hiding the group. The Repo Explorer references no Diagrams code. No version bump, no release.

### How to validate

Smoke: `./bin/dev run` against a repository with Ramani models (or the Diagrams test host with
`RepoExplorer__RepositoryRoot` and `Diagrams__RepositoryRoot` set to a restored copy of
`tests/fixtures/diagrams/sample-repository`), open `/repo-explorer/types/door-parts-lock`, then
`/repo-explorer/projects/door-model/slices/outside-slices`.

Expect: the type pane shows a Diagrams heading with a `door-parts` link (Class Models) that opens
`/diagrams/class-model/source-door-model-door-class-model-door-parts/elements/lock` with Lock
highlighted, and its Open in Repo Explorer returns to the type; the slice pane lists `door` (State
Machines) and `door-parts` (Class Models); a type or slice with no diagram (Door.Contracts.Wood.Finish,
door-contracts' slice) shows no Diagrams heading; editing the class model so it no longer draws Lock
removes the type's link without a refresh, and restoring it brings the link back.

Gates (this tree):

- `./bin/dev build` — exit 0, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-related-links.render.cs` — 9/9 passed (new; fake contributors).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-related-links.render.cs` — 6/6 passed (new; the real Diagrams contributor, live reload, Reload).
- `RELATED_LINKS_EVIDENCE_DIRECTORY=<kitchen>/evidence dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-related-links.browser.cs` — 3/3 passed (new; Playwright type → diagram → back, slice list, live reload; both themes).
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-contract.references.cs` — 2/2 passed (contract references no TimeWarp assembly).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.render.cs` — 12/12 passed (028's links, after the Diagrams plugin's new registration).
- `ganda repo audit --fix` — exit 0, 47 passed, 0 failed, 0 warnings; it changed no file.

Fix pass 1 (review round 1, M1 and M2):

- M1: `DiagramsRelatedLinkContributor` now throws with the load's message when the catalog load for
  the repository on screen brought only a message (a loader failure, an exception), so the pane shows
  `Diagrams could not list its links: …` instead of silently dropping the group. No repository
  configured, or a failed load of another repository, still answers with no links.
- M2: `LoadRelatedLinks` invokes each contributor through `Task.Run`, so the time-out covers the
  whole invocation, including synchronous work before the contributor returns its task; that work no
  longer holds the renderer or delays the other contributors.
- `./bin/dev build` — exit 0, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-related-links.render.cs` — 10/10 passed (new: a contributor that blocks before returning its task times out with the note while the pane and the other group render).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-related-links.render.cs` — 7/7 passed (new: a failing catalog loader shows the Diagrams failure note beside the intact type and slice panes).
- `ganda repo audit --fix` — exit 0, 47 passed, 0 failed, 0 warnings; it changed no file.

Evidence (both themes, see `evidence/readme.md`):

- [evidence/repo-explorer-types-door-parts-lock.png](evidence/repo-explorer-types-door-parts-lock.png)
- [evidence/repo-explorer-types-door-parts-lock-dark.png](evidence/repo-explorer-types-door-parts-lock-dark.png)
- [evidence/repo-explorer-projects-door-model-slices-outside-slices.png](evidence/repo-explorer-projects-door-model-slices-outside-slices.png)
- [evidence/repo-explorer-projects-door-model-slices-outside-slices-dark.png](evidence/repo-explorer-projects-door-model-slices-outside-slices-dark.png)

### Review round 1

General review at effort 3 requests a fix pass for two open bugs, M1 and M2.
The Diagrams contributor hides catalog failures for the current repository, and
the timeout excludes work done before a contributor returns its task.
The restatement matches the task. The recorded build and targeted checks cover
the change. The full runfile suite remains for CI.
See [framework](review/review-framework.md) and [round 1](review/round-1/merged.md).

### Review round 2

Clean after two general reviews (effort 3 then 2). Both bugs are fixed, with zero open findings, exceptions, suggestions or nits. M1 now surfaces catalog failures for the displayed repository. M2 covers synchronous contributor work with the timeout. The recorded regression runs passed and the full runfile suite remains for CI. The Lock screenshot places the Diagrams link clearly above Declarations.

See the [framework](review/review-framework.md), [merged review](review/round-2/merged.md) and [verdict](review/round-2/verdict.json).

## Refactor proposal

- The three render-test files that drive `RepoExplorerPage` (matrix, generated, related links) each
  carry a copy of `RoutedPage` and the bUnit host set-up, and the Diagrams ones a copy of
  `FileRepositoryLoader`. A shared test-support project would remove about 150 lines per file; left
  out here to keep the change to this card.

## Session

- Round 1 general reviewer, Codex, session 01a29215-2b1c-7d11-88eb-5351933abcad, effort 3, uncapped. A read-only helper inspected the contribution and routing paths.

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 53da8cc8-28d0-42f7-b579-3c73ceff68f2, max-turns 500, Done — 2026-12-20T06:12:40Z
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 200), artifacts verdict.json — 2026-12-20T06:14:23Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 25c77d51-3a36-41d5-aec5-3560f7c8e720, max-turns 500, Done — 2026-12-20T06:17:27Z

- Round 2 general reviewer, Codex, session 01a29219-9f4d-7fd3-9f6c-e466ad6bf768, effort 2, uncapped. A read-only helper checked the validation record.
