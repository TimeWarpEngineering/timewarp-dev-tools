#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:property PublishAot=false

#region Purpose
// Verify that project and handwritten type links open their own map entries (task 050).
#endregion

#region Design
// The in-memory solution has two targets for app-a and a second copy of Clock in app-b.
// Each Clock contains an extension block that must not count as another type.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepositoryMapBuilderLinks_
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.RepoExplorer.Map;

  [TestTag("RepoExplorer")]
  public class Links_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Links_Given_>();

    public static async Task MapBuilder_Should_LinkHandwrittenNamesakesAndIgnoreExtensionBlocksAndTargetSuffixes()
    {
      string repositoryRoot = Path.GetTempPath();
      using AdhocWorkspace adhocWorkspace = new();
      foreach ((string name, string target) in new[] { ("app-a", "net10.0"), ("app-a", "net11.0"), ("app-b", "net11.0") })
      {
        Project project = adhocWorkspace.AddProject(ProjectInfo.Create
        (
          ProjectId.CreateNewId(), VersionStamp.Default, $"{name} ({target})", name, LanguageNames.CSharp,
          filePath: Path.Combine(repositoryRoot, name + ".csproj")
        ));
        adhocWorkspace.AddDocument(project.Id, "clock.cs", SourceText.From("""
          namespace App.Shared;
          public static class Clock
          {
            extension(string value) { public int Size => value.Length; }
          }
          """));
      }

      using RepositoryLoad repositoryLoad = RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "apps.slnx"), [], null);
      RepositoryMap repositoryMap = await RepositoryMapBuilder.BuildAsync(repositoryRoot, repositoryLoad, null, CancellationToken.None);

      repositoryMap.Projects.Select(projectMap => projectMap.Name).ShouldBe(["app-a", "app-b"]);
      repositoryMap.TypeCount.ShouldBe(2);
      foreach ((string name, string suffix) in new[] { ("app-a", ""), ("app-b", "-2") })
      {
        ProjectMap projectMap = repositoryMap.Projects.Single(candidateProjectMap => candidateProjectMap.Name == name);
        NodeRoute.ProjectSubPath(projectMap).ShouldBe("projects/" + name);
        NodeRoute.Match(repositoryMap, "projects/" + name).ShouldBeOfType<NodeRouteMatch.Node>().NodePath.ProjectMap.ShouldBe(projectMap);
        TypeMap clockTypeMap = projectMap.Slices.SelectMany(sliceMap => sliceMap.Types).Single();
        clockTypeMap.FullName.ShouldBe("App.Shared.Clock");
        string link = "types/app-shared-clock" + suffix;
        NodeRoute.TypeSubPath(clockTypeMap).ShouldBe(link);
        NodePath nodePath = NodeRoute.Match(repositoryMap, link).ShouldBeOfType<NodeRouteMatch.Node>().NodePath;
        (nodePath.ProjectMap, nodePath.TypeMap).ShouldBe((projectMap, clockTypeMap));
      }
    }
  }
}
