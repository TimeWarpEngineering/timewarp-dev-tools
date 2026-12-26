#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package TimeWarp.Amuru
#:project $(TestsDirectory)timewarp-dev-tools-test-support/timewarp-dev-tools-test-support.csproj
#:property PublishAot=false

#region Purpose
// Check the dependency directions of the production projects after restore.
#endregion

#region Design
// Restore records direct project references and the entire package closure, including unused packages.
// I1 protects Abstractions and I2 keeps Explorer local. I4 excludes domain packages throughout.
// I6 reserves the generator for the host. I8 keeps plugins independent of Shell.
// The graph includes transitive packages. The two compiled-assembly tests separately check actual type references.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DependencyRules_
{
  using System.Text.Json;
  using TimeWarp.Amuru;
  using TimeWarp.DevTools.TestSupport;

  [TestTag("Contract")]
  public class References_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<References_Given_>();

    public static async Task RestoreGraph_Should_RespectDependencyDirections()
    {
      string repositoryRoot = TestRepository.RepoRoot();
      CommandOutput restoreCommandOutput = await DotNet.Restore()
        .WithProject(Path.Combine(repositoryRoot, "timewarp-dev-tools.slnx"))
        .WithNoValidation()
        .CaptureAsync();
      restoreCommandOutput.Success.ShouldBeTrue(restoreCommandOutput.Combined);

      const string generator = "TimeWarp.Mediator.Generators";
      const string shell = "TimeWarp.DevTools.Shell";
      string[] domains = ["Ramani", "Muundo", "Taratibu", "Ganda"];
      (string Project, string[] References, string[] Excluded, string[] Required)[] rules =
      [
        ("abstractions", [], ["TimeWarp.State", "TimeWarp.DevTools"], []),
        ("hosting", [], [], []),
        ("shell", ["abstractions"], [generator], []),
        ("state", ["abstractions"], [generator, shell], []),
        ("repo-explorer", ["abstractions"], [generator, .. DependencyRules.ExplorerExclusions], ["Microsoft.CodeAnalysis.Workspaces.MSBuild"]),
        ("diagrams", ["abstractions", "repo-explorer"], [generator, shell], []),
        ("host", ["repo-explorer", "shell"], ["TimeWarp.DevTools.State", "TimeWarp.DevTools.Diagrams"], [generator])
      ];

      string source = Path.Combine(repositoryRoot, "source");
      const string prefix = "timewarp-dev-tools-";
      Directory.GetFiles(source, "*.csproj", SearchOption.AllDirectories).Select(Path.GetFileNameWithoutExtension)
        .Order().ShouldBe(rules.Select(rule => prefix + rule.Project).Order());
      foreach ((string project, string[] references, string[] excluded, string[] required) in rules)
      {
        string assets = Path.Combine(source, prefix + project, "obj", "project.assets.json");
        File.Exists(assets).ShouldBeTrue($"Restore did not produce {assets}");
        using JsonDocument jsonDocument = JsonDocument.Parse(await File.ReadAllTextAsync(assets));
        JsonElement restoreJsonElement = jsonDocument.RootElement.GetProperty("project").GetProperty("restore");
        foreach (JsonProperty frameworkJsonProperty in restoreJsonElement.GetProperty("frameworks").EnumerateObject())
        {
          frameworkJsonProperty.Value.GetProperty("projectReferences").EnumerateObject()
            .Select(jsonProperty => Path.GetFileNameWithoutExtension(jsonProperty.Name)).Order()
            .ShouldBe(references.Select(name => prefix + name).Order(), project);
        }

        string[] libraries = [.. jsonDocument.RootElement.GetProperty("libraries").EnumerateObject().Select(jsonProperty => jsonProperty.Name.Split('/')[0])];
        foreach (string library in libraries)
        {
          string name = library.StartsWith("TimeWarp.", StringComparison.OrdinalIgnoreCase) ? library["TimeWarp.".Length..] : library;
          domains.Any(domain => name.StartsWith(domain, StringComparison.OrdinalIgnoreCase)).ShouldBeFalse($"{project} restores {library}");
          excluded.Any(item => library.StartsWith(item, StringComparison.OrdinalIgnoreCase)).ShouldBeFalse($"{project} restores {library}");
        }

        foreach (string package in required)
        {
          libraries.ShouldContain(package, project);
        }
      }
    }
  }
}
