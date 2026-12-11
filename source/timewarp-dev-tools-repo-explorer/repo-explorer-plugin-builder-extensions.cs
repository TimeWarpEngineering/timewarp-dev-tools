#region Purpose
// Registration helpers a host uses to add the repo explorer plugin.
#endregion

#region Design
// The contract lives in TimeWarp.DevTools.Abstractions, so these extensions do not reference the shell.
// The overload with no path reads RepoExplorer:RepositoryRoot from configuration.
#endregion

namespace TimeWarp.DevTools.RepoExplorer;

public static class RepoExplorerPluginBuilderExtensions
{
  public static IDevToolsBuilder AddRepoExplorer(this IDevToolsBuilder devToolsBuilder)
  {
    ArgumentNullException.ThrowIfNull(devToolsBuilder);
    return devToolsBuilder.AddPlugin<RepoExplorerPlugin>();
  }

  public static IDevToolsBuilder AddRepoExplorer(this IDevToolsBuilder devToolsBuilder, string repositoryRoot)
  {
    ArgumentNullException.ThrowIfNull(devToolsBuilder);
    ArgumentException.ThrowIfNullOrWhiteSpace(repositoryRoot);
    return devToolsBuilder.AddPlugin(new RepoExplorerPlugin(repositoryRoot));
  }
}
