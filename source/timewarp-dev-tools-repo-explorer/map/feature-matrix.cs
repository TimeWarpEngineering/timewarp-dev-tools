#region Purpose
// What the Repo Explorer's Features by projects view shows of a map: slice labels against
// projects, the type count of each project's slice of a label, and each label's total.
#endregion

#region Design
// Task 027 (task 018 Option C, T9). Pure: built from the map, the result's test frameworks and two
// RepoExplorerState choices each render, like RepositoryTreeView.
// Columns are the projects that declare at least one type, in RepositoryMap order; a project with
// no type would be an empty column, so it is left out and EmptyProjectCount says how many. Hide
// tests drops a test project (TestProjectRule) as the sidebar does, and HiddenTestCount counts the
// ones it dropped (projects with types only).
// Rows group the shown projects' slices by SliceMap.Label. Every label but Outside slices is a row,
// sorted by its total types (most first), then by label (ordinal). The Outside slices group is its
// own row, OutsideMatrixRow, always last whatever its total: it is where a project with no slice-root
// match keeps its types. A cell is the slice of that row's label in that column's project, or
// none; a label appears once per project (a project's slices have distinct tier and id, and only
// Outside and Substrate print a fixed label), so a cell holds at most one slice.
// The filter ignores case and keeps a row whose label holds the text, the Outside slices row by
// the same test; TotalLabelCount is the rows before the filter, so the view can print "n of N".
// SlicesOf is the label view: every slice of the label across the whole map (no hide tests), in
// RepositoryMap order. FindLabel matches a label slug (NodeRoute.Slug) back to the label, first in
// map order, as NodeRoute does for projects and slices.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public sealed record FeatureMatrix
(
  ImmutableArray<MatrixColumn> Columns,
  ImmutableArray<MatrixRow> Rows,
  MatrixRow? OutsideMatrixRow,
  int TotalLabelCount,
  int HiddenTestCount,
  int EmptyProjectCount,
  bool Filtered
)
{
  public int ShownLabelCount => Rows.Length + (OutsideMatrixRow is null ? 0 : 1);

  public IEnumerable<MatrixRow> AllRows => OutsideMatrixRow is null ? Rows : Rows.Append(OutsideMatrixRow);

  public static FeatureMatrix Of
  (
    RepositoryMap repositoryMap,
    ImmutableDictionary<string, ImmutableArray<string>> testFrameworks,
    string? filter,
    bool hideTests
  )
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    ArgumentNullException.ThrowIfNull(testFrameworks);
    string trimmedFilter = (filter ?? "").Trim();
    ImmutableArray<MatrixColumn>.Builder columnsBuilder = ImmutableArray.CreateBuilder<MatrixColumn>();
    int hiddenTestCount = 0;
    int emptyProjectCount = 0;
    foreach (ProjectMap projectMap in repositoryMap.Projects)
    {
      if (projectMap.TypeCount == 0)
      {
        emptyProjectCount++;
        continue;
      }

      bool isTestProject = TestProjectRule.Classify(projectMap, testFrameworks).IsTestProject;
      if (hideTests && isTestProject)
      {
        hiddenTestCount++;
        continue;
      }

      columnsBuilder.Add(new MatrixColumn(RepositoryTreeView.ProjectKey(projectMap), projectMap, isTestProject));
    }

    ImmutableArray<MatrixColumn> columns = columnsBuilder.ToImmutable();
    List<string> labels = [];
    foreach (MatrixColumn matrixColumn in columns)
    {
      foreach (SliceMap sliceMap in matrixColumn.ProjectMap.Slices)
      {
        if (sliceMap.Types.Length > 0 && !labels.Contains(sliceMap.Label, StringComparer.Ordinal))
        {
          labels.Add(sliceMap.Label);
        }
      }
    }

    List<MatrixRow> rows = [.. labels.Select(label => RowOf(columns, label))];
    MatrixRow? outsideMatrixRow = rows.FirstOrDefault(matrixRow => matrixRow.IsOutside);
    int totalLabelCount = rows.Count;
    bool filtered = trimmedFilter.Length > 0;
    ImmutableArray<MatrixRow> sortedRows =
    [
      .. rows
        .Where(matrixRow => !matrixRow.IsOutside && Matches(matrixRow.Label, trimmedFilter))
        .OrderByDescending(matrixRow => matrixRow.Total)
        .ThenBy(matrixRow => matrixRow.Label, StringComparer.Ordinal),
    ];
    return new FeatureMatrix
    (
      columns,
      sortedRows,
      outsideMatrixRow is not null && Matches(outsideMatrixRow.Label, trimmedFilter) ? outsideMatrixRow : null,
      totalLabelCount,
      hiddenTestCount,
      emptyProjectCount,
      filtered
    );
  }

  public static ImmutableArray<(ProjectMap ProjectMap, SliceMap SliceMap)> SlicesOf(RepositoryMap repositoryMap, string label)
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    ArgumentNullException.ThrowIfNull(label);
    return
    [
      .. repositoryMap.Projects.SelectMany
      (
        projectMap => projectMap.Slices
          .Where(sliceMap => string.Equals(sliceMap.Label, label, StringComparison.Ordinal))
          .Select(sliceMap => (projectMap, sliceMap))
      ),
    ];
  }

  public static string? FindLabel(RepositoryMap repositoryMap, string labelSlug)
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    return repositoryMap.Projects
      .SelectMany(projectMap => projectMap.Slices)
      .Select(sliceMap => sliceMap.Label)
      .FirstOrDefault(label => NodeRoute.Slug(label) == labelSlug);
  }

  private static MatrixRow RowOf(ImmutableArray<MatrixColumn> columns, string label)
  {
    ImmutableArray<MatrixCell> cells =
    [
      .. columns.Select
      (
        matrixColumn => matrixColumn.ProjectMap.Slices.FirstOrDefault(sliceMap => string.Equals(sliceMap.Label, label, StringComparison.Ordinal)) is SliceMap sliceMap
          ? new MatrixCell(matrixColumn.ProjectMap, sliceMap)
          : new MatrixCell(matrixColumn.ProjectMap, null)
      ),
    ];
    bool isOutside = cells.Any(matrixCell => matrixCell.SliceMap?.SliceTier == SliceTier.Outside);
    return new MatrixRow(label, cells, cells.Sum(matrixCell => matrixCell.Count), isOutside);
  }

  private static bool Matches(string label, string filter) =>
    filter.Length == 0 || label.Contains(filter, StringComparison.OrdinalIgnoreCase);
}

public sealed record MatrixColumn(string Key, ProjectMap ProjectMap, bool IsTestProject);

public sealed record MatrixRow(string Label, ImmutableArray<MatrixCell> Cells, int Total, bool IsOutside);

public sealed record MatrixCell(ProjectMap ProjectMap, SliceMap? SliceMap)
{
  public int Count => SliceMap?.Types.Length ?? 0;
}
