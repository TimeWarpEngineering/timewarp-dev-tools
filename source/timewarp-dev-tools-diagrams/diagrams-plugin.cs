#region Purpose
// DevTools plugin that draws a local repository's diagrams and redraws them when its files change.
#endregion

#region Design
// Id "diagrams" is the route /diagrams. The repository root comes from the constructor
// (AddDiagrams(path)) or, when that is absent, from configuration: Diagrams:RepositoryRoot, then
// RepoExplorer:RepositoryRoot. The explicit value is configured first, so configuration only fills a blank.
// The plugin reuses the Repo Explorer's loader (IRepositoryLoader, the root .slnx through
// MSBuildWorkspace) and its folder browser. Referencing that assembly also brings the Repo
// Explorer's state handlers into a host's generated mediator, so this plugin registers the
// services those handlers take (TryAdd, so a host that also adds the Repo Explorer keeps its own).
// The model readers are a list of IDiagramModelReader, added with TryAddEnumerable: a reader for a
// new Ramani kind (use cases, interactions, objects, declared packages; Ramani task 048) is one
// more registration and the catalog, sidebar and viewport pick it up.
// DiagramWorkspace is a singleton: the chosen repository, its catalog and its file watcher hold for
// the running host, and the container disposes the watcher at shutdown. The plugin maps no endpoint
// and makes no network call.
#endregion

namespace TimeWarp.DevTools.Diagrams;

public sealed class DiagramsPlugin : DevToolsPlugin
{
  public const string PluginId = "diagrams";

  private readonly string? RepositoryRoot;

  public DiagramsPlugin()
  {
  }

  public DiagramsPlugin(string repositoryRoot)
  {
    RepositoryRoot = repositoryRoot;
  }

  public override string Id => PluginId;

  public override string DisplayName => "Diagrams";

  public override string Icon => "Diagram";

  public override Type RootComponentType => typeof(Components.Pages.DiagramsPage);

  public override void ConfigureServices(IServiceCollection serviceCollection)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    base.ConfigureServices(serviceCollection);

    OptionsBuilder<DiagramsOptions> optionsBuilder = serviceCollection.AddOptions<DiagramsOptions>();
    if (RepositoryRoot is not null)
    {
      string repositoryRoot = RepositoryRoot;
      optionsBuilder.Configure(diagramsOptions => diagramsOptions.RepositoryRoot = repositoryRoot);
    }

    optionsBuilder.Configure<IConfiguration>
    (
      (diagramsOptions, configuration) =>
      {
        if (string.IsNullOrWhiteSpace(diagramsOptions.RepositoryRoot))
        {
          diagramsOptions.RepositoryRoot = configuration[DiagramsOptions.RepositoryRootKey];
        }

        if (string.IsNullOrWhiteSpace(diagramsOptions.RepositoryRoot))
        {
          diagramsOptions.RepositoryRoot = configuration[DiagramsOptions.RepoExplorerRepositoryRootKey];
        }
      }
    );

    serviceCollection.TryAddSingleton<IRepositoryLoader, SolutionRepositoryLoader>();
    serviceCollection.TryAddSingleton<TimeWarp.DevTools.RepoExplorer.RepositoryExplorer>();
    serviceCollection.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramModelReader, StateMachineReader>());
    serviceCollection.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramModelReader, ClassModelReader>());
    serviceCollection.TryAddSingleton<DiagramCatalogBuilder>();
    serviceCollection.TryAddSingleton<DiagramWorkspace>();
  }
}
