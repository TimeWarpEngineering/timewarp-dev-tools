#region Purpose
// The rule for a plugin id: kebab-case, so it is a valid single route segment.
#endregion

#region Design
// Lowercase letters and digits in hyphen-separated words. No leading, trailing, or double hyphen.
// That excludes every reserved prefix the shell uses (_devtools, _framework, _content).
#endregion

namespace TimeWarp.DevTools;

public static partial class DevToolsPluginId
{
  public const string Pattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

  public static bool IsValid(string? id) => id is not null && IdRegex().IsMatch(id);

  [GeneratedRegex(Pattern, RegexOptions.CultureInvariant)]
  private static partial Regex IdRegex();
}
