# TimeWarp.DevTools.Abstractions

The plugin contract for [TimeWarp DevTools](https://github.com/TimeWarpEngineering/timewarp-dev-tools).

A plugin derives from `DevToolsPlugin` and supplies:

- `Id`: kebab-case, used as the route `/{id}`
- `DisplayName` and `Icon` (a FluentUI icon name)
- `RootComponentType`: the Razor component rendered as the plugin's page
- optional `ConfigureServices(IServiceCollection)` and `MapEndpoints(IEndpointRouteBuilder)`

The root component receives a cascading `DevToolsPluginContext` with the plugin's base path and sub path.

A plugin can add links to another plugin's view of a repository node without referencing it: register an
`IRelatedLinkContributor`. Given a `RelatedLinkRequest` (a type by full name and declaring file, or a set of
folders) it returns `RelatedLink`s (label, kind, href). The Repo Explorer's type and slice panes show them
under the contributor's `Group`; Diagrams contributes its "Diagrams" group this way.

This package references ASP.NET Core only. It does not reference TimeWarp.State or any plugin.
See `documentation/writing-a-plugin.md` in the repository.
