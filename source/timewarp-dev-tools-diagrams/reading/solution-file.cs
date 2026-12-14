#region Purpose
// A repository's root .slnx as a solution diagram reader sees it: its paths and its projects.
#endregion

#region Design
// FilePath is the .slnx on disk; RelativePath is relative to RepositoryRoot with forward slashes.
// ProjectPaths are the full paths of the solution's project files, as the workspace loaded them, so
// a reader can map a drawn project back to its file without loading the solution again.
// RelativePathOf turns any of those paths into the repository-relative form references use.
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading;

public sealed class SolutionFile
{
  public SolutionFile(string repositoryRoot, string filePath, IEnumerable<string> projectPaths)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repositoryRoot);
    ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
    ArgumentNullException.ThrowIfNull(projectPaths);
    RepositoryRoot = repositoryRoot;
    FilePath = filePath;
    RelativePath = DiagramReferences.RelativePath(repositoryRoot, filePath);
    ProjectPaths = [.. projectPaths];
  }

  public string RepositoryRoot { get; }

  public string FilePath { get; }

  public string RelativePath { get; }

  public ImmutableArray<string> ProjectPaths { get; }

  public string RelativePathOf(string path) => DiagramReferences.RelativePath(RepositoryRoot, path);
}
