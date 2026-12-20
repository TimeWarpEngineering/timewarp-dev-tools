#region Purpose
// Puts a diagram's or an element's deep link in the browser's address bar, with no page reload.
#endregion

#region Design
// Task 028, as the Repo Explorer's NavigateToNode. NavigationManager.NavigateTo on an interactive
// circuit is a client-side navigation; the shell's router hands the new sub-path to the page, which
// dispatches FollowRoute. A sidebar click adds a history entry, so Back returns to the previous
// diagram; an element click replaces the entry (Replace), so clicking through a drawing does not fill
// the history. The handler takes only a path on this site (one leading /, never //, no backslash), so
// a caller cannot send the browser elsewhere. The state is not changed here.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class NavigateActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string href, bool replace)
      {
        Href = href ?? "";
        Replace = replace;
      }

      public string Href { get; }

      public bool Replace { get; }
    }

    public sealed class Handler(IStore store, Microsoft.AspNetCore.Components.NavigationManager navigationManager) : StateActionHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        string href = action.Href;
        if (href.StartsWith('/') && !href.StartsWith("//", StringComparison.Ordinal) && !href.Contains('\\', StringComparison.Ordinal))
        {
          navigationManager.NavigateTo(href, replace: action.Replace);
        }

        return default;
      }
    }
  }
}
