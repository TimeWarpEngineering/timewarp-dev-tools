#region Purpose
// Registration helpers a host uses to add the diagrams plugin.
#endregion

#region Design
// The contract lives in TimeWarp.DevTools.Abstractions, so these extensions do not reference the shell.
// The overload with no path reads Diagrams:RepositoryRoot, then RepoExplorer:RepositoryRoot.
#endregion

namespace TimeWarp.DevTools.Diagrams;

public static class DiagramsPluginBuilderExtensions
{
  public static IDevToolsBuilder AddDiagrams(this IDevToolsBuilder devToolsBuilder)
  {
    ArgumentNullException.ThrowIfNull(devToolsBuilder);
    return devToolsBuilder.AddPlugin<DiagramsPlugin>();
  }

  public static IDevToolsBuilder AddDiagrams(this IDevToolsBuilder devToolsBuilder, string repositoryRoot)
  {
    ArgumentNullException.ThrowIfNull(devToolsBuilder);
    ArgumentException.ThrowIfNullOrWhiteSpace(repositoryRoot);
    return devToolsBuilder.AddPlugin(new DiagramsPlugin(repositoryRoot));
  }
}
