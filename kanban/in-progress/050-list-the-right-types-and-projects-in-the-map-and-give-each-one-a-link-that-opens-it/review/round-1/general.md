# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5ec5ffa9eaff811214e5842a2805746105064a61..45dfe17b5f0b86007c5d57107c611aa2149b3385
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-dev-tools-repo-explorer/readme.md:98

Opportunity, documentation drift. The Deep links section says a type's URL is the slug of its full name and names one exception, a generated-only type that gets {type}-generated. This change adds a second exception in RouteSlugSet.Claim (repository-map-builder.cs:389-405): a later handwritten type with the same full name gets {type}-2, {type}-3 and so on. Trigger (produced): the task 036 review names TimeWarp.State.ServiceCollectionExtensions, declared in both timewarp-state and timewarp-state-blazor. Impact: a reader who builds a type link from the readme's rule opens the other project's type, and the -2 in the address bar is unexplained. Fix: add one sentence beside the generated-only one, saying that when several projects declare a handwritten type with the same full name, the first in map order keeps {type} and later ones get {type}-2, {type}-3, ... Edit the readme only; the code is right. Recurrence: none proposed; the new links test already holds the behavior.

## Reviewer notes

I reviewed the full product diff (repository-map-builder.cs, node-route.cs, repository-map.cs and the new repository-map-builder.links.cs) against the card, the Goal restatement and the original task 036 findings.

Extension blocks: the filter drops ExtensionBlockDeclarationSyntax for both handwritten and generated documents, because both go through DeclarationsAsync. The containing class is still listed.

Namesake links: slugs are claimed in project, document path and syntax order, handwritten types first. For equal full names that agrees with the map order MatchType walks, so the first type keeps the link that worked before. Candidates skip every reserved full-name slug and every claimed one, so a numbered link cannot take another type's link. Existing -generated links keep their form. The link builders I traced (tree, detail pane, jump index and DiagramTypeLink.Href) go through NodeRoute.TypeSubPath, so they pick up the new slug.

Project names: both ProjectScan returns use the file name without its extension and fall back to project.Name when there is no path. ProjectKey uses the relative path, so tree keys do not move. The test-project rule receives the clean name, which also lets its -tests suffix check work for multi-targeted projects.

The new test covers all three fixes, including two targets on one project path named the way Roslyn names them, and it is part of the collection test project. I found no weakened checks and no new dependency edges. The Design regions were updated to match. The recorded results cover the change. The one finding is that the package readme's link rule was not updated (M1).
