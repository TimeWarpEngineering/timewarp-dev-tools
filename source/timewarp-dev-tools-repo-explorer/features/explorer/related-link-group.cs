#region Purpose
// One heading of related links in a type or slice pane: a contributor group's links and the notes
// of the contributors in it that failed.
#endregion

#region Design
// Task 029. Contributors that share a Group name share one heading, in registration order. Failures
// holds a short note per contributor that threw or did not answer in time; the pane shows the
// heading when it has a link or a note, and no heading otherwise. The state clone shares the
// array of groups because each group and its links and failures are immutable.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

public sealed record RelatedLinkGroup(string Group, ImmutableArray<RelatedLink> Links, ImmutableArray<string> Failures)
{
  public bool Shown => !Links.IsDefaultOrEmpty || !Failures.IsDefaultOrEmpty;
}
