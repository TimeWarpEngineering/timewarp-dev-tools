#region Purpose
// DevTools plugin that maps one local repository: projects, slices, types and endpoint routes.
#endregion

#region Design
// Id "repo-explorer" is the route /repo-explorer. The repository root comes from the constructor
// (AddRepoExplorer(path)) or, when that is absent, from configuration RepoExplorer:RepositoryRoot.
// The explicit value is configured first, so the configuration fallback only fills a blank.
// IRepositoryLoader is the seam that turns a repository root into a Roslyn Solution. Slice 1
// registers SolutionRepositoryLoader (the root .slnx). TryAdd lets a host or a later slice swap it.
// RepositoryExplorer is a singleton, so the repository chosen on the page holds for the running host.
// The plugin maps no endpoint: it makes no network call and serves only its page. Its browse control
// lists the host machine's folders over the page's circuit.
#endregion

namespace TimeWarp.DevTools.RepoExplorer;

public sealed class RepoExplorerPlugin : DevToolsPlugin
{
  public const string PluginId = "repo-explorer";

  private readonly string? RepositoryRoot;

  public RepoExplorerPlugin()
  {
  }

  public RepoExplorerPlugin(string repositoryRoot)
  {
    RepositoryRoot = repositoryRoot;
  }

  public override string Id => PluginId;

  public override string DisplayName => "Repo explorer";

  public override string Icon => "Map";

  public override Type RootComponentType => typeof(Components.Pages.RepoExplorerPage);

  public override void ConfigureServices(IServiceCollection serviceCollection)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    base.ConfigureServices(serviceCollection);

    OptionsBuilder<RepoExplorerOptions> optionsBuilder = serviceCollection.AddOptions<RepoExplorerOptions>();
    if (RepositoryRoot is not null)
    {
      string repositoryRoot = RepositoryRoot;
      optionsBuilder.Configure(repoExplorerOptions => repoExplorerOptions.RepositoryRoot = repositoryRoot);
    }

    optionsBuilder.Configure<IConfiguration>
    (
      (repoExplorerOptions, configuration) =>
      {
        if (string.IsNullOrWhiteSpace(repoExplorerOptions.RepositoryRoot))
        {
          repoExplorerOptions.RepositoryRoot = configuration[RepoExplorerOptions.RepositoryRootKey];
        }
      }
    );

    serviceCollection.TryAddSingleton<IRepositoryLoader, SolutionRepositoryLoader>();
    serviceCollection.TryAddSingleton<RepositoryExplorer>();
  }
}
