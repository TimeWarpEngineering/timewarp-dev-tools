#region Purpose
// The Repo Explorer jump box's search (task 025): every type, route, slice and project of a map as
// one flat list of entries, and the ranked, scoped, capped search over it.
#endregion

#region Design
// Task 018's Option B (search first) lost as a frame and won as the filter's upgrade (T7). Built
// once per map (JumpIndex.Of) and searched on every keystroke, so a search is one pass over the
// entries with no allocation per entry that does not match: about 4,000 types on
// timewarp-architecture.
// Each entry carries the texts it matches on: a type its short name, a route its template and its
// label (VERB template), a slice its label, a project its name. Matching ignores case. The match
// class of an entry is the best over its texts, in this order: Exact (the text is the query),
// Prefix, Substring, then Initials: the query's letters and digits begin the text's capital
// initials (CRH, crh and CR find CreateRoleHandler; tdt finds timewarp-dev-tools, a word after a
// separator starts an initial too). Ties in a class break by the project's order in the map
// (RepositoryMap.Projects), then by display name (ignoring case, then ordinal), then kind and key,
// so the order is total and stable.
// A route's project is the one whose Routes list holds it; its project › slice and path:line are
// its request type's (the line the request type is declared on). A slice's location is its project file.
// Scopes: Counts holds the matches of every kind, whatever the scopes, so a scope chip says what
// turning it on would add; Total is the matches in the scopes on, and Hits is the first `cap` of
// those. Hide tests and the sidebar filter do not apply: the box searches the whole map, and
// opening a node in a test project turns Hide tests off (FollowRoute).
// JumpEntry.Where is "project › slice", or the project alone for a project or a slice. Totals are
// every entry of each kind: the chip counts while the query is empty, when nothing is searched.
// InitialsOf: the first letter or digit, each upper-case letter after a lower-case letter or digit,
// an upper-case letter that starts a word after a run of capitals (the R of HTTPRequest), and the
// first letter or digit after a separator, all upper-cased; InitialsQuery keeps the query's letters
// and digits, upper-cased.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public enum JumpKind
{
  Type,
  Route,
  Slice,
  Project,
}

public enum JumpMatch
{
  Exact,
  Prefix,
  Substring,
  Initials,
}

public sealed record JumpEntry
(
  JumpKind JumpKind,
  string Key,
  string Name,
  string Title,
  string ProjectName,
  string? SliceLabel,
  string Location,
  string SubPath,
  int ProjectOrder,
  ImmutableArray<string> SearchTexts,
  ImmutableArray<string> Initials
)
{
  public string Where => SliceLabel is null ? ProjectName : ProjectName + " › " + SliceLabel;
}

public sealed record JumpHit(JumpEntry JumpEntry, JumpMatch JumpMatch);

public sealed record JumpResult
(
  string Query,
  ImmutableArray<JumpHit> Hits,
  ImmutableDictionary<JumpKind, int> Counts,
  int Total
)
{
  public int CountOf(JumpKind jumpKind) => Counts.GetValueOrDefault(jumpKind);
}

public sealed class JumpIndex
{
  public const int DefaultCap = 50;

  public static readonly ImmutableArray<JumpKind> Kinds = [JumpKind.Type, JumpKind.Route, JumpKind.Slice, JumpKind.Project];

  private JumpIndex(RepositoryMap repositoryMap, ImmutableArray<JumpEntry> entries)
  {
    RepositoryMap = repositoryMap;
    Entries = entries;
    Totals = Kinds.ToImmutableDictionary(jumpKind => jumpKind, jumpKind => entries.Count(jumpEntry => jumpEntry.JumpKind == jumpKind));
  }

  public RepositoryMap RepositoryMap { get; }

  public ImmutableArray<JumpEntry> Entries { get; }

  public ImmutableDictionary<JumpKind, int> Totals { get; }

