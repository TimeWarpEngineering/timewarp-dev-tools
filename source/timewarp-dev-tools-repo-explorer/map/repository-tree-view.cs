#region Purpose
// What the Repo Explorer sidebar shows of a map: projects, their slices and their types left after
// the filter and the Hide tests toggle, with the counts the tree prints and the keys its nodes use.
#endregion

#region Design
// Pure: built from the map, the result's test frameworks and two RepoExplorerState choices each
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
// a type by its anchor (unique per map). NodeSummary.Find turns a key back into the one-line
// summary the detail pane shows, from the whole map, so a selection hidden by the filter still reads.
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
    ImmutableDictionary<string, ImmutableArray<string>> testFrameworks,
    string? filter,
    bool hideTests,
    bool hideGenerated = false
  )
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    ArgumentNullException.ThrowIfNull(testFrameworks);
    string trimmedFilter = (filter ?? "").Trim();
    bool filtered = trimmedFilter.Length > 0;
    ImmutableArray<ProjectNode>.Builder projectsBuilder = ImmutableArray.CreateBuilder<ProjectNode>();
    int hiddenTestCount = 0;
    int hiddenGeneratedCount = 0;
    foreach (ProjectMap projectMap in repositoryMap.Projects)
    {
      TestProjectVerdict testProjectVerdict = TestProjectRule.Classify(projectMap, testFrameworks);
      (ProjectNode? projectNode, int projectHiddenGeneratedCount) = ProjectNodeOf(projectMap, trimmedFilter, testProjectVerdict, hideGenerated);
      if (hideTests && testProjectVerdict.IsTestProject)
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

  private static (ProjectNode? ProjectNode, int HiddenGeneratedCount) ProjectNodeOf(ProjectMap projectMap, string filter, TestProjectVerdict testProjectVerdict, bool hideGenerated)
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

    return (new ProjectNode(ProjectKey(projectMap), projectMap, testProjectVerdict, slicesBuilder.ToImmutable(), filter.Length > 0 && autoOpen), hiddenGeneratedCount);
  }

  private static bool Contains(string text, string filter) => text.Contains(filter, StringComparison.OrdinalIgnoreCase);
}

public sealed record ProjectNode(string Key, ProjectMap ProjectMap, TestProjectVerdict TestProjectVerdict, ImmutableArray<SliceNode> Slices, bool AutoOpen)
{
  public int TypeCount => Slices.Sum(sliceNode => sliceNode.Types.Length);
}

public sealed record SliceNode(string Key, SliceMap SliceMap, ImmutableArray<TypeNode> Types, bool AutoOpen);

public sealed record TypeNode(string Key, TypeMap TypeMap);

public sealed record NodeSummary(string Key, string Name, string Kind, string Location, string Title)
{
  public static NodeSummary? Find(RepositoryMap? repositoryMap, string? key)
  {
    if (repositoryMap is null || string.IsNullOrEmpty(key))
    {
      return null;
    }

    foreach (ProjectMap projectMap in repositoryMap.Projects)
    {
      if (RepositoryTreeView.ProjectKey(projectMap) == key)
      {
        return new NodeSummary(key, projectMap.Name, "project", projectMap.RelativePath, projectMap.Name);
      }

      foreach (SliceMap sliceMap in projectMap.Slices)
      {
        if (RepositoryTreeView.SliceKey(projectMap, sliceMap) == key)
        {
          return new NodeSummary(key, sliceMap.Label, "slice, " + sliceMap.SliceTier.ToString().ToLowerInvariant(), projectMap.RelativePath, projectMap.Name + " / " + sliceMap.Label);
        }

        foreach (TypeMap typeMap in sliceMap.Types)
        {
          if (RepositoryTreeView.TypeKey(typeMap) == key)
          {
            return new NodeSummary(key, typeMap.Name, typeMap.Kind, typeMap.Location, typeMap.FullName);
          }
        }
      }
    }

    return null;
  }

  public static (string ProjectKey, string SliceKey)? PathOf(RepositoryMap? repositoryMap, string typeKey)
  {
    if (repositoryMap is null)
    {
      return null;
    }

    foreach (ProjectMap projectMap in repositoryMap.Projects)
    {
      foreach (SliceMap sliceMap in projectMap.Slices)
      {
        if (sliceMap.Types.Any(typeMap => RepositoryTreeView.TypeKey(typeMap) == typeKey))
        {
          return (RepositoryTreeView.ProjectKey(projectMap), RepositoryTreeView.SliceKey(projectMap, sliceMap));
        }
      }
    }

    return null;
  }
}
