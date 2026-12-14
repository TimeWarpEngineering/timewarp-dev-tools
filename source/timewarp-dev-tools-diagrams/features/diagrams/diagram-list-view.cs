#region Purpose
// What the Diagrams sidebar shows of a catalog: the entries left after the filter and the test-model
// toggle, grouped by kind, with the counts the sidebar prints.
#endregion

#region Design
// Pure: built from the catalog and the two DiagramsState choices each render, so it never goes stale
// across a live reload. The filter matches the name or the relative path, ignoring case. A test model
// (DiagramEntry.IsTestModel) is dropped while HideTestModels is on, and HiddenTestCount says how many
// the filter would otherwise have shown, so nothing disappears silently. A kind with no entry left is
// not listed. ShownCount is the entries listed; TotalCount is every entry in the catalog.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

public sealed record DiagramListView(ImmutableArray<DiagramListGroup> Groups, int ShownCount, int TotalCount, int HiddenTestCount)
{
  public static DiagramListView Of(DiagramCatalog diagramCatalog, string? filter, bool hideTestModels)
  {
    ArgumentNullException.ThrowIfNull(diagramCatalog);
    string trimmedFilter = (filter ?? "").Trim();
    ImmutableArray<DiagramListGroup>.Builder groupsBuilder = ImmutableArray.CreateBuilder<DiagramListGroup>();
    int shownCount = 0;
    int hiddenTestCount = 0;
    foreach (IGrouping<DiagramKind, DiagramEntry> kindGrouping in diagramCatalog.Groups())
    {
      ImmutableArray<DiagramEntry>.Builder entriesBuilder = ImmutableArray.CreateBuilder<DiagramEntry>();
      foreach (DiagramEntry diagramEntry in kindGrouping.Where(diagramEntry => Matches(diagramEntry, trimmedFilter)))
      {
        if (hideTestModels && diagramEntry.IsTestModel)
        {
          hiddenTestCount++;
          continue;
        }

        entriesBuilder.Add(diagramEntry);
      }

      if (entriesBuilder.Count > 0)
      {
        shownCount += entriesBuilder.Count;
        groupsBuilder.Add(new DiagramListGroup(kindGrouping.Key, entriesBuilder.ToImmutable()));
      }
    }

    return new DiagramListView(groupsBuilder.ToImmutable(), shownCount, diagramCatalog.Entries.Length, hiddenTestCount);
  }

  public static bool Matches(DiagramEntry diagramEntry, string filter)
  {
    ArgumentNullException.ThrowIfNull(diagramEntry);
    return string.IsNullOrEmpty(filter)
      || diagramEntry.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
      || (diagramEntry.RelativePath?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false);
  }
}

public sealed record DiagramListGroup(DiagramKind DiagramKind, ImmutableArray<DiagramEntry> Entries);
