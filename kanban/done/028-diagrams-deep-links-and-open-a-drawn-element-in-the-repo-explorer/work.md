# Task 028 work

## Goal (implementer restatement)

Goal: give a diagram and a drawn element a URL, and turn an element into a link to the Repo Explorer's type page.

- A diagram has a URL under `/diagrams` built from its kind slug and a slug of its relative path and name, in the style of the Repo Explorer's `NodeRoute`.
- Selecting a diagram updates the URL; a cold load, Back and Forward select it.
- An element may be named in the URL, and a cold load highlights and scrolls it into the viewport.
- An unknown or stale URL shows the page with a plain "not found in this repository" note, not an error.
- The repository stays out of the URL, as in the Repo Explorer.
- A drawn element keeps click-to-copy and gains "Open in Repo Explorer" when the element resolves to exactly one mapped type.
- Resolution is domain-neutral: by the element's name against `RepositoryMap` types, preferring a type declared in the same folder as the model file, then the same project. No match or more than one match shows no link; the page never guesses.
- The link is built from `NodeRoute` and is shown only when the Repo Explorer plugin is registered in the host and its map is loaded. A host with Diagrams and no Repo Explorer behaves as today.
- The source pane's file heading links the same way when the file has mapped types.
- No Ramani, Muundo or other domain reference in this repository (RFC 017). Use the test providers under `tests/timewarp-dev-tools-diagrams-test-providers`.
- No version bump and no release.
- Acceptance: selecting a diagram changes the URL, and a cold load, Back and Forward restore the selection.
- Acceptance: a URL that names an element highlights it and brings it into view.
- Acceptance: an unknown diagram URL shows the not-found note and the sidebar still works.
- Acceptance: an element with exactly one matching type shows "Open in Repo Explorer" and the link opens that type's pane; an element with none or several shows no link.
- Acceptance: with the Repo Explorer not registered, no link is drawn and nothing throws.
- Acceptance: bUnit tests for the URL round trip and the resolution rule (one, none, several, same-folder preference); Playwright test for cold link, Back, and following an element to the Repo Explorer.
- Acceptance: evidence screenshots in both themes.
- Acceptance: `./bin/dev build` green and existing runfiles pass.

## Review

- Round 1: Blocked — open M1, M2; fix pass 1 fixed M1 and M2 (see Results).
- Round 2: Done
- Round 3: Done
## Notes

- URL shapes (`DiagramRoute`): `/diagrams/{kind}/{diagram}` and `/diagrams/{kind}/{diagram}/elements/{element}`.
  `{diagram}` is `NodeRoute.Slug` of the relative path without its extension, a `/`, and the model
  name (`source/door-model/door-machine.cs` + `door` → `source-door-model-door-machine-door`); a
  solution diagram (no file) is the slug of its name. Segments are escaped when built and unescaped,
  then slugged, when matched. The empty sub-path keeps today's default selection.
- History: a sidebar click pushes a history entry (Back returns to the previous diagram); an element
  click replaces the entry, so clicking through a drawing does not fill the history.
- Resolution tiers (`DiagramTypeLink.ForElement`): a type with a handwritten declaration in the model
  file's folder, then a type of the model file's project, then any type in the repository. The first
  tier that holds any candidate decides, and two or more candidates there is no link. Type names are
  matched by simple name (after the last dot, type parameters dropped), ordinally.
- The source pane's heading links to the first type (by line) the file declares (`ForFile`). The
  spec says "links the same way when the file has mapped types"; every type in the file is in that
  file, so taking the first one is not a guess between namesakes.
- Links need the Repo Explorer's map of the same repository the catalog draws (roots compared). The
  page starts the Repo Explorer load (`RepositoryExplorer.GetAsync`, shared with its page) once it is
  interactive, only when the host registers the Repo Explorer plugin; the link appears when the map is in.
- `DiagramsState.RepositoryMap` is `[CloneShared]`: TimeWarp.State's clone generator cannot inspect
  `RepositoryMap` through the Repo Explorer's reference assembly, and the map is immutable.
- The line-cap audit failed on `diagrams-viewport.js` (520 lines); the exports and clipboard moved to
  `wwwroot/diagrams-export.js`, which the viewport module imports.
- Fixture: `sample-repository` gains `door-parts.cs` (Door, Lock, SmartLock in the class model's
  folder) and `door-finishes.cs` (two `Finish` enums), so the page and browser tests see one, none and
  several matches on real declarations.

## Results

The Diagrams page now has deep links. Each diagram has a URL under `/diagrams` made from its kind and
a slug of its file path and name, and a drawn element adds `/elements/{name}`. Picking a diagram in the
sidebar puts it in the address bar, so a cold load, Back and Forward select it. Clicking a drawn
element still copies its reference, and now also puts the element in the URL. A link to an element
outlines it in the drawing and pans it into view if it is outside the stage. An unknown or stale link
shows a plain "was not found in this repository" note, and the sidebar keeps working. When the host
also registers the Repo Explorer and it maps the same repository, the selected element gets an "Open
in Repo Explorer" link to its type's pane. That happens only when exactly one mapped type has the
element's name, preferring the model file's folder and then its project. The source pane's file
heading links to the file's first declared type the same way. A host without the Repo Explorer draws
no links and loads nothing extra. No domain reference, no version bump. The fixture gains a few plain
types, the viewport script's exports moved to `diagrams-export.js` to meet the 500-line cap, and the
package readme documents the links.

