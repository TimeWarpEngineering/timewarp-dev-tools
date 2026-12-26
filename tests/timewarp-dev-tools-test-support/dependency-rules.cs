#region Purpose
// Keep the Repo Explorer exclusions consistent across the compiled assembly and restore graph checks.
#endregion

#region Design
// Package families can contain several assemblies and subpackages.
#endregion

namespace TimeWarp.DevTools.TestSupport;

public static class DependencyRules
{
  public static readonly string[] ExplorerExclusions =
  [
    "System.Net.Http", "Microsoft.Extensions.Http", "Microsoft.Extensions.AI", "Microsoft.SemanticKernel",
    "Microsoft.ML", "ModelContextProtocol", "OpenAI", "Anthropic", "Azure.AI", "Google.GenAI",
    "OllamaSharp", "TimeWarp.DevTools.Shell"
  ];
}
