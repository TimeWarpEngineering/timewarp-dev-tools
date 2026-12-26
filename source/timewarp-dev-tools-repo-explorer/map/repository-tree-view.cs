#region Purpose
// What the Repo Explorer sidebar shows of a map: projects, their slices and their types left after
// the filter and the Hide tests toggle, with the counts the tree prints and the keys its nodes use.
#endregion

#region Design
// Pure: built from the map and RepoExplorerState choices each
// render, so it never goes stale across a reload. Order is RepositoryMap order throughout.
// The filter ignores case and matches a project name, a slice label or a type's short name. A
// project whose name matches keeps all its slices and types; a slice whose label matches keeps all
// its types; otherwise a type stays when its own name matches, and a slice or project stays when
// anything under it does. Counts are the types the view keeps, so they follow the filter.
// AutoOpen marks a node whose subtree holds a match of its own (not one inherited from a matching
// parent): while a filter is set, the tree opens those nodes so the matches show, and the user's
// toggles flip that (RepoExplorerState.IsOpen). With no filter nothing auto-opens and the tree
// starts collapsed at the project level.
// A test project (TestProjectRule) is dropped while hideTests is on, and HiddenTestCount says how
// many the filter would otherwise have shown, so nothing disappears silently.
// Hide generated (task 030) works the same way one level down: a generated-only type
// (TypeMap.GeneratedOnly) is dropped while hideGenerated is on, HiddenGeneratedCount says how many
// the filter would otherwise have shown (outside the test projects Hide tests drops), and a slice
// whose every type it hides goes with them. A project stays, as a project with no types does,
// unless the filter matched nothing in it but generated-only types.
// Keys: a project by its relative path (unique per map), a slice by its project key, tier and id,
// a type by its anchor (unique per map). NodeSummary uses the resolved path so the
// detail pane can still show a selection hidden by the filter.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public sealed record RepositoryTreeView
(
  ImmutableArray<ProjectNode> Projects,
  int TotalProjectCount,
  int HiddenTestCount,
  bool Filtered
)
{
  public int HiddenGeneratedCount { get; init; }

  public int ShownProjectCount => Projects.Length;

  public int ShownTypeCount => Projects.Sum(projectNode => projectNode.TypeCount);

  public static RepositoryTreeView Of
  (
    RepositoryMap repositoryMap,
    string? filter,
    bool hideTests,
    bool hideGenerated = false
  )
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    string trimmedFilter = (filter ?? "").Trim();
    bool filtered = trimmedFilter.Length > 0;
    ImmutableArray<ProjectNode>.Builder projectsBuilder = ImmutableArray.CreateBuilder<ProjectNode>();
    int hiddenTestCount = 0;
    int hiddenGeneratedCount = 0;
    foreach (ProjectMap projectMap in repositoryMap.Projects)
    {
      (ProjectNode? projectNode, int projectHiddenGeneratedCount) = ProjectNodeOf(projectMap, trimmedFilter, hideGenerated);
      if (hideTests && projectMap.TestProjectVerdict.IsTestProject)
      {
        hiddenTestCount += projectNode is null ? 0 : 1;
        continue;
      }

      hiddenGeneratedCount += projectHiddenGeneratedCount;
      if (projectNode is not null)
      {
        projectsBuilder.Add(projectNode);
      }
    }

    return new RepositoryTreeView(projectsBuilder.ToImmutable(), repositoryMap.Projects.Length, hiddenTestCount, filtered)
    {
      HiddenGeneratedCount = hiddenGeneratedCount,
    };
  }

  public static string ProjectKey(ProjectMap projectMap)
  {
    ArgumentNullException.ThrowIfNull(projectMap);
    return "project:" + projectMap.RelativePath;
  }

  public static string SliceKey(ProjectMap projectMap, SliceMap sliceMap)
  {
    ArgumentNullException.ThrowIfNull(sliceMap);
    return ProjectKey(projectMap) + "|slice:" + sliceMap.SliceTier + ":" + sliceMap.Id;
  }

  public static string TypeKey(TypeMap typeMap)
  {
    ArgumentNullException.ThrowIfNull(typeMap);
    return "type:" + typeMap.Anchor;
  }

  private static (ProjectNode? ProjectNode, int HiddenGeneratedCount) ProjectNodeOf(ProjectMap projectMap, string filter, bool hideGenerated)
  {
    bool projectMatches = filter.Length == 0 || Contains(projectMap.Name, filter);
    ImmutableArray<SliceNode>.Builder slicesBuilder = ImmutableArray.CreateBuilder<SliceNode>();
    bool autoOpen = false;
    int hiddenGeneratedCount = 0;
    foreach (SliceMap sliceMap in projectMap.Slices)
    {
      bool sliceMatches = filter.Length > 0 && Contains(sliceMap.Label, filter);
      bool keepAll = projectMatches || sliceMatches;
      TypeMap[] matchingTypeMaps = [.. sliceMap.Types.Where(typeMap => keepAll || Contains(typeMap.Name, filter))];
      int sliceHiddenGeneratedCount = hideGenerated ? matchingTypeMaps.Count(typeMap => typeMap.GeneratedOnly) : 0;
      ImmutableArray<TypeNode> typeNodes =
      [
        .. matchingTypeMaps
          .Where(typeMap => !hideGenerated || !typeMap.GeneratedOnly)
          .Select(typeMap => new TypeNode(TypeKey(typeMap), typeMap)),
      ];
      hiddenGeneratedCount += sliceHiddenGeneratedCount;
      if (typeNodes.IsEmpty && (!(sliceMatches || projectMatches) || sliceHiddenGeneratedCount > 0))
      {
        continue;
      }

      bool sliceAutoOpen = filter.Length > 0 && typeNodes.Any(typeNode => Contains(typeNode.TypeMap.Name, filter));
      autoOpen |= sliceMatches || sliceAutoOpen;
      slicesBuilder.Add(new SliceNode(SliceKey(projectMap, sliceMap), sliceMap, typeNodes, sliceAutoOpen));
    }

    if (slicesBuilder.Count == 0 && !projectMatches)
    {
      return (null, hiddenGeneratedCount);
    }

    return (new ProjectNode(ProjectKey(projectMap), projectMap, slicesBuilder.ToImmutable(), filter.Length > 0 && autoOpen), hiddenGeneratedCount);
  }

  private static bool Contains(string text, string filter) => text.Contains(filter, StringComparison.OrdinalIgnoreCase);
}

