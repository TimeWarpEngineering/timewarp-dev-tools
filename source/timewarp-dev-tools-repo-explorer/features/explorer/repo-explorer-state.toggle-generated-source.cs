#region Purpose
// Opens or closes the read-only source of one generated declaration in the type pane (task 030).
#endregion

#region Design
// The pane's View source button dispatches this with the declaration's key
// (RepoExplorerState.TypeDeclarationKey). The same key again closes it; another key moves the one
// open source there, so the pane never holds two generated files at once. The source text comes
// from RepositoryMap.GeneratedSources (the compilation's text, kept when the map was built), not
// from a file, so nothing on disk is read or written and the URL does not change.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class ToggleGeneratedSourceActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string declarationKey)
      {
        DeclarationKey = declarationKey ?? "";
      }

      public string DeclarationKey { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepoExplorerState.OpenSourceDeclaration =
          string.Equals(RepoExplorerState.OpenSourceDeclaration, action.DeclarationKey, StringComparison.Ordinal) ? null : action.DeclarationKey;
        return default;
      }
    }
  }
}
