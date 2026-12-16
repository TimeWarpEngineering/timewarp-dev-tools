# Glossary

Shared meanings for words this repository uses.

When an agent or reviewer has to ask what a term or acronym means, or sees one used two ways, the definition goes into `glossary.md` in the same PR.

## Terms

| Term | Meaning |
|------|---------|
| DevTools | TimeWarp DevTools, the shell that hosts developer tools as plugins. |
| plugin | One tool inside the DevTools shell: a `DevToolsPlugin` with an id, a root component, and optional services and endpoints. |
| shell | The DevTools chrome (header, plugin navigation, theme switch) and the routing that renders a plugin at `/{plugin-id}`. |
| host | A web app that composes the shell and picks its plugins with `AddTimeWarpDevTools`. The app owns that project. The standalone host is `source/timewarp-dev-tools-host`. |
| emitter | A package that posts DevTools data and does not render it. The State emitters are `TimeWarp.State.DevTools.Export` and `TimeWarp.State.DevTools.Wasm` in timewarp-state. |
| viewer | A DevTools plugin that renders data an emitter published to its ingest endpoints. The State inspector viewer is `TimeWarp.DevTools.State`, owned by this repository. |
| Diagrams viewer | The `TimeWarp.DevTools.Diagrams` plugin at `/diagrams`. It reads a local repository on disk and draws its models one way, through readers that domain provider packages register. It takes no ingest, so it is not a viewer in the published-data sense above. |
| Diagram provider | A domain package that registers an `IDiagramModelReader` or `ISolutionDiagramReader` with the Diagrams plugin. It lives in the domain's repository (Ramani, Muundo), never in this one. |
| Outside slices | In the Repo Explorer, the slice group that holds a project's types whose namespace is not at or under the project's slice root (`SliceTier.Outside`). A project whose slice root matches can still have this group. Not the same as an unmatched slice root. |
| unmatched slice root | In the Repo Explorer, a project whose slice root (`TimeWarpSliceRoot`, default `{RootNamespace}.Features`) matches no namespace in it: `ProjectMap.SliceRootMatched` is false. The tree and the overview mark it "unmatched root", and the overview's Unmatched slice roots fact counts these projects (`RepositoryMap.UnmatchedSliceRootProjectCount`). All its types list under Outside slices. |
| SchemaVersion | Integer property on the State ingest envelopes (`POST /ingest/spans` and `POST /ingest/manifest`). The viewer accepts the current value and the previous one. A missing value, and 0, mean version 1. |

## Acronyms

| Acronym | Expansion |
|---------|-----------|
| _example_ | Replace this row with a repo-specific short form and what it expands to. This example row is not a glossary entry. |
