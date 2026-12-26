#region Purpose
// Shows the diagram and the element the URL names, or the not-found note for a URL that names none.
#endregion

#region Design
// Task 028. The page dispatches this when the plugin sub-path differs from RouteSubPath and a
// catalog is on screen: on a cold load once the catalog is in, after a sidebar click's navigation
// lands, on Back and Forward, and after an element click replaces the URL. DiagramRoute.Match reads
// the catalog the host holds now (the URL never names a repository, and following it loads nothing).
// The empty sub-path selects the default diagram. An unknown diagram clears the selection, so the
// diagram column shows only the note and no diagram claims to be the one the URL names; the sidebar
// keeps working. Adopt also matches the link on live reload. If it no longer names a diagram,
// Adopt follows the selected id to find a renamed model.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class FollowRouteActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string subPath)
      {
        SubPath = subPath ?? "";
      }

      public string SubPath { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        if (DiagramsState.DiagramCatalogResult?.DiagramCatalog is DiagramCatalog diagramCatalog)
        {
          DiagramsState.ApplyRoute(diagramCatalog, DiagramRoute.Match(diagramCatalog, action.SubPath));
        }

        return default;
      }
    }
  }
}
