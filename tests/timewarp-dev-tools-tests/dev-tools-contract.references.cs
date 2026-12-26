#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-abstractions/timewarp-dev-tools-abstractions.csproj
#:property PublishAot=false

#region Purpose
// The plugin contract assembly references no TimeWarp.State package and no shell or plugin assembly.
#endregion

#region Design
// Check actual type usage alongside the separate dependency graph test.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DevToolsContract_
{
  using System.Reflection;
  using TimeWarp.DevTools;

  [TestTag("Contract")]
  public class References_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<References_Given_>();

    public static async Task CompiledAssembly_Should_ReferenceNoTimeWarpAssembly()
    {
      string[] names = [.. typeof(DevToolsPlugin).Assembly.GetReferencedAssemblies().Select(assemblyName => assemblyName.Name ?? "")];

      names.ShouldNotBeEmpty();
      names.ShouldAllBe(name => !name.StartsWith("TimeWarp.", StringComparison.Ordinal));
      await Task.CompletedTask;
    }
  }
}
