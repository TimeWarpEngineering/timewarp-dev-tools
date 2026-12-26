#region Purpose
// How the Repo Explorer page prints counts and times.
#endregion

#region Design
// Invariant culture with group separators, so the server renders the same text in any host culture.
// Shared by the page and its detail pane, which are separate components. LoadStage and Seconds are
// the loading line's text (task 024): a stage with no count says only what runs; mapping adds n of N.
// SliceRootHint is the hint on a project whose slice root matches no namespace (task 026): the root it
// looked for and the property that fixes it.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Components;

internal static class DisplayText
{
  public static string Bool(bool value) => value ? "true" : "false";

  public static string Count(int count, string one, string many) =>
    Number(count) + " " + (count == 1 ? one : many);

  public static string Number(int count) => count.ToString("N0", CultureInfo.InvariantCulture);

  public static string Milliseconds(TimeSpan timeSpan) =>
    timeSpan.TotalMilliseconds.ToString("N0", CultureInfo.InvariantCulture) + " ms";

  public static string Seconds(TimeSpan timeSpan) =>
    Math.Floor(timeSpan.TotalSeconds).ToString("N0", CultureInfo.InvariantCulture) + " s";

  public static string LoadStage(RepositoryLoadProgress repositoryLoadProgress)
  {
    ArgumentNullException.ThrowIfNull(repositoryLoadProgress);
    return repositoryLoadProgress.RepositoryLoadStage switch
    {
      RepositoryLoadStage.OpeningSolution => "Opening the solution...",
      RepositoryLoadStage.DesignTimeBuild => repositoryLoadProgress.Completed ? "Design-time build done." : "Running the design-time build...",
      RepositoryLoadStage.MappingProjects =>
        "Mapping projects: " + Number(repositoryLoadProgress.Done) + " of " + Number(repositoryLoadProgress.Total) + " done...",
      _ => "Loading the repository...",
    };
  }

  public const string SliceRootMark = "unmatched root";

  public static string SliceRootHint(Map.ProjectMap projectMap)
  {
    ArgumentNullException.ThrowIfNull(projectMap);
    return "Slice root " + projectMap.SliceRoot + " matches no namespace in this project; set TimeWarpSliceRoot.";
  }

  public static string Tier(SliceTier sliceTier) => sliceTier.ToString().ToLowerInvariant();
}
