#region Purpose
// Puts a node's deep link in the browser's address bar after a tree click, with no page reload.
#endregion

#region Design
// Task 020. The page dispatches this after ToggleNode or SelectNode with the node's link under the
// plugin prefix (DevToolsPluginContext.Link of NodePath.SubPath). NavigationManager.NavigateTo on
// an interactive circuit is a client-side navigation: it adds a history entry (so Back returns to
// the previous pane) and the shell's router hands the new sub-path to the page, which dispatches
// FollowRoute. The handler takes only a path on this site (one leading /, never //), so a caller
// cannot send the browser elsewhere. The state is not changed here.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class NavigateToNodeActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string href)
      {
        Href = href ?? "";
      }

      public string Href { get; }
    }

    public sealed class Handler(IStore store, Microsoft.AspNetCore.Components.NavigationManager navigationManager) : StateActionHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        string href = action.Href;
        if (href.StartsWith('/') && !href.StartsWith("//", StringComparison.Ordinal) && !href.Contains('\\', StringComparison.Ordinal))
        {
          navigationManager.NavigateTo(href);
        }

        return default;
      }
    }
  }
}
