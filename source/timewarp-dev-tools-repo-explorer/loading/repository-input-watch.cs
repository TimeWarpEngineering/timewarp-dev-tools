#region Purpose
// Invalidate a solution waiting for the other plugin, including during the design-time build.
#endregion

#region Design
// A watcher releases an unused workspace promptly. At handoff compare names, sizes and timestamps
// as well, because a write can finish before its event arrives. Skip generated and hidden folders.
// Razor components and views count as inputs because the map lists source-generated types.
// Treat deletions conservatively because Directory.Exists cannot identify a removed folder.
// If the tree cannot be observed, the two plugins can still load independently.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Loading;

internal sealed class RepositoryInputWatch : IDisposable
{
  private readonly FileSystemWatcher FileSystemWatcher;
  private readonly HashSet<(string Path, long Length, DateTime Modified)> Inputs = [];
  private readonly Action Retire;

  private RepositoryInputWatch(string root, Action retire)
  {
    Retire = retire;
    FileSystemWatcher = new(root) { IncludeSubdirectories = true };
    FileSystemWatcher.Created += Changed;
    FileSystemWatcher.Changed += Changed;
    FileSystemWatcher.Deleted += Changed;
    FileSystemWatcher.Renamed += Renamed;
    FileSystemWatcher.Error += (_, _) => Retire();
  }

  public static RepositoryInputWatch? TryStart(string root, Action retire)
  {
    RepositoryInputWatch? repositoryInputWatch = null;
    try
    {
      repositoryInputWatch = new(root, retire);
      repositoryInputWatch.FileSystemWatcher.EnableRaisingEvents = true;
      repositoryInputWatch.Inputs.UnionWith(EnumerateInputs(new DirectoryInfo(root)));
      return repositoryInputWatch;
    }
    catch (Exception exception) when (exception is IOException or ArgumentException or UnauthorizedAccessException or PlatformNotSupportedException)
    {
      repositoryInputWatch?.Dispose();
      return null;
    }
  }

  public bool IsCurrent(string root)
  {
    try
    {
      return RepositoryRoots.AreEqual(root, FileSystemWatcher.Path) && Inputs.SetEquals(EnumerateInputs(new DirectoryInfo(root)));
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      return false;
    }
  }

  public void Dispose() => FileSystemWatcher.Dispose();

  private void Changed(object sender, FileSystemEventArgs fileSystemEventArgs)
  {
    if (Relevant(fileSystemEventArgs.Name, fileSystemEventArgs.FullPath, fileSystemEventArgs.ChangeType == WatcherChangeTypes.Deleted))
    {
      Retire();
    }
  }

  private void Renamed(object sender, RenamedEventArgs renamedEventArgs)
  {
    if (Relevant(renamedEventArgs.OldName, renamedEventArgs.OldFullPath, true)
      || Relevant(renamedEventArgs.Name, renamedEventArgs.FullPath, false))
    {
      Retire();
    }
  }

  private static bool Relevant(string? name, string path, bool removed)
  {
    if (name is null || name.Split(Path.DirectorySeparatorChar).Any(Ignored))
    {
      return false;
    }

    return removed || IsInput(path) || Directory.Exists(path);
  }

  private static bool Ignored(string name) =>
    name.StartsWith('.') || name.Equals("bin", StringComparison.OrdinalIgnoreCase) || name.Equals("obj", StringComparison.OrdinalIgnoreCase);

  private static bool IsInput(string path) =>
    Path.GetExtension(path).ToUpperInvariant() is ".CS" or ".RAZOR" or ".CSHTML" or ".CSPROJ" or ".SLNX" or ".PROPS" or ".TARGETS";

  private static IEnumerable<(string Path, long Length, DateTime Modified)> EnumerateInputs(DirectoryInfo directoryInfo)
  {
    foreach (FileSystemInfo fileSystemInfo in directoryInfo.EnumerateFileSystemInfos())
    {
      if (fileSystemInfo is DirectoryInfo childDirectoryInfo && !Ignored(childDirectoryInfo.Name) && !childDirectoryInfo.Attributes.HasFlag(FileAttributes.ReparsePoint))
      {
        yield return (childDirectoryInfo.FullName, -1, default);
        foreach (var input in EnumerateInputs(childDirectoryInfo))
        {
          yield return input;
        }
      }
      else if (fileSystemInfo is FileInfo fileInfo && IsInput(fileInfo.Name))
      {
        yield return (fileInfo.FullName, fileInfo.Length, fileInfo.LastWriteTimeUtc);
      }
    }
  }
}
