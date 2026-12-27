#region Purpose
// Selects the inspector detail panel.
#endregion

#region Design
// The tab strip and its action share these choices.
#endregion

namespace TimeWarp.DevTools.State.Features.Inspector;

public enum DetailTab
{
  Action,
  State,
  Diff,
  Manifest
}
