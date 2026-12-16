#region Purpose
// Hides or shows the test projects in the sidebar tree (TestProjectRule, decision D4).
#endregion

#region Design
// On by default, so a repository's test projects do not flood the tree; the sidebar prints how many
// it hides. The choice is per circuit and holds across reloads and repositories.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class ToggleHideTestsActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepoExplorerState.HideTests = !RepoExplorerState.HideTests;
        return default;
      }
    }
  }
}
