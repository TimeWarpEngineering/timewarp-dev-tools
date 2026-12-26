# List the right types and projects in the map, and give each one a link that opens it

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-explorer-core-01:** Each C# `extension` block is listed as a type of its own.
- [x] **RR-explorer-core-02:** Of two handwritten types with the same full name, only one has a working link.
- [x] **RR-explorer-core-04:** A multi-targeted project shows a target framework in its name and URL.

## What to do

The first of two types with the same name keeps its link, so no working link changes. Links to multi-targeted projects do
  change, because the framework leaves the name.

## Findings

### RR-explorer-core-01

- **Where:** `P-repo-explorer/map/repository-map-builder.cs:259-268,320-330`
- **Fix:** skip `ExtensionBlockDeclarationSyntax` in `DeclarationsAsync`.

### RR-explorer-core-02

- **Where:** `P-repo-explorer/map/repository-map-builder.cs:389-395`;
  `P-repo-explorer/map/node-route.cs:180-191`
- **Fix:** give a later handwritten type its own slug too, for example `{slug}-2`. The first type keeps its
  link, so no link that works today moves. `TypeMap.Anchor` already carries a unique suffix like this, so
  one unique id could replace both `Anchor` and `RouteSlug`.

### RR-explorer-core-04

- **Where:** `P-repo-explorer/map/repository-map-builder.cs:60-67,251`
- **Fix:** use the project file's name without its extension when the project has a file path. The path is
  already the unique key.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T14 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
