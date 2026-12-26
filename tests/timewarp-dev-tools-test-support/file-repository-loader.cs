#region Purpose
// Load the diagram fixtures without invoking MSBuild.
#endregion

#region Design
// Catalog tests need file paths only. Explorer maps also need the declarations.
#endregion

namespace TimeWarp.DevTools.TestSupport;

public sealed class FileRepositoryLoader : IRepositoryLoader
{
  public Task<RepositoryLoad>? PendingLoad { get; set; }

  public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken) =>
    PendingLoad ?? LoadFilesAsync(repositoryRoot);

  internal static Task<RepositoryLoad> LoadFilesAsync(string repositoryRoot, bool readText = true, Action? afterEnumeration = null)
  {
    string[] solutionPaths = Directory.GetFiles(repositoryRoot, "*.slnx");
    if (solutionPaths.Length == 0)
    {
      return Task.FromResult(RepositoryLoad.FromMessage($"No .slnx file at the repository root {repositoryRoot}."));
    }

    AdhocWorkspace adhocWorkspace = new();
    foreach (string projectPath in Directory.GetFiles(repositoryRoot, "*.csproj", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
    {
      string projectName = Path.GetFileNameWithoutExtension(projectPath);
      Project project = adhocWorkspace.AddProject(ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, projectName, projectName, LanguageNames.CSharp, filePath: projectPath));
      IEnumerable<string> documentPaths = Directory.GetFiles(Path.GetDirectoryName(projectPath)!, "*.cs", SearchOption.AllDirectories)
        .Where(documentPath => !documentPath.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) && !documentPath.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
        .Order(StringComparer.Ordinal);
      foreach (string documentPath in documentPaths)
      {
        SourceText sourceText = SourceText.From(readText ? File.ReadAllText(documentPath) : "");
        adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), Path.GetFileName(documentPath), filePath: documentPath, loader: TextLoader.From(TextAndVersion.Create(sourceText, VersionStamp.Default))));
      }
    }

    afterEnumeration?.Invoke();
    return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, solutionPaths[0], ImmutableArray<string>.Empty, adhocWorkspace));
  }
}

public sealed class FolderRepositoryLoader : IRepositoryLoader
{
  public Action? BeforeLoad { get; set; }
  public Action? AfterEnumeration { get; set; }

  public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
  {
    BeforeLoad?.Invoke();
    return FileRepositoryLoader.LoadFilesAsync(repositoryRoot, readText: false, AfterEnumeration);
  }
}
