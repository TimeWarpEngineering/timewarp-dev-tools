# Correct the outdated documentation and source comments

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 064

## Checklist

- [ ] **RR-delivery-12:** Documentation drift: the template host, plugin state registration, and dev CLI comments.
- [ ] **RR-diagrams-13:** Documentation drift: solution diagrams, the version number, and what a load runs.
- [ ] **RR-explorer-core-09:** Documentation drift: the readme omits recent repositories, and comments name variables instead of things.
- [ ] **RR-explorer-ui-15:** Documentation drift: null related-link requests, the prerender's loading line, and tree keys.

## What to do

Each other task corrects the documents it makes wrong. This one covers only text that is already out of date.

## Findings

### RR-delivery-12

- **Where:** - `readme.md:42-45` and `documentation/writing-a-plugin.md:171-173` say timewarp-architecture task 595 "adds" the
    template host, and that the old State app and hosting packages stay until it composes `TimeWarp.DevTools.State`.
    Task 595 is done and that host calls `AddState()`. The readme also says task 422 registers the run graph there; it is
    archived, and the host does not register it.
  - `documentation/writing-a-plugin.md:119-121` does not say that the shell registers the plugin assembly's states
    (`P-shell/dev-tools-application-extensions.cs:45-52`). The `shell` review found that both ganda plugins repeat that call.
  - `tools/dev-cli/endpoints/workflow-command.cs:7` lists four packages; six are packed. Line 22 names
    `.timewarp/dev.jsonc`, which is now the last fallback after `.tools/timewarp/dev-cli/dev.jsonc`.
  - `tools/dev-cli/global-usings.cs:19` points to a Design note in `dev.cs` that is not there.
- **Fix:** edit the text. Remove the package list from the Design region, because the command prints the real set.

### RR-diagrams-13

- **Where:** `P-diagrams/catalog/diagram-route.cs:12-13`; `P-diagrams/catalog/diagram-type-link.cs:16-17`;
  `P-diagrams/catalog/diagram-catalog.cs:6-7`; `P-diagrams/readme.md:9-10`
- **Fix:** correct the four passages. Give the route test an entry shaped like the builder's.

### RR-explorer-core-09

- **Where:** `P-repo-explorer/readme.md:115-139`; `P-repo-explorer/loading/solution-repository-loader.cs:2,10,37`;
  `P-repo-explorer/map/route-rule.cs:9`
- **Fix:** edit the readme and the three comments, and end the message after the path.

### RR-explorer-ui-15

- **Where:** `P-repo-explorer/features/explorer/repo-explorer-state.load-related-links.cs:8-9`;
  `P-repo-explorer/components/pages/RepoExplorerPage.razor:31-32`; `P-repo-explorer/readme.md:29-37`
- **Fix:** correct the two regions and add the keys to the readme.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T34 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
