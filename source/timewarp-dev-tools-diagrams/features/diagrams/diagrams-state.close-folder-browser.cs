#region Purpose
// Closes the browse control without changing the repository.
#endregion

#region Design
// Only clears the listing.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class CloseFolderBrowserActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        DiagramsState.FolderListing = null;
        return default;
      }
    }
  }
}