  public static JumpIndex Of(RepositoryMap repositoryMap)
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    ImmutableArray<JumpEntry>.Builder entriesBuilder = ImmutableArray.CreateBuilder<JumpEntry>();
    Dictionary<string, (ProjectMap ProjectMap, SliceMap SliceMap)> typeHomes = new(StringComparer.Ordinal);
    for (int projectOrder = 0; projectOrder < repositoryMap.Projects.Length; projectOrder++)
    {
      ProjectMap projectMap = repositoryMap.Projects[projectOrder];
      entriesBuilder.Add
      (
        NewEntry
        (
          JumpKind.Project, RepositoryTreeView.ProjectKey(projectMap), projectMap.Name, projectMap.RelativePath, projectMap.Name, null,
          projectMap.RelativePath, NodeRoute.ProjectSubPath(projectMap), projectOrder, [projectMap.Name]
        )
      );
      foreach (SliceMap sliceMap in projectMap.Slices)
      {
        entriesBuilder.Add
        (
          NewEntry
          (
            JumpKind.Slice, RepositoryTreeView.SliceKey(projectMap, sliceMap), sliceMap.Label, "Slice, " + sliceMap.SliceTier.ToString().ToLowerInvariant(),
            projectMap.Name, null, projectMap.RelativePath, NodeRoute.SliceSubPath(projectMap, sliceMap), projectOrder, [sliceMap.Label]
          )
        );
        foreach (TypeMap typeMap in sliceMap.Types)
        {
          typeHomes.TryAdd(typeMap.Anchor, (projectMap, sliceMap));
          entriesBuilder.Add
          (
            NewEntry
            (
              JumpKind.Type, RepositoryTreeView.TypeKey(typeMap), typeMap.Name, typeMap.FullName, projectMap.Name, sliceMap.Label,
              typeMap.Location, NodeRoute.TypeSubPath(typeMap), projectOrder, [typeMap.Name]
            )
          );
        }
      }
    }

    for (int projectOrder = 0; projectOrder < repositoryMap.Projects.Length; projectOrder++)
    {
      ProjectMap projectMap = repositoryMap.Projects[projectOrder];
      foreach (RouteMap routeMap in projectMap.Routes)
      {
        string label = RoutePath.Label(routeMap);
        (ProjectMap ProjectMap, SliceMap SliceMap)? home = typeHomes.TryGetValue(routeMap.RequestTypeMap.Anchor, out (ProjectMap ProjectMap, SliceMap SliceMap) found) ? found : null;
        string title = routeMap.HandlerTypeMap is TypeMap handlerTypeMap
          ? routeMap.RequestTypeMap.Name + " → " + handlerTypeMap.Name
          : routeMap.RequestTypeMap.Name + " → no handler";
        entriesBuilder.Add
        (
          NewEntry
          (
            JumpKind.Route, RoutePath.RouteKey(routeMap), label, title, home?.ProjectMap.Name ?? projectMap.Name, home?.SliceMap.Label,
            routeMap.RequestTypeMap.Location, NodeRoute.RouteSubPath(routeMap), projectOrder, [routeMap.Template, label]
          )
        );
      }
    }