### How to validate

Smoke: `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.browser.cs` (starts the
Diagrams test host on the sample fixture with both plugins). Expect 5 passed: a cold
`/diagrams/class-model/source-door-model-door-class-model-door-parts/elements/lock` outlines Lock
inside the stage and shows Open in Repo Explorer → `/repo-explorer/types/door-parts-lock`. A sidebar
click changes the URL and Back/Forward restore the selection. Clicking the Lock box puts
`/elements/lock` in the URL, and following the link opens the Lock type pane, with Back returning to
the element. `/diagrams/class-model/no-such-model` shows the not-found note, and a sidebar click still
selects a diagram. Back to the unknown link after hiding the list shows Show list, which brings the
sidebar back (the browser file). Open on the current repository from door-parts returns to `/diagrams` with
door selected, as a cold load of `/diagrams` shows (`diagrams-deep-links.render.cs`, 12 passed).

Expect, in a host with both plugins (`tests/timewarp-dev-tools-diagrams-test-host` with
`Diagrams__RepositoryRoot` and `RepoExplorer__RepositoryRoot` set to a restored copy of the fixture):
Door, Lock and SmartLock link; Finish (two types) and the door machine's states (no type) do not.
Show source turns `source/door-model/door-class-model.cs` into a link to `types/door-doorclassmodel`.
With only `RepoExplorer__RepositoryRoot` empty (the existing `diagrams-host.browser.cs` set-up) no link appears.

Gates (run on this tree):

