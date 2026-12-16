#region Purpose
// Maps the repository at a path the user typed or picked in the browse control.
#endregion

#region Design
// RepositoryExplorer keeps the choice in memory for the running host; nothing is written to a
// settings file. A path that does not exist, cannot be read, or has no .slnx at its root comes
// back as a result message, so the page keeps its chooser. Picking closes the browse control, and a
// result with a map closes the Change repository popover and, for another repository, starts the
// tree over (Adopt).
// LatestAsync keeps an earlier, slower Open from writing its result over a later choice.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class OpenRepositoryActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string repositoryRoot)
      {
        RepositoryRoot = repositoryRoot ?? "";
      }

      public string RepositoryRoot { get; }
    }

    public sealed class Handler(IStore store, RepositoryExplorer repositoryExplorer) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepoExplorerState.Adopt(await repositoryExplorer.LatestAsync(repositoryExplorer.OpenAsync(action.RepositoryRoot)));
        RepoExplorerState.FolderListing = null;
      }
    }
  }
}
