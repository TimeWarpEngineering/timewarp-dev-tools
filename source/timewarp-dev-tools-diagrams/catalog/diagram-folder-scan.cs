#region Purpose
// Collects live model paths in a newly created or renamed folder.
#endregion

#region Design
// Stop at the first project file because the workspace must refresh project paths before filtering
// models. Skip reparse points to avoid walking cycles or leaving the repository.
#endregion

namespace TimeWarp.DevTools.Diagrams.Catalog;

internal static class DiagramFolderScan
{
  internal static bool CollectModelsUntilProject(DiagramCatalog diagramCatalog, string folder, HashSet<string> paths)
  {
    if (!Directory.Exists(folder) || !DiagramCatalogBuilder.IsModelFolder(diagramCatalog.RepositoryRoot, folder)
      || (File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0)
    {
      return false;
    }

    foreach (string file in Directory.EnumerateFiles(folder))
    {
      if (file.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
      {
        return true;
      }

      if (DiagramCatalogBuilder.IsLiveModelFile(diagramCatalog, file))
      {
        paths.Add(file);
      }
    }

    foreach (string child in Directory.EnumerateDirectories(folder))
    {
      if (CollectModelsUntilProject(diagramCatalog, child, paths))
      {
        return true;
      }
    }

    return false;
  }
}
