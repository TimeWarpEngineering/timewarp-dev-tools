#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:property PublishAot=false

#region Purpose
// The repo explorer stays local: its assembly references no HTTP client, no AI package, and not the shell.
#endregion

#region Design
// Two views of the same rule, as in dev-tools-contract.references.cs. The compiled assembly's
// references catch a type the plugin uses. The restore graph (obj/project.assets.json) catches a
// package the plugin pulls in without using it, including a transitive one. Paths come from this
// file's [CallerFilePath]; the tests props turn ContinuousIntegrationBuild off so that path is real.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerReferences_
{
  using System.Text.Json;
  using TimeWarp.DevTools.RepoExplorer;

  [TestTag("RepoExplorer")]
  public class References_Given_
  {
    private static readonly string[] ForbiddenAssemblyNames =
    [
      "System.Net.Http",
      "System.Net.Http.Json",
      "Microsoft.Extensions.Http",
      "TimeWarp.DevTools.Shell",
    ];

    private static readonly string[] ForbiddenPackagePrefixes =
    [
      "System.Net.Http",
      "Microsoft.Extensions.Http",
      "Microsoft.Extensions.AI",
      "Microsoft.SemanticKernel",
      "Microsoft.ML",
      "ModelContextProtocol",
      "OpenAI",
      "Anthropic",
      "Azure.AI",
      "Google.GenAI",
      "OllamaSharp",
      "TimeWarp.DevTools.Shell",
    ];

    [ModuleInitializer]
    internal static void Register() => RegisterTests<References_Given_>();

    public static async Task CompiledAssembly_Should_ReferenceNoHttpClientOrShell()
    {
      string[] names = [.. typeof(RepoExplorerPlugin).Assembly.GetReferencedAssemblies().Select(assemblyName => assemblyName.Name ?? "")];

      names.ShouldNotBeEmpty();
      names.ShouldContain("Microsoft.CodeAnalysis.Workspaces.MSBuild");
      foreach (string forbidden in ForbiddenAssemblyNames)
      {
        names.ShouldNotContain(forbidden);
      }

      names.ShouldAllBe(name => !ForbiddenPackagePrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)));
      await Task.CompletedTask;
    }

    public static async Task RestoreGraph_Should_HaveNoHttpClientOrAiPackage()
    {
      string assets = Path.Combine(RepoRoot(), "source", "timewarp-dev-tools-repo-explorer", "obj", "project.assets.json");
      File.Exists(assets).ShouldBeTrue($"Restore output not found: {assets}");

      using JsonDocument jsonDocument = JsonDocument.Parse(await File.ReadAllTextAsync(assets));
      string[] libraries = [.. jsonDocument.RootElement.GetProperty("libraries").EnumerateObject().Select(jsonProperty => jsonProperty.Name)];

      libraries.ShouldContain(library => library.StartsWith("Microsoft.CodeAnalysis.Workspaces.MSBuild/", StringComparison.Ordinal));
      libraries.ShouldAllBe(library => !ForbiddenPackagePrefixes.Any(prefix => library.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)));
    }

    private static string RepoRoot([CallerFilePath] string callerPath = "")
    {
      DirectoryInfo? directoryInfo = new FileInfo(callerPath).Directory;
      while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-dev-tools.slnx")))
      {
        directoryInfo = directoryInfo.Parent;
      }

      return directoryInfo?.FullName ?? throw new InvalidOperationException($"No timewarp-dev-tools.slnx above {callerPath}.");
    }
  }
}
