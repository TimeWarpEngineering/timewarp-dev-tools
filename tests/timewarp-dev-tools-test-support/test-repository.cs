#region Purpose
// Locate repository files and build in-memory C# projects.
#endregion

#region Design
// Callers supply references explicitly so test projects can model missing references and generators.
#endregion

namespace TimeWarp.DevTools.TestSupport;

public static class TestRepository
{
  public static string RepoRoot([CallerFilePath] string callerPath = "")
  {
    DirectoryInfo? directoryInfo = new FileInfo(callerPath).Directory;
    while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-dev-tools.slnx")))
    {
      directoryInfo = directoryInfo.Parent;
    }

    return directoryInfo?.FullName ?? throw new InvalidOperationException($"No timewarp-dev-tools.slnx above {callerPath}.");
  }

  public static void AddProject
  (
    AdhocWorkspace adhocWorkspace,
    string repositoryRoot,
    string folder,
    string name,
    string? referencePath,
    AnalyzerReference[] analyzerReferences,
    params (string FileName, string Text)[] documents
  )
  {
    string projectFolder = Path.Combine(repositoryRoot, folder);
    ProjectInfo projectInfo = ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, name, name, LanguageNames.CSharp, filePath: Path.Combine(projectFolder, name + ".csproj"))
      .WithDefaultNamespace("App")
      .WithMetadataReferences(referencePath is null ? [] : [MetadataReference.CreateFromFile(referencePath)])
      .WithAnalyzerReferences(analyzerReferences);
    Project project = adhocWorkspace.AddProject(projectInfo);
    foreach ((string fileName, string text) in documents)
    {
      adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), fileName, filePath: Path.Combine(projectFolder, fileName), loader: TextLoader.From(TextAndVersion.Create(SourceText.From(text), VersionStamp.Default))));
    }
  }
}
