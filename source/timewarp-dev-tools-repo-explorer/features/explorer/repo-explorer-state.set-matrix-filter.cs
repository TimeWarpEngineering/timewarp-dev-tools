#region Purpose
// Narrows the Features by projects matrix to the slice labels that hold the typed text.
#endregion

#region Design
// Task 027. The matrix dispatches this on every keystroke; FeatureMatrix applies it at render. It is
// the matrix's own filter: the sidebar's Filter matches projects and types too, and narrowing the
// matrix by a type name would hide every row.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class SetMatrixFilterActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string matrixFilter)
      {
        MatrixFilter = matrixFilter ?? "";
      }

      public string MatrixFilter { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepoExplorerState.MatrixFilter = action.MatrixFilter;
        return default;
      }
    }
  }
}
