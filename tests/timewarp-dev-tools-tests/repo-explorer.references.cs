#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:project $(TestsDirectory)timewarp-dev-tools-test-support/timewarp-dev-tools-test-support.csproj
#:property PublishAot=false

#region Purpose
// The repo explorer stays local: its assembly references no HTTP client, no AI package, and not the shell.
#endregion

#region Design
// Check actual type usage alongside the separate dependency graph test.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerReferences_
{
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

      names.ShouldAllBe(name => !TimeWarp.DevTools.TestSupport.DependencyRules.ExplorerExclusions.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)));
      await Task.CompletedTask;
    }
  }
}
