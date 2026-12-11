#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:property PublishAot=false

#region Purpose
// The repo explorer puts a type in a slice by the TWA0009 SliceRoot namespace rule.
#endregion

#region Design
// Cases mirror the tw-slice-isolation table: product, nested product, structural suffixes,
// the Applications platform slice (whole id only; Applications.Widgets is product), the bare
// SliceRoot (substrate), and a namespace outside it.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace SliceRule_
{
  using TimeWarp.DevTools.RepoExplorer.Map;

  [TestTag("RepoExplorer")]
  public class Assign_Given_
  {
    private const string SliceRoot = "MyApp.Features";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Assign_Given_>();

    public static async Task ProductNamespace_Should_BeItsSlice()
    {
      SliceRule.Assign("MyApp.Features.Counters", SliceRoot).ShouldBe(("Counters", SliceTier.Product));
      SliceRule.Assign("MyApp.Features.Admin.Roles", SliceRoot).ShouldBe(("Admin.Roles", SliceTier.Product));
      await Task.CompletedTask;
    }

    public static async Task StructuralSuffixes_Should_BeStripped()
    {
      SliceRule.Assign("MyApp.Features.Counters.Pages", SliceRoot).ShouldBe(("Counters", SliceTier.Product));
      SliceRule.Assign("MyApp.Features.Admin.Roles.Application", SliceRoot).ShouldBe(("Admin.Roles", SliceTier.Product));
      SliceRule.Assign("MyApp.Features.Counters.Components", SliceRoot).ShouldBe(("Counters", SliceTier.Product));
      await Task.CompletedTask;
    }

    public static async Task ApplicationsNamespace_Should_BePlatform()
    {
      SliceRule.Assign("MyApp.Features.Applications", SliceRoot).ShouldBe(("Applications", SliceTier.Platform));
      SliceRule.Assign("MyApp.Features.Applications.Application", SliceRoot).ShouldBe(("Applications", SliceTier.Platform));
      await Task.CompletedTask;
    }

    public static async Task NamespaceUnderApplications_Should_BeProduct()
    {
      SliceRule.Assign("MyApp.Features.Applications.Widgets", SliceRoot).ShouldBe(("Applications.Widgets", SliceTier.Product));
      await Task.CompletedTask;
    }

    public static async Task BareSliceRoot_Should_BeSubstrate()
    {
      SliceRule.Assign("MyApp.Features", SliceRoot).ShouldBe(("", SliceTier.Substrate));
      SliceRule.Assign("MyApp.Features.Pages", SliceRoot).ShouldBe(("", SliceTier.Substrate));
      await Task.CompletedTask;
    }

    public static async Task OtherNamespaces_Should_BeOutside()
    {
      SliceRule.Assign("MyApp.Components", SliceRoot).ShouldBe(("", SliceTier.Outside));
      SliceRule.Assign("MyApp.FeaturesExtra", SliceRoot).ShouldBe(("", SliceTier.Outside));
      SliceRule.Assign(null, SliceRoot).ShouldBe(("", SliceTier.Outside));
      await Task.CompletedTask;
    }

    public static async Task DefaultSliceRoot_Should_AppendFeatures()
    {
      SliceRule.DefaultSliceRoot("MyApp").ShouldBe("MyApp.Features");
      await Task.CompletedTask;
    }
  }
}
