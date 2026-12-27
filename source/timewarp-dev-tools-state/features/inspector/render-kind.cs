#region Purpose
// Identifies the rendering phase reported by a store.
#endregion

#region Design
// Missing and unrecognized tags use Unknown.
#endregion

namespace TimeWarp.DevTools.State.Features.Inspector;

public enum RenderKind
{
  Unknown,
  Prerender,
  Interactive
}
