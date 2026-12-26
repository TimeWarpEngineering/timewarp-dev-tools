#region Purpose
// Compare repository roots for the explorer and diagrams, preserving filesystem roots when trimming.
#endregion

namespace TimeWarp.DevTools.RepoExplorer;

public static class RepositoryRoots
{
  private static readonly StringComparer RootStringComparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

  public static string? Resolve(string? requestedRoot)
  {
    if (string.IsNullOrWhiteSpace(requestedRoot))
    {
      return null;
    }

    try
    {
      return Path.TrimEndingDirectorySeparator(Path.GetFullPath(RepositoryExplorer.ExpandHome(requestedRoot)));
    }
    catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
    {
      return requestedRoot;
    }
  }

  public static bool AreEqual(string? left, string? right) =>
    left is null || right is null
      ? left is null && right is null
      : RootStringComparer.Equals(Path.TrimEndingDirectorySeparator(left), Path.TrimEndingDirectorySeparator(right));
}