    return new JumpIndex(repositoryMap, entriesBuilder.ToImmutable());
  }

  public JumpResult Search(string? query, IReadOnlySet<JumpKind>? scopeReadOnlySet = null, int cap = DefaultCap)
  {
    string trimmedQuery = (query ?? "").Trim();
    if (trimmedQuery.Length == 0)
    {
      return new JumpResult(trimmedQuery, [], Totals, 0);
    }

    string initialsQuery = InitialsQuery(trimmedQuery);
    Dictionary<JumpKind, int> counts = Kinds.ToDictionary(jumpKind => jumpKind, _ => 0);
    List<JumpHit> jumpHits = [];
    foreach (JumpEntry jumpEntry in Entries)
    {
      if (MatchOf(jumpEntry, trimmedQuery, initialsQuery) is not JumpMatch jumpMatch)
      {
        continue;
      }

      counts[jumpEntry.JumpKind]++;
      if (scopeReadOnlySet is null || scopeReadOnlySet.Contains(jumpEntry.JumpKind))
      {
        jumpHits.Add(new JumpHit(jumpEntry, jumpMatch));
      }
    }

    jumpHits.Sort(Compare);
    return new JumpResult(trimmedQuery, [.. jumpHits.Take(Math.Max(0, cap))], counts.ToImmutableDictionary(), jumpHits.Count);
  }

  public static JumpMatch? MatchOf(JumpEntry jumpEntry, string query, string initialsQuery)
  {
    ArgumentNullException.ThrowIfNull(jumpEntry);
    ArgumentNullException.ThrowIfNull(query);
    ArgumentNullException.ThrowIfNull(initialsQuery);
    JumpMatch? bestJumpMatch = null;
    foreach (string searchText in jumpEntry.SearchTexts)
    {
      int index = searchText.IndexOf(query, StringComparison.OrdinalIgnoreCase);
      JumpMatch? jumpMatch = index switch
      {
        0 when searchText.Length == query.Length => JumpMatch.Exact,
        0 => JumpMatch.Prefix,
        > 0 => JumpMatch.Substring,
        _ => null,
      };
      if (jumpMatch is JumpMatch foundJumpMatch && (bestJumpMatch is null || foundJumpMatch < bestJumpMatch))
      {
        bestJumpMatch = foundJumpMatch;
      }
    }

    if (bestJumpMatch is not null || initialsQuery.Length == 0)
    {
      return bestJumpMatch;
    }

    foreach (string initials in jumpEntry.Initials)
    {
      if (initials.StartsWith(initialsQuery, StringComparison.Ordinal))
      {
        return JumpMatch.Initials;
      }
    }

    return null;
  }

  public static string InitialsOf(string text)
  {
    ArgumentNullException.ThrowIfNull(text);
    StringBuilder stringBuilder = new();
    for (int index = 0; index < text.Length; index++)
    {
      char character = text[index];
      if (!char.IsLetterOrDigit(character))
      {
        continue;
      }

      char? previous = index > 0 ? text[index - 1] : null;
      char? next = index + 1 < text.Length ? text[index + 1] : null;
      bool startsWord =
        previous is not char previousCharacter
        || !char.IsLetterOrDigit(previousCharacter)
        || (char.IsUpper(character) && !char.IsUpper(previousCharacter))
        || (char.IsUpper(character) && char.IsUpper(previousCharacter) && next is char nextCharacter && char.IsLower(nextCharacter));
      if (startsWord)
      {
        stringBuilder.Append(char.ToUpperInvariant(character));
      }
    }

    return stringBuilder.ToString();
  }

  public static string InitialsQuery(string query)
  {
    ArgumentNullException.ThrowIfNull(query);
    StringBuilder stringBuilder = new(query.Length);
    foreach (char character in query)
    {
      if (char.IsLetterOrDigit(character))
      {
        stringBuilder.Append(char.ToUpperInvariant(character));
      }
    }

    return stringBuilder.ToString();
  }

  private static JumpEntry NewEntry
  (
    JumpKind jumpKind,
    string key,
    string name,
    string title,
    string projectName,
    string? sliceLabel,
    string location,
    string subPath,
    int projectOrder,
    ImmutableArray<string> searchTexts
  ) =>
    new(jumpKind, key, name, title, projectName, sliceLabel, location, subPath, projectOrder, searchTexts, [.. searchTexts.Select(InitialsOf).Distinct()]);

  private static int Compare(JumpHit leftJumpHit, JumpHit rightJumpHit)
  {
    int order = leftJumpHit.JumpMatch.CompareTo(rightJumpHit.JumpMatch);
    if (order == 0)
    {
      order = leftJumpHit.JumpEntry.ProjectOrder.CompareTo(rightJumpHit.JumpEntry.ProjectOrder);
    }

    if (order == 0)
    {
      order = StringComparer.OrdinalIgnoreCase.Compare(leftJumpHit.JumpEntry.Name, rightJumpHit.JumpEntry.Name);
    }

    if (order == 0)
    {
      order = StringComparer.Ordinal.Compare(leftJumpHit.JumpEntry.Name, rightJumpHit.JumpEntry.Name);
    }

    if (order == 0)
    {
      order = leftJumpHit.JumpEntry.JumpKind.CompareTo(rightJumpHit.JumpEntry.JumpKind);
    }

    return order != 0 ? order : StringComparer.Ordinal.Compare(leftJumpHit.JumpEntry.Key, rightJumpHit.JumpEntry.Key);
  }
}
