#region Purpose
// The contract a plugin implements to add links to another plugin's view of a repository node,
// without either plugin referencing the other.
#endregion

#region Design
// Task 029. The Repo Explorer's type and slice panes ask every registered contributor
// (IEnumerable<IRelatedLinkContributor> from the container) about the node on screen and show each
// Group's links under that heading; Diagrams registers one whose Group is "Diagrams". A host or a
// plugin registers a contributor in ConfigureServices (TryAddEnumerable, as a singleton, so a
// plugin added twice contributes once). GetLinksAsync is asked only for the node being shown; it
// returns no links when it has nothing for that node, and may be slow or throw: the asking view
// waits a bounded time and shows a short failure note instead. LinksChanged tells the asking view
// that an answer it holds may be stale (a live reload, a load that finished after a time-out), so
// it asks again for the node on screen; it may fire on any thread.
// RepositoryRoot lets a view explain missing links without starting a load. Contributors that work
// across repositories leave it null.
#endregion

namespace TimeWarp.DevTools;

public interface IRelatedLinkContributor
{
  string Group { get; }

  string? RepositoryRoot => null;

  event Action? LinksChanged;

  Task<IReadOnlyList<RelatedLink>> GetLinksAsync(RelatedLinkRequest relatedLinkRequest, CancellationToken cancellationToken);
}
