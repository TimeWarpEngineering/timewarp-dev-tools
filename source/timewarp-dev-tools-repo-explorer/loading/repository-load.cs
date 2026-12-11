#region Purpose
// What a repository loader hands back: a loaded Solution, or a message saying why there is none.
#endregion

#region Design
// The workspace that owns the Solution is disposed with this object, after the map is built.
// Source is the file or rule the projects came from (for slice 1, the .slnx path).
// Diagnostics are the workspace's load failures, shown on the page; they do not stop the map.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Loading;

public sealed class RepositoryLoad : IDisposable
{
  private readonly IDisposable? OwnerDisposable;

  private RepositoryLoad(string? message, Solution? solution, string? source, ImmutableArray<string> diagnostics, IDisposable? ownerDisposable)
  {
    Message = message;
    Solution = solution;
    Source = source;
    Diagnostics = diagnostics;
    OwnerDisposable = ownerDisposable;
  }

  public string? Message { get; }

  public Solution? Solution { get; }

  public string? Source { get; }

  public ImmutableArray<string> Diagnostics { get; }

  public static RepositoryLoad FromMessage(string message) =>
    new(message, null, null, [], null);

  public static RepositoryLoad FromSolution(Solution solution, string source, ImmutableArray<string> diagnostics, IDisposable? ownerDisposable) =>
    new(null, solution ?? throw new ArgumentNullException(nameof(solution)), source, diagnostics, ownerDisposable);

  public void Dispose() => OwnerDisposable?.Dispose();
}
