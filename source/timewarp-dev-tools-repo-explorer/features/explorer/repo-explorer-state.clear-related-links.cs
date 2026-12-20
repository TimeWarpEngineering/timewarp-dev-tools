#region Purpose
// Drops the related links the type or slice pane showed, for a pane that asks no contributor.
#endregion

#region Design
// Task 029. The page dispatches this when the node on screen is not a type or a slice (the overview,
// a project, a route, a label, the matrix, an unknown link). It also grows RelatedLinksGeneration,
// so a LoadRelatedLinks answer still on its way is dropped when it lands.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class ClearRelatedLinksActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepoExplorerState.RelatedLinksGeneration++;
        RepoExplorerState.RelatedLinksKey = null;
        RepoExplorerState.RelatedLinkGroups = [];
        return default;
      }
    }
  }
}
