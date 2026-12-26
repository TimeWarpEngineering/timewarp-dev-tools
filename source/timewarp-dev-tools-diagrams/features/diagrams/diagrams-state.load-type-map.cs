#region Purpose
// Brings in the Repo Explorer's map, so a drawn element and the source pane can link to a type's pane.
#endregion

#region Design
// Task 028. The page dispatches this once it is interactive. Only a host that registers the Repo
// Explorer plugin (IDevToolsPluginRegistry.Find) gets a map: a host with Diagrams and no Repo Explorer
// leaves RepositoryMap null, so the page draws no link and behaves as before. The map is the Repo
// Explorer's own (RepositoryExplorer, one load per repository shared with its page), so following a
// link opens the pane of the map the link was resolved against. A load that brings a message leaves
// RepositoryMap null. The registry and the explorer are read from the service provider, so a host
// (or a test) without the shell's registry still renders the page.
// The awaited result is read into a local before DiagramsState is read: the store state can be
// replaced by another action (a clone) during the await, and a receiver read before it would write
// into the replaced instance.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class LoadTypeMapActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, IServiceProvider serviceProvider) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        if (serviceProvider.GetService<IDevToolsPluginRegistry>()?.Find(RepoExplorerPlugin.PluginId) is null
          || serviceProvider.GetService<RepositoryExplorer>() is not RepositoryExplorer repositoryExplorer)
        {
          return;
        }

        string? catalogRoot = DiagramsState.DiagramCatalogResult?.DiagramCatalog?.RepositoryRoot;
        if (catalogRoot is null || !RepositoryRoots.AreEqual(catalogRoot, RepositoryRoots.Resolve(repositoryExplorer.RepositoryRoot)))
        {
          DiagramsState.RepositoryMap = null;
          return;
        }

        RepositoryExplorerResult repositoryExplorerResult = await repositoryExplorer.LatestAsync(repositoryExplorer.GetAsync());
        if (RepositoryRoots.AreEqual(catalogRoot, DiagramsState.DiagramCatalogResult?.DiagramCatalog?.RepositoryRoot)
          && RepositoryRoots.AreEqual(catalogRoot, RepositoryRoots.Resolve(repositoryExplorer.RepositoryRoot)))
        {
          DiagramsState.RepositoryMap = repositoryExplorerResult.RepositoryMap;
        }
      }
    }
  }
}
