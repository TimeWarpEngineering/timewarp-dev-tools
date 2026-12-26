#region Purpose
// Compare repository roots for the explorer and diagrams, preserving filesystem roots when trimming.
#endregion

namespace TimeWarp.DevTools.RepoExplorer;

public static class RepositoryRoots
{
  private static readonly StringComparer RootStringComparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

  public static bool AreEqual(string? left, string? right) =>
    left is null || right is null
      ? left is null && right is null
      : RootStringComparer.Equals(Path.TrimEndingDirectorySeparator(left), Path.TrimEndingDirectorySeparator(right));
}
