#region Purpose
// One kind of diagram the sidebar groups by: its slug, its heading, and where its group sits.
#endregion

#region Design
// Open, not an enum: the platform knows no diagram kind. A provider package (a domain's Ramani or
// Muundo provider, say) declares its kinds as static instances and returns them from its readers.
// Two kinds are the same when their Slug, Title and Order match (record equality), so a reader that
// returns its static instance groups with the other readers of that kind.
// Slug is the stable id: it prefixes entry ids (DiagramEntry.IdFor), the page's data-kind attributes,
// and download names, so it is lower-case kebab and never changes for a kind. Title is the sidebar
// heading. Order places the group: lower first, then by Slug. A solution-wide overview (a package
// diagram) takes a low Order so it leads the list.
// A plain positional record with no constructor checks: TimeWarp.State's generated clone of
// DiagramsState builds each DiagramKind with default arguments and then copies the values in, so
// a constructor that rejects null would throw on every page action.
#endregion

namespace TimeWarp.DevTools.Diagrams.Catalog;

public sealed record DiagramKind(string Slug, string Title, int Order)
{
  public override string ToString() => Slug;
}
