# Repo Explorer: link a type and a slice to their diagrams

## Description

Card `028` gives a diagram and a drawn element a URL and links an element to its type. The other
direction is missing: the Repo Explorer's type pane and slice pane do not say that a model draws
this type, or that this slice's folder declares models. In `timewarp-architecture` a model file
sits in its `features/<slice>/` folder beside the entity's handwritten partials, so the slice is
where a person expects to find its diagram.

The Repo Explorer has no way for another plugin to add to a pane, and it must not reference the
Diagrams plugin (Diagrams already references the Repo Explorer for its loader). This card adds a
small domain-neutral contribution contract and has Diagrams implement it.

## Requirements

- A contract in `TimeWarp.DevTools.Abstractions` lets a plugin contribute related links for a
  repository node: given a type (full name, declaring file) or a folder, return zero or more links
  (label, kind, href). Abstractions keeps referencing no `TimeWarp.*` assembly.
- The Repo Explorer's type pane and slice pane show a "Diagrams" group from the registered
  contributors. With none registered, or none returned, the group is absent.
- Diagrams implements the contract. For a type it returns each diagram with an element that
  resolves to that type by `028`'s rule, as a link to that element. For a slice it returns each
  diagram whose model file is in the slice's folder.
- A contributor is asked only for the node being shown, and a slow or failing contributor does not
  block or break the pane: the group shows a short failure note.
- Links survive a live reload of either plugin without a page refresh.
- No domain reference in this repository. No version bump and no release.

## Acceptance criteria

- [x] The contract is in Abstractions and `dev-tools-contract.references.cs` still passes.
- [x] A type drawn by a diagram shows a Diagrams link that opens the diagram with the element highlighted.
- [x] A slice whose folder declares models lists those diagrams.
- [x] A type and a slice with no diagrams show no Diagrams group, and so does a host without the Diagrams plugin.
- [x] A throwing contributor shows the failure note and the rest of the pane renders.
- [x] bUnit tests with a fake contributor; Playwright test for type to diagram and back.
- [x] Evidence screenshots in both themes.
- [ ] `./bin/dev build` green and existing runfiles pass.

## Checklist

- [x] Contribution contract in Abstractions
- [x] Diagrams group in the type and slice panes
- [x] Diagrams contributor
- [x] Tests and evidence

## Depends on

- 028

## Session

- Created: 99da3f98-a2c8-4a63-9125-bcfdb5e8f32a (2026-12-20)

## Notes

- Showing the drawing itself inside the Repo Explorer pane (inline, with the type highlighted) was
  considered and left out. Links first; an inline drawing is a later card if the links prove which
  pane people use.
- Card `030` also edits `RepoExplorerDetail.razor`. Do not run the two in parallel.
