#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:property PublishAot=false

#region Purpose
// The repo explorer's test-project rule (task 018, decision D4): a test framework package among a
// project's evaluated references, else a path under tests/ or a name ending -tests.
#endregion

#region Design
// Reference paths are NuGet packages-folder paths ({id}/{version}/lib|ref/{tfm}/{file}), the shape
// a design-time build resolves a package reference to. Microsoft.NET.Test.Sdk ships no assembly, so
// its testhost dependency stands for it. Classify takes the frameworks TestProjectRule.ReadFrameworks
// found per relative path; Disagrees marks the projects D4's measurement lists.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestProjectRule_
{
  using System.Collections.Immutable;
  using TimeWarp.DevTools.RepoExplorer.Map;

  [TestTag("RepoExplorer")]
  public class Classify_Given_
  {
    private const string Packages = "/home/dev/.nuget/packages/";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Classify_Given_>();

    public static async Task PackagesFolderPath_Should_YieldThePackageId()
    {
      TestProjectRule.PackageIdOf(Packages + "timewarp.jaribu/1.0.0-beta.9/lib/net10.0/TimeWarp.Jaribu.dll").ShouldBe("timewarp.jaribu");
      TestProjectRule.PackageIdOf(Packages + "xunit.assert/2.9.3/lib/net6.0/xunit.assert.dll").ShouldBe("xunit.assert");
      TestProjectRule.PackageIdOf("C:\\Users\\dev\\.nuget\\packages\\nunit\\4.3.2\\lib\\net8.0\\nunit.framework.dll").ShouldBe("nunit");
      TestProjectRule.PackageIdOf("/usr/share/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.0/ref/net10.0/System.Runtime.dll").ShouldBe("Microsoft.NETCore.App.Ref");
      TestProjectRule.PackageIdOf("/repo/artifacts/bin/sample-contracts/debug/sample-contracts.dll").ShouldBeNull();
      await Task.CompletedTask;
    }

    public static async Task PackageIds_Should_MapToTheirFramework()
    {
      TestProjectRule.FrameworkOf("microsoft.net.test.sdk").ShouldBe("Microsoft.NET.Test.Sdk");
      TestProjectRule.FrameworkOf("microsoft.testplatform.testhost").ShouldBe("Microsoft.NET.Test.Sdk");
      TestProjectRule.FrameworkOf("timewarp.jaribu").ShouldBe("TimeWarp.Jaribu");
      TestProjectRule.FrameworkOf("timewarp.jaribu.testingplatform").ShouldBe("TimeWarp.Jaribu");
      TestProjectRule.FrameworkOf("xunit.extensibility.core").ShouldBe("xunit");
      TestProjectRule.FrameworkOf("xunit.v3.core").ShouldBe("xunit");
      TestProjectRule.FrameworkOf("nunit").ShouldBe("NUnit");
      TestProjectRule.FrameworkOf("mstest.testframework").ShouldBe("MSTest");
      TestProjectRule.FrameworkOf("timewarp.jaribuextra").ShouldBeNull();
      TestProjectRule.FrameworkOf("microsoft.testplatform.objectmodel").ShouldBeNull();
      TestProjectRule.FrameworkOf("shouldly").ShouldBeNull();
      await Task.CompletedTask;
    }

    public static async Task References_Should_ListEachFrameworkOnceInRuleOrder()
    {
      ImmutableArray<string> frameworks = TestProjectRule.FrameworksOf
      (
        [
          Packages + "xunit.core/2.9.3/lib/net6.0/xunit.core.dll",
          Packages + "shouldly/4.3.0/lib/net8.0/Shouldly.dll",
          Packages + "microsoft.testplatform.testhost/18.13.0/lib/net8.0/testhost.dll",
          Packages + "xunit.assert/2.9.3/lib/net6.0/xunit.assert.dll",
        ]
      );

      frameworks.ShouldBe(["Microsoft.NET.Test.Sdk", "xunit"]);
      TestProjectRule.FrameworksOf([Packages + "shouldly/4.3.0/lib/net8.0/Shouldly.dll"]).ShouldBeEmpty();
      await Task.CompletedTask;
    }

    public static async Task PathRule_Should_MatchATestsFolderOrATestsSuffix()
    {
      TestProjectRule.IsTestPath("tests/app-tests/app-tests.csproj", "app-tests").ShouldBeTrue();
      TestProjectRule.IsTestPath("source/app/tests/app-checks/app-checks.csproj", "app-checks").ShouldBeTrue();
      TestProjectRule.IsTestPath("source/app-tests/app-tests.csproj", "app-tests").ShouldBeTrue();
      TestProjectRule.IsTestPath("source/app/app.csproj", "app").ShouldBeFalse();
      TestProjectRule.IsTestPath("source/testsuite/testsuite.csproj", "testsuite").ShouldBeFalse();
      await Task.CompletedTask;
    }

    public static async Task Classify_Should_TakeEitherHalfAndMarkDisagreement()
    {
      ImmutableDictionary<string, ImmutableArray<string>> frameworks = ImmutableDictionary.CreateRange
      (
        StringComparer.Ordinal,
        [
          new KeyValuePair<string, ImmutableArray<string>>("tests/app-tests/app-tests.csproj", ["TimeWarp.Jaribu"]),
          new KeyValuePair<string, ImmutableArray<string>>("source/app-specs/app-specs.csproj", ["xunit"]),
        ]
      );

      TestProjectVerdict bothTestProjectVerdict = TestProjectRule.Classify(Project("app-tests", "tests/app-tests/app-tests.csproj"), frameworks);
      bothTestProjectVerdict.IsTestProject.ShouldBeTrue();
      bothTestProjectVerdict.Disagrees.ShouldBeFalse();
      bothTestProjectVerdict.Reason.ShouldBe("references TimeWarp.Jaribu");

      TestProjectVerdict referenceOnlyTestProjectVerdict = TestProjectRule.Classify(Project("app-specs", "source/app-specs/app-specs.csproj"), frameworks);
      referenceOnlyTestProjectVerdict.IsTestProject.ShouldBeTrue();
      referenceOnlyTestProjectVerdict.ByPath.ShouldBeFalse();
      referenceOnlyTestProjectVerdict.Disagrees.ShouldBeTrue();

      TestProjectVerdict pathOnlyTestProjectVerdict = TestProjectRule.Classify(Project("legacy-checks", "tests/legacy-checks/legacy-checks.csproj"), frameworks);
      pathOnlyTestProjectVerdict.IsTestProject.ShouldBeTrue();
      pathOnlyTestProjectVerdict.ByReference.ShouldBeFalse();
      pathOnlyTestProjectVerdict.Disagrees.ShouldBeTrue();
      pathOnlyTestProjectVerdict.Reason.ShouldBe("path or name rule (no test framework reference)");

      TestProjectVerdict neitherTestProjectVerdict = TestProjectRule.Classify(Project("app", "source/app/app.csproj"), frameworks);
      neitherTestProjectVerdict.IsTestProject.ShouldBeFalse();
      neitherTestProjectVerdict.Disagrees.ShouldBeFalse();
      await Task.CompletedTask;
    }

    private static ProjectMap Project(string name, string relativePath) => new(name, relativePath, "App.Features", false, [], []);
  }
}