public sealed record ProjectNode(string Key, ProjectMap ProjectMap, ImmutableArray<SliceNode> Slices, bool AutoOpen)
{
  public int TypeCount => Slices.Sum(sliceNode => sliceNode.Types.Length);
}

public sealed record SliceNode(string Key, SliceMap SliceMap, ImmutableArray<TypeNode> Types, bool AutoOpen);

public sealed record TypeNode(string Key, TypeMap TypeMap);

public sealed record NodeSummary(string Key, string Name, string Kind, string Location, string Title)
{
  public static NodeSummary Of(NodePath nodePath)
  {
    ArgumentNullException.ThrowIfNull(nodePath);
    if (nodePath.TypeMap is TypeMap typeMap)
    {
      return new NodeSummary(nodePath.Key, typeMap.Name, typeMap.Kind, typeMap.Location, typeMap.FullName);
    }

    ProjectMap projectMap = nodePath.ProjectMap;
    if (nodePath.SliceMap is SliceMap sliceMap)
    {
      return new NodeSummary(nodePath.Key, sliceMap.Label, "slice, " + sliceMap.SliceTier.ToString().ToLowerInvariant(), projectMap.RelativePath, projectMap.Name + " / " + sliceMap.Label);
    }

    return new NodeSummary(nodePath.Key, projectMap.Name, "project", projectMap.RelativePath, projectMap.Name);
  }
}
