#region Purpose
// Hides or shows the generated-only types in the sidebar tree (task 030).
#endregion

#region Design
// The Hide tests toggle's twin: on by default, and the sidebar prints how many types it hides. The
// choice is per circuit and holds across reloads and repositories. A link to a generated-only type
// turns it off (FollowRoute), else the type's row could not show.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class ToggleHideGeneratedActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepoExplorerState.HideGenerated = !RepoExplorerState.HideGenerated;
        return default;
      }
    }
  }
}
