#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-diagrams/timewarp-dev-tools-diagrams.csproj
#:property PublishAot=false

#region Purpose
// The Diagrams page's deep links and type links on their own (task 028): the diagram slug, the round
// trip of every diagram's and element's sub-path back to it, the not-found match of an unknown or
// stale URL, and the rule that turns an element's name into exactly one mapped type (one, none,
// several, the same-folder and same-project preferences) or a file into its first type.
#endregion

#region Design
// Pure: DiagramRoute reads a DiagramCatalog and DiagramTypeLink a RepositoryMap, so both are built
// from records with no Roslyn load and no provider. The catalog has a solution diagram (app.slnx), two
// kinds, two models in one file, a name with characters a URL must escape, and an element whose name
// has a space. The map has namesakes placed to exercise each tier: Order in the model's folder and in
// another project, Customer twice in the model's project but outside its folder, Invoice once in
// another project, Line twice in other projects, a nested Item and a generic Box<T>. The page under a
// link is diagrams-deep-links.render.cs; the browser's history is diagrams-deep-links.browser.cs.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DiagramRouteMatch_
{
  using System.Collections.Immutable;
  using TimeWarp.DevTools.Diagrams.Catalog;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Map;

  [TestTag("Diagrams")]
  public class DiagramRoute_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<DiagramRoute_Given_>();

    public static async Task DiagramSlug_Should_JoinThePathWithoutExtensionAndTheName()
    {
      DiagramCatalog diagramCatalog = SampleCatalog.Create();

      DiagramRoute.DiagramSlug(diagramCatalog.Find(SampleCatalog.MachineId)!).ShouldBe("source-app-models-order-machine-order");
      DiagramRoute.SubPath(diagramCatalog.Find(SampleCatalog.MachineId)!).ShouldBe("state-machine/source-app-models-order-machine-order");
      DiagramRoute.SubPath(diagramCatalog.Find(SampleCatalog.PackageId)!).ShouldBe("observed-package/app-observed-packages");
      DiagramRoute.ElementSubPath(diagramCatalog.Find(SampleCatalog.ClassModelId)!, "Order Line").ShouldBe("class-model/source-app-models-order-classes-orders/elements/order-line");
      DiagramRoute.SubPath(diagramCatalog.Find(SampleCatalog.OddNameId)!).ShouldBe("class-model/source-app-models-order-classes-50%25%3F-off");
      await Task.CompletedTask;
    }

    public static async Task EveryDiagramAndElement_Should_RoundTripThroughItsSubPath()
    {
      DiagramCatalog diagramCatalog = SampleCatalog.Create();
      foreach (DiagramEntry diagramEntry in diagramCatalog.Entries)
      {
        DiagramRouteMatch diagramDiagramRouteMatch = DiagramRoute.Match(diagramCatalog, DiagramRoute.SubPath(diagramEntry));
        diagramDiagramRouteMatch.DiagramEntry.ShouldBe(diagramEntry, DiagramRoute.SubPath(diagramEntry));
        diagramDiagramRouteMatch.ElementName.ShouldBeNull();
        diagramDiagramRouteMatch.Message.ShouldBeNull();
        foreach (string elementName in diagramEntry.Elements.Keys)
        {
          DiagramRouteMatch elementDiagramRouteMatch = DiagramRoute.Match(diagramCatalog, DiagramRoute.ElementSubPath(diagramEntry, elementName));
          elementDiagramRouteMatch.DiagramEntry.ShouldBe(diagramEntry);
          elementDiagramRouteMatch.ElementName.ShouldBe(elementName);
          elementDiagramRouteMatch.Message.ShouldBeNull();
        }
      }

      await Task.CompletedTask;
    }

    public static async Task UpperCaseOrEscapedLink_Should_StillFindItsDiagram()
    {
      DiagramCatalog diagramCatalog = SampleCatalog.Create();

      DiagramRoute.Match(diagramCatalog, "/State-Machine/SOURCE-app-models-order-machine-order/").DiagramEntry.ShouldBe(diagramCatalog.Find(SampleCatalog.MachineId));
      DiagramRoute.Match(diagramCatalog, "class-model/source%2Dapp-models-order-classes-orders/elements/ORDER").ElementName.ShouldBe("Order");
      await Task.CompletedTask;
    }

    public static async Task EmptySubPath_Should_BeTheDefaultSelection()
    {
      DiagramRouteMatch diagramRouteMatch = DiagramRoute.Match(SampleCatalog.Create(), "/");

      diagramRouteMatch.IsDefault.ShouldBeTrue();
      diagramRouteMatch.DiagramEntry.ShouldBeNull();
      diagramRouteMatch.Message.ShouldBeNull();
      await Task.CompletedTask;
    }

    public static async Task UnknownOrStaleLink_Should_CarryTheNotFoundNote()
    {
      DiagramCatalog diagramCatalog = SampleCatalog.Create();
      foreach (string subPath in new[] { "state-machine/no-such-model", "class-model/source-app-models-order-machine-order", "state-machine", "a/b/c", "a/b/elements/c/d" })
      {
        DiagramRouteMatch diagramRouteMatch = DiagramRoute.Match(diagramCatalog, subPath);
        diagramRouteMatch.DiagramEntry.ShouldBeNull(subPath);
        diagramRouteMatch.Message.ShouldBe($"The diagram “{subPath}” was not found in this repository.");
      }

      DiagramRouteMatch staleElementDiagramRouteMatch = DiagramRoute.Match(diagramCatalog, "state-machine/source-app-models-order-machine-order/elements/gone");
      staleElementDiagramRouteMatch.DiagramEntry.ShouldBe(diagramCatalog.Find(SampleCatalog.MachineId));
      staleElementDiagramRouteMatch.ElementName.ShouldBeNull();
      staleElementDiagramRouteMatch.Message.ShouldBe("No element “gone” in the diagram order.");
      await Task.CompletedTask;
    }
  }

  [TestTag("Diagrams")]
  public class DiagramTypeLink_Given_
  {
    private const string ModelPath = "source/app/models/order-classes.cs";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<DiagramTypeLink_Given_>();

    public static async Task OneMatchInTheRepository_Should_BeTheType()
    {
      DiagramTypeLink.ForElement(SampleMap.Create(), ModelPath, "Invoice").ShouldNotBeNull().FullName.ShouldBe("Billing.Invoice");
      await Task.CompletedTask;
    }

    public static async Task NoMatch_Should_BeNoType()
    {
      DiagramTypeLink.ForElement(SampleMap.Create(), ModelPath, "Shipment").ShouldBeNull();
      DiagramTypeLink.ForElement(SampleMap.Create(), ModelPath, "order").ShouldBeNull("names match ordinally");
      await Task.CompletedTask;
    }

    public static async Task SeveralMatches_Should_BeNoType()
    {
      DiagramTypeLink.ForElement(SampleMap.Create(), ModelPath, "Line").ShouldBeNull("two Line types in other projects");
      DiagramTypeLink.ForElement(SampleMap.Create(), ModelPath, "Customer").ShouldBeNull("two Customer types in the model's project");
      await Task.CompletedTask;
    }

    public static async Task NamesakeInTheModelsFolder_Should_WinOverOneElsewhere()
    {
      DiagramTypeLink.ForElement(SampleMap.Create(), ModelPath, "Order").ShouldNotBeNull().FullName.ShouldBe("App.Models.Order");
      DiagramTypeLink.ForElement(SampleMap.Create(), "source/other/model.cs", "Order").ShouldBeNull("from another folder and project both Orders are candidates");
      DiagramTypeLink.ForElement(SampleMap.Create(), "app.slnx", "Order").ShouldBeNull("neither Order is in the solution folder");
      await Task.CompletedTask;
    }

    public static async Task NamesakeInTheModelsProject_Should_WinOverOneElsewhere()
    {
      DiagramTypeLink.ForElement(SampleMap.Create(), ModelPath, "Address").ShouldNotBeNull().FullName.ShouldBe("App.Shared.Address");
      await Task.CompletedTask;
    }

    public static async Task NestedAndGenericTypes_Should_MatchByTheirSimpleName()
    {
      DiagramTypeLink.SimpleName("Order.Item").ShouldBe("Item");
      DiagramTypeLink.SimpleName("Box<T>").ShouldBe("Box");
      DiagramTypeLink.SimpleName("Outer.Pair<TKey, TValue>").ShouldBe("Pair");
      DiagramTypeLink.ForElement(SampleMap.Create(), ModelPath, "Item").ShouldNotBeNull().FullName.ShouldBe("App.Models.Order.Item");
      DiagramTypeLink.ForElement(SampleMap.Create(), ModelPath, "Box").ShouldNotBeNull().FullName.ShouldBe("App.Models.Box<T>");
      await Task.CompletedTask;
    }

    public static async Task Href_Should_BeTheRepoExplorersTypeLink()
    {
      TypeMap typeMap = DiagramTypeLink.ForElement(SampleMap.Create(), ModelPath, "Order").ShouldNotBeNull();

      DiagramTypeLink.Href(typeMap).ShouldBe("/repo-explorer/" + NodeRoute.TypeSubPath(typeMap));
      DiagramTypeLink.Href(typeMap).ShouldBe("/repo-explorer/types/app-models-order");
      await Task.CompletedTask;
    }

    public static async Task File_Should_LinkToItsFirstDeclaredType()
    {
      DiagramTypeLink.ForFile(SampleMap.Create(), ModelPath).ShouldNotBeNull().FullName.ShouldBe("App.Models.OrderClasses");
      DiagramTypeLink.ForFile(SampleMap.Create(), "source/app/models/none.cs").ShouldBeNull();
      DiagramTypeLink.ForFile(SampleMap.Create(), null).ShouldBeNull();
      await Task.CompletedTask;
    }

    public static async Task RepositoryRoots_Should_TrimSeparatorsAndRespectPlatformCase()
    {
      RepositoryRoots.AreEqual("/repositories/app", "/repositories/app/").ShouldBeTrue();
      RepositoryRoots.AreEqual("/repositories/App/", "/repositories/app").ShouldBe(!OperatingSystem.IsLinux());
      RepositoryRoots.AreEqual(null, null).ShouldBeTrue();
      RepositoryRoots.AreEqual(null, "").ShouldBeFalse();
      RepositoryRoots.AreEqual("/repositories/app", null).ShouldBeFalse();
      await Task.CompletedTask;
    }

    public static async Task TestModels_Should_RequireATestsFolder()
    {
      DiagramEntry.IsTestPath(null).ShouldBeFalse();
      DiagramEntry.IsTestPath(@"source\Tests\model.cs").ShouldBeTrue();
      DiagramEntry.IsTestPath("tests/model.cs").ShouldBeTrue();
      DiagramEntry.IsTestPath("source/app-tests/model.cs").ShouldBeFalse();
      await Task.CompletedTask;
    }

    public static async Task OtherRepository_Should_OfferNoLink()
    {
      RepositoryMap repositoryMap = SampleMap.Create();

      DiagramTypeLink.IsSameRepository(repositoryMap, SampleCatalog.Create()).ShouldBeTrue();
      DiagramTypeLink.IsSameRepository(repositoryMap with { RepositoryRoot = "/repositories/app/" }, SampleCatalog.Create()).ShouldBeTrue();
      DiagramTypeLink.IsSameRepository(repositoryMap with { RepositoryRoot = "/repositories/other" }, SampleCatalog.Create()).ShouldBeFalse();
      DiagramTypeLink.IsSameRepository(null, SampleCatalog.Create()).ShouldBeFalse();
      await Task.CompletedTask;
    }
  }

  file static class SampleCatalog
  {
    public const string PackageId = "observed-package:app.slnx:Observed packages";
    public const string MachineId = "state-machine:source/app/models/order-machine.cs:order";
    public const string ClassModelId = "class-model:source/app/models/order-classes.cs:orders";
    public const string OddNameId = "class-model:source/app/models/order-classes.cs:50%? off";

    private static readonly DiagramKind StateMachineDiagramKind = new("state-machine", "State Machines", 10);
    private static readonly DiagramKind ClassModelDiagramKind = new("class-model", "Class Models", 20);
    private static readonly DiagramKind ObservedPackageDiagramKind = new("observed-package", "Observed Package Diagram", 0);

    public static DiagramCatalog Create() =>
      new
      (
        "/repositories/app",
        "app.slnx",
        [
          Entry(ObservedPackageDiagramKind, "app.slnx", "Observed packages", true, "app", "billing"),
          Entry(StateMachineDiagramKind, "source/app/models/order-machine.cs", "order", false, "Placed", "Shipped"),
          Entry(ClassModelDiagramKind, "source/app/models/order-classes.cs", "orders", false, "Order", "Order Line", "Customer"),
          Entry(ClassModelDiagramKind, "source/app/models/order-classes.cs", "50%? off", false),
        ],
        [],
        TimeSpan.Zero,
        1
      );

    private static DiagramEntry Entry(DiagramKind diagramKind, string? relativePath, string name, bool isSolutionDiagram, params string[] elementNames) =>
      new()
      {
        Id = DiagramEntry.IdFor(diagramKind, relativePath, name),
        DiagramKind = diagramKind,
        Name = name,
        RelativePath = relativePath,
        Line = 1,
        IsSolutionDiagram = isSolutionDiagram,
        Elements = elementNames.ToImmutableDictionary(elementName => elementName, elementName => $"{relativePath}:1 — {elementName}"),
      };
  }

  file static class SampleMap
  {
    public static RepositoryMap Create() =>
      new
      (
        "/repositories/app",
        "app.slnx",
        TimeSpan.Zero,
        [
          Project
          (
            "app", "source/app/app.csproj",
            Type("App.Models.OrderClasses", "OrderClasses", "source/app/models/order-classes.cs", 3),
            Type("App.Models.Order", "Order", "source/app/models/order.cs", 1),
            Type("App.Models.Order.Item", "Order.Item", "source/app/models/order.cs", 5),
            Type("App.Models.Box<T>", "Box<T>", "source/app/models/box.cs", 1),
            Type("App.Models.OrderClasses.Nested", "OrderClasses.Nested", "source/app/models/order-classes.cs", 9),
            Type("App.Shared.Customer", "Customer", "source/app/shared/customer.cs", 1),
            Type("App.People.Customer", "Customer", "source/app/people/customer.cs", 1),
            Type("App.Shared.Address", "Address", "source/app/shared/address.cs", 1)
          ),
          Project
          (
            "billing", "source/billing/billing.csproj",
            Type("Billing.Order", "Order", "source/billing/order.cs", 1),
            Type("Billing.Invoice", "Invoice", "source/billing/invoice.cs", 1),
            Type("Billing.Line", "Line", "source/billing/line.cs", 1),
            Type("Billing.Address", "Address", "source/billing/address.cs", 1)
          ),
          Project
          (
            "shipping", "source/shipping/shipping.csproj",
            Type("Shipping.Line", "Line", "source/shipping/line.cs", 1)
          ),
        ],
        []
      );

    private static ProjectMap Project(string name, string relativePath, params TypeMap[] typeMaps) =>
      new(name, relativePath, name, true, [new SliceMap(name, SliceTier.Product, [.. typeMaps])], [], TestProjectRule.Classify(relativePath, name, []));

    private static TypeMap Type(string fullName, string name, string path, int line) =>
      new(fullName, name, "class", [new TypeDeclaration(path, line, Generated: false)], fullName);
  }
}