- `./bin/dev build`: green, 0 errors (rerun after the script split: green).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-route.match.cs`: 14 passed (new).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.render.cs`: 10 passed (new).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.browser.cs`: 4 passed (new; run again after the script split: 4 passed).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs`: 18 passed (covers the changed page).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs`: 5 passed (covers the changed page).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.build.cs`: 5 passed (fixture change).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.reread.cs`: 4 passed (fixture change).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-host.browser.cs`: 7 passed (covers the viewport script; run again after the split: 7 passed).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-layout.browser.cs`: 3 passed (covers the page layout and script).
- `ganda repo audit --fix`: first run failed `source-file-line-cap` on `diagrams-viewport.js` (520 lines); after the split, 47 passed, 0 failed, 0 warnings, nothing changed by `--fix`.
- `./bin/dev test` has no `files` parameter, so each file ran with `dotnet run --file`, one after another. The full suite runs in CI.

Evidence (from `diagrams-deep-links.browser.cs` with `DIAGRAMS_EVIDENCE_DIRECTORY` set; see `evidence/readme.md`):

- [evidence/diagrams-class-model-source-door-model-door-class-model-door-parts-elements-lock.png](evidence/diagrams-class-model-source-door-model-door-class-model-door-parts-elements-lock.png): element link, light
- [evidence/diagrams-class-model-source-door-model-door-class-model-door-parts-elements-lock-dark.png](evidence/diagrams-class-model-source-door-model-door-class-model-door-parts-elements-lock-dark.png): element link, dark
- [evidence/diagrams-class-model-no-such-model.png](evidence/diagrams-class-model-no-such-model.png): not-found note, light
- [evidence/diagrams-class-model-no-such-model-dark.png](evidence/diagrams-class-model-no-such-model-dark.png): not-found note, dark

### Fix pass 1 (review round 1)

- M1 fixed: with the list hidden and no diagram selected (a link that names none, reached by Back),
  the page draws the Show list button on its own under the not-found note
  (`DiagramsPage.razor`, the button is one `ToggleListButton` fragment shared with the diagram heading).
  Regression: `BackToUnknownLinkWithTheListHidden_Should_KeepShowList` in both
  `diagrams-deep-links.render.cs` and `diagrams-deep-links.browser.cs`.
- M2 fixed: `OpenRepository` clears `SelectedId` with `RouteSubPath`, so `Adopt` picks the default
  diagram and the bare `/diagrams` the page navigates to matches a cold load of it. Regression:
  `OpenFromANonDefaultSelection_Should_ShowTheBareUrlAndTheDefaultDiagram` in `diagrams-deep-links.render.cs`.
- Both bUnit regressions were run against the tree with each fix backed out: both failed (Show list
  not found; door-parts still selected after Open), then passed with the fixes.
- M3 stays wontfix (constructed trigger).

Gates (fix pass 1, run on this tree):

- `./bin/dev build`: green, 0 warnings, 0 errors (first run failed TWA0053 on two test comments outside a region; removed, rerun green).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.render.cs`: 12 passed (2 new).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.browser.cs`: 5 passed (1 new), with `DIAGRAMS_EVIDENCE_DIRECTORY` set; evidence refreshed.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs`: 5 passed (covers the changed page).
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs`: exit 0, no failures (covers the changed page).
- `ganda repo audit --fix`: 47 passed, 0 failed, 0 warnings; nothing changed by `--fix`.

Evidence added: [evidence/diagrams-class-model-no-such-model-list-hidden.png](evidence/diagrams-class-model-no-such-model-list-hidden.png): Back to the unknown link with the list hidden, Show list stands alone (M1).

### Fix pass 3 (CI red, run 50584378522)

- CI failed `Selection_Should_SwapTheViewportDiagram` (`diagrams-plugin.render.cs:228`): after a
  click on door-parts the page still showed door. Cause: on a cold load of `/diagrams` the page
  follows the empty sub-path for the first time in `OnParametersSetAsync`, after the catalog from
  `LoadRepository` is already on screen. On a slow runner the sidebar click landed before that first
  `FollowRoute("")`, and `ApplyRoute` then reset the selection to the default diagram. The same race
  can hit a fast user on a slow load.
- Fixed in `DiagramsState.ApplyRoute` (`diagrams-state.cs`): following the empty sub-path keeps a
  selection still in the catalog when the route before it was empty or null too. Coming back to the
  empty sub-path from a named diagram (Back, a bare URL, `BareUrl_Should_ShowTheDefaultSelection`) still
  shows the default diagram. Open clears the selection first, so it still lands on the default diagram.
- No deterministic regression test: the failure needs the click to land between the catalog render
  and the first follow, which bUnit does not let a test order. The two files that cover the page pass.

Gates (fix pass 3, run on this tree):

- `./bin/dev build`: green, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs`: 13 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-deep-links.render.cs`: 12 passed.
- `ganda repo audit --fix`: 47 passed, 0 failed, 0 warnings; nothing changed by `--fix`.

### Review round 1

General review at effort 3 on `148df6ff0be595e5ead27461aa4e576c3f2015ba` requires a fix pass.
Two bugs remain open. M1 covers recovering the hidden sidebar on Back to a missing diagram.
M2 covers restoring the default selection when Open returns to the bare URL.
One nit (M3) is wontfix because a nested type inside a generic outer type is a constructed
trigger in the reviewed fixtures. No suggestions or fixed findings. The restatement matches
the task. Reviewed the recorded gates and the Lock screenshot without rerunning gates.
See [framework](review/review-framework.md), [merged review](review/round-1/merged.md)
and [verdict](review/round-1/verdict.json).

### Review round 2

After two general reviews (efforts 3 and 2), the disposition is **accepted-exceptions**.
Both bugs are fixed, with no open findings or suggestions. M1 retains Show list under
the missing-diagram message. M2 clears the selection before adopting the catalog so
Open and a cold load of `/diagrams` agree. The one nit, M3, remains wontfix because
the nested generic type case is a constructed trigger absent from the reviewed fixtures.
The restatement matches the task. Reviewed the recorded regression results and the Lock
and hidden-list screenshots without rerunning gates.
See [framework](review/review-framework.md), [merged review](review/round-2/merged.md)
and [verdict](review/round-2/verdict.json).

### Review round 3

General review at effort 1 on `a63fb5aa0c03af620c50b4bbe13d61a16b7a7e3a` retains
**accepted-exceptions**. M1 and M2 remain fixed. M3 remains wontfix because the nested
generic type case has no trigger in the reviewed fixtures. No findings are open.
The restatement matches the task. The first empty route now preserves a valid early
sidebar selection. Back from a named route and Open still restore the default.
The recorded build, 25 render tests and audit passed. The tests do not force the
timing of the original CI failure. Reviewed the Lock screenshot and recorded gates
without rerunning them. See [round 3](review/round-3/merged.md).

## Checklist additions

- None.

## Refactor proposal

- `DiagramsState.Navigate` and `RepoExplorerState.NavigateToNode` are the same guarded
  `NavigationManager.NavigateTo`; if a third plugin needs one, a shared helper in the abstractions
  package would remove the copy.

## Spec corrections

- None.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 10b050c2-43c3-46d7-9148-84412936f898, max-turns 500, Done — 2026-12-20T05:00:20Z

- Round 1 general reviewer, Codex, effort 3, uncapped. Read-only mapping helper used for Repo Explorer resolution.
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 200), artifacts verdict.json — 2026-12-20T05:02:20Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 968da7a6-6dd4-4fd9-a530-ef79235066bb, max-turns 500, Done — 2026-12-20T05:07:16Z
- Round 2 general reviewer, Codex, effort 2, uncapped. A read-only helper checked the task and validation record.
- Implement oracle: implement-fix-3 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 77b66147-38f4-4e9b-9e8d-563f332fe81a, max-turns 500, Done — 2026-12-20T05:23:36Z
- Round 3 general reviewer, Codex, effort 1, uncapped. A read-only helper inspected the delta since round 2.
