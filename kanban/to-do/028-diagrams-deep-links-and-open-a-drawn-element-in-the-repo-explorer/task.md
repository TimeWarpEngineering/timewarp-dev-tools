# Diagrams: deep links and open a drawn element in the Repo Explorer

## Description

The Diagrams page draws a repository's models (Ramani class models, state machines, use cases, and
others, through provider packages) but it is cut off from the source it describes. The selected
diagram is in-memory `TimeWarp.State` only, so a diagram has no URL: `DiagramsPage.razor` does not
read `DevToolsPluginContext.SubPath`. Clicking a drawn element only copies `path:line — name` to
the clipboard (`DiagramReferences.Format`, `ModelReading.Elements`).

`timewarp-architecture` now holds 13 Ramani class models whose classes are the repository's
entities. The person looking at the `AgentHumanLink` box wants to open that type, and wants to send
someone a link to the diagram. This card gives a diagram and an element a URL and turns an element
into a link to the Repo Explorer's type page.

## Requirements

- A diagram has a URL under `/diagrams` built from its kind slug and a slug of its relative path
  and name, in the style of the Repo Explorer's `NodeRoute`. Selecting a diagram updates the URL;
  a cold load, Back and Forward select it. An element may be named in the URL, and a cold load
  highlights and scrolls it into the viewport.
- An unknown or stale URL shows the page with a plain "not found in this repository" note, not an
  error. The repository stays out of the URL, as in the Repo Explorer.
- A drawn element keeps click-to-copy and gains "Open in Repo Explorer" when the element resolves
  to exactly one mapped type. Resolution is domain-neutral: by the element's name against
  `RepositoryMap` types, preferring a type declared in the same folder as the model file, then the
  same project. No match or more than one match shows no link; the page never guesses.
- The link is built from `NodeRoute` and is shown only when the Repo Explorer plugin is registered
  in the host and its map is loaded. A host with Diagrams and no Repo Explorer behaves as today.
- The source pane's file heading links the same way when the file has mapped types.
- No Ramani, Muundo or other domain reference in this repository (RFC 017). Use the test providers
  under `tests/timewarp-dev-tools-diagrams-test-providers`.
- No version bump and no release.

## Acceptance criteria

- [ ] Selecting a diagram changes the URL, and a cold load, Back and Forward restore the selection.
- [ ] A URL that names an element highlights it and brings it into view.
- [ ] An unknown diagram URL shows the not-found note and the sidebar still works.
- [ ] An element with exactly one matching type shows "Open in Repo Explorer" and the link opens that type's pane; an element with none or several shows no link.
- [ ] With the Repo Explorer not registered, no link is drawn and nothing throws.
- [ ] bUnit tests for the URL round trip and the resolution rule (one, none, several, same-folder preference); Playwright test for cold link, Back, and following an element to the Repo Explorer.
- [ ] Evidence screenshots in both themes.
- [ ] `./bin/dev build` green and existing runfiles pass.

## Checklist

- [ ] Diagram and element URLs
- [ ] Element to type resolution
- [ ] Open in Repo Explorer link
- [ ] Tests and evidence

## Session

- Created: 99da3f98-a2c8-4a63-9125-bcfdb5e8f32a (2026-12-20)

## Notes

- Research 2026-12-20: the ganda DevTools host (`timewarp-ganda` task 837) composes Diagrams with
  `AddRamaniDiagrams()`. Pointed at `timewarp-architecture` it lists 18 diagrams. It does not add
  the Repo Explorer today, so the link appears there only after that host adds it.
- `timewarp-ramani` task 051 fixes why those class models do not draw yet. This card does not wait
  on it: the test providers draw class models.
- Card `029` adds the reverse links and depends on this card's URLs.
