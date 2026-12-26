#region Purpose
// Lists the folders inside one folder on the machine that runs the host, for the page's browse control.
#endregion

#region Design
// A browser's own folder picker does not give the server an absolute path, so the server reads the
// file system and the page walks it. Directories only: files are never listed. Hidden and system
// folders are skipped. Report access errors for the folder being listed, but tolerate them when
// probing children. HasSolution marks a folder with a .slnx at its root, the same
// pattern SolutionRepositoryLoader opens. A folder that does not exist or cannot be read is a
// listing with a message, so the browse control stays usable. Nothing is cached or written.
// StartFolder picks where browsing opens: the given path, else its nearest existing ancestor, else
// the user's home folder.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Browsing;

public static class FolderBrowser
{
  private static readonly EnumerationOptions FolderEnumerationOptions = new()
  {
    IgnoreInaccessible = false
  };

  private static readonly EnumerationOptions SolutionEnumerationOptions = new()
  {
    AttributesToSkip = 0,
    IgnoreInaccessible = true,
    MatchCasing = MatchCasing.CaseInsensitive
  };

  public static FolderListing List(string path)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(path);

    string folder;
    try
    {
      folder = Normalize(path);
    }
    catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
    {
      return FolderListing.FromMessage(path, null, $"The folder {path} is not a valid path: {exception.Message}");
    }

    string? parent = Path.GetDirectoryName(folder);
    if (!Directory.Exists(folder))
    {
      return FolderListing.FromMessage(folder, parent, $"The folder {folder} does not exist.");
    }

    try
    {
      FolderEntry[] folderEntries =
      [
        .. Directory.EnumerateDirectories(folder, "*", FolderEnumerationOptions)
          .Select(directory => new FolderEntry(Path.GetFileName(directory), directory, HasSolution(directory)))
          .OrderBy(folderEntry => folderEntry.Name, StringComparer.OrdinalIgnoreCase)
      ];
      return new FolderListing(folder, parent, HasSolution(folder), [.. folderEntries], null);
    }
    catch (Exception exception) when (exception is UnauthorizedAccessException or IOException or System.Security.SecurityException)
    {
      return FolderListing.FromMessage(folder, parent, $"The folder {folder} cannot be read: {exception.Message}");
    }
  }

  public static string StartFolder(string? path)
  {
    string? candidate = string.IsNullOrWhiteSpace(path) ? null : TryNormalize(path);
    while (candidate is not null)
    {
      if (Directory.Exists(candidate))
      {
        return candidate;
      }

      candidate = Path.GetDirectoryName(candidate);
    }

    string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    return string.IsNullOrEmpty(home) ? Directory.GetCurrentDirectory() : home;
  }

  public static bool HasSolution(string folder)
  {
    try
    {
      return Directory.EnumerateFiles(folder, SolutionRepositoryLoader.SolutionPattern, SolutionEnumerationOptions).Any();
    }
    catch (Exception exception) when (exception is UnauthorizedAccessException or IOException or System.Security.SecurityException)
    {
      return false;
    }
  }

  private static string? TryNormalize(string path)
  {
    try
    {
      return Normalize(path);
    }
    catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
    {
      return null;
    }
  }

  private static string Normalize(string path)
  {
    return Path.TrimEndingDirectorySeparator(Path.GetFullPath(RepositoryExplorer.ExpandHome(path.Trim())));
  }
}

public sealed record FolderEntry(string Name, string FullPath, bool HasSolution);

public sealed record FolderListing(string FolderPath, string? ParentPath, bool HasSolution, ImmutableArray<FolderEntry> Folders, string? Message)
{
  public static FolderListing FromMessage(string folderPath, string? parentPath, string message) =>
    new(folderPath, parentPath, false, [], message);
}
