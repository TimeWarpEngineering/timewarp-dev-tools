#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:property PublishAot=false

#region Purpose
// The Repo Explorer's deep links on their own (task 020): the slug rule, the match of a sub-path to
// a project, slice or type, the message for each kind of unknown node, the round trip of every
// node's sub-path back to that node, and the project diagnostics and type routes the panes list.
#endregion

#region Design
// Pure: NodeRoute and NodePath read a RepositoryMap, so SampleMap builds one from records with no
// Roslyn load. It has a dotted project name (App.Web), a dotted slice id (Admin.Roles), the platform
// slice, substrate and outside slices (the label "Outside slices" has a space), and full names with
// a nested type, a generic type, a backtick and a plus, which are the characters the slug rule
// folds. Anchors are unique per map as the map builder makes them. The page under a deep link is
// repo-explorer-routes.render.cs.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace NodeRouteMatch_
{
  using System.Collections.Immutable;
  using TimeWarp.DevTools.RepoExplorer.Map;

  [TestTag("RepoExplorer")]
  public class NodeRoute_Given_
  {
    private const string OrderQuery = "types/app-features-orders-getorder-query";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<NodeRoute_Given_>();

    public static async Task Slug_Should_LowercaseFoldTheNamedCharactersAndCollapseDashes()
    {
      NodeRoute.Slug("App.Features.Orders.Order").ShouldBe("app-features-orders-order");
      NodeRoute.Slug("App.Features.Admin.Roles.CreateRole.Handler").ShouldBe("app-features-admin-roles-createrole-handler");
      NodeRoute.Slug("Ns.List`1").ShouldBe("ns-list-1");
      NodeRoute.Slug("Ns.Outer+Inner").ShouldBe("ns-outer-inner");
      NodeRoute.Slug("Ns.Box<T>").ShouldBe("ns-box-t-");
      NodeRoute.Slug("Ns.Pair<TKey, TValue>").ShouldBe("ns-pair-tkey,-tvalue-");
      NodeRoute.Slug("Admin/Roles").ShouldBe("admin-roles");
      NodeRoute.Slug("a..b--c").ShouldBe("a-b-c");
      NodeRoute.Slug("Outside slices").ShouldBe("outside-slices");
      NodeRoute.Slug("web-application").ShouldBe("web-application");
      foreach (string text in new[] { "App.Features.Orders.Order", "Ns.Pair<TKey, TValue>", "Outside slices", "A..B", "x" })
      {
        NodeRoute.Slug(NodeRoute.Slug(text)).ShouldBe(NodeRoute.Slug(text), $"Slug is not idempotent for {text}");
      }

      await Task.CompletedTask;
    }

    public static async Task EveryNode_Should_RoundTripThroughItsSubPath()
    {
      RepositoryMap repositoryMap = SampleMap.Create();
      List<NodePath> nodePaths = [];
      foreach (ProjectMap projectMap in repositoryMap.Projects)
      {
        nodePaths.Add(new NodePath(projectMap, null, null));
        foreach (SliceMap sliceMap in projectMap.Slices)
        {
          nodePaths.Add(new NodePath(projectMap, sliceMap, null));
          nodePaths.AddRange(sliceMap.Types.Select(typeMap => new NodePath(projectMap, sliceMap, typeMap)));
        }
      }

      nodePaths.Count.ShouldBe(20);
      foreach (NodePath nodePath in nodePaths)
      {
        string subPath = nodePath.SubPath;
        subPath.ShouldBe(subPath.ToLowerInvariant());
        subPath.Split('/').ShouldAllBe(segment => !segment.Contains('.') && segment.Length > 0, $"A segment of {subPath} has a dot or is empty");
        NodeRouteMatch nodeRouteMatch = NodeRoute.Match(repositoryMap, subPath);
        nodeRouteMatch.Message.ShouldBeNull(subPath);
        nodeRouteMatch.NodePath.ShouldNotBeNull(subPath).Key.ShouldBe(nodePath.Key, subPath);
        NodePath.Find(repositoryMap, nodePath.Key).ShouldNotBeNull(nodePath.Key).SubPath.ShouldBe(subPath);
      }

      nodePaths.Select(nodePath => nodePath.SubPath).ShouldContain("types/app-features-admin-roles-createrole-handler");
      nodePaths.Select(nodePath => nodePath.SubPath).ShouldContain("types/app-features-admin-roles-box-t-");
      nodePaths.Select(nodePath => nodePath.SubPath).ShouldContain("projects/app-domain/slices/outside-slices");
      nodePaths.Select(nodePath => nodePath.SubPath).ShouldContain("projects/app-web");
      nodePaths.Select(nodePath => nodePath.SubPath).ShouldContain("types/app-foundation-outer-inner");
      nodePaths.Select(nodePath => nodePath.SubPath).ShouldContain("types/app-foundation-list-1");
      await Task.CompletedTask;
    }

    public static async Task Match_Should_ReadEachRouteShapeAndNameWhatIsUnknown()
    {
      RepositoryMap repositoryMap = SampleMap.Create();

      NodeRoute.Match(repositoryMap, "").IsOverview.ShouldBeTrue();
      NodeRoute.Match(repositoryMap, "/").IsOverview.ShouldBeTrue();
      NodeRoute.Match(repositoryMap, "projects/app-domain/").NodePath.ShouldNotBeNull().Key.ShouldBe("project:source/app-domain/app-domain.csproj");
      NodeRoute.Match(repositoryMap, "projects/APP-Domain").NodePath.ShouldNotBeNull().Key.ShouldBe("project:source/app-domain/app-domain.csproj");
      NodeRoute.Match(repositoryMap, "projects/app-domain/slices/admin-roles").NodePath.ShouldNotBeNull().Key
        .ShouldBe("project:source/app-domain/app-domain.csproj|slice:Product:Admin.Roles");
      NodeRoute.Match(repositoryMap, "projects/app-domain/slices/Outside%20slices").NodePath.ShouldNotBeNull().SliceMap.ShouldNotBeNull().Label.ShouldBe("Outside slices");
      NodeRouteMatch typeNodeRouteMatch = NodeRoute.Match(repositoryMap, OrderQuery);
      typeNodeRouteMatch.NodePath.ShouldNotBeNull().TypeMap.ShouldNotBeNull().FullName.ShouldBe("App.Features.Orders.GetOrder.Query");
      typeNodeRouteMatch.NodePath.ProjectMap.Name.ShouldBe("app-domain");
      typeNodeRouteMatch.NodePath.SliceMap.ShouldNotBeNull().Label.ShouldBe("Orders");

      NodeRoute.Match(repositoryMap, "projects/nope").Message.ShouldBe("No project “nope” in this repository.");
      NodeRoute.Match(repositoryMap, "projects/nope/slices/orders").Message.ShouldBe("No project “nope” in this repository.");
      NodeRoute.Match(repositoryMap, "projects/app-domain/slices/nope").Message.ShouldBe("No slice “nope” in project app-domain.");
      NodeRoute.Match(repositoryMap, "types/nope").Message.ShouldBe("No type “nope” in this repository.");
      NodeRoute.Match(repositoryMap, "projects").Message.ShouldBe("The Repo Explorer has no page at “projects”.");
      NodeRoute.Match(repositoryMap, "routes/get/api").Message.ShouldBe("The Repo Explorer has no page at “routes/get/api”.");
      NodeRoute.Match(repositoryMap, "types/nope").NodePath.ShouldBeNull();
      await Task.CompletedTask;
    }

    public static async Task Diagnostics_And_Routes_Should_BelongToTheirProjectAndType()
    {
      RepositoryMap repositoryMap = SampleMap.Create();
      ProjectMap domainProjectMap = repositoryMap.Projects[0];
      ProjectMap webProjectMap = repositoryMap.Projects[1];

      NodePath.DiagnosticsOf(repositoryMap, domainProjectMap).ShouldBe(["Msbuild failed when processing the file '/repo/source/app-domain/app-domain.csproj'"]);
      NodePath.DiagnosticsOf(repositoryMap, webProjectMap).ShouldBe(["Project source/app-web/App.Web.csproj has an unresolved reference"]);
      TypeMap queryTypeMap = domainProjectMap.Slices[1].Types.Single(typeMap => typeMap.FullName == "App.Features.Orders.GetOrder.Query");
      TypeMap handlerTypeMap = domainProjectMap.Slices[1].Types.Single(typeMap => typeMap.FullName == "App.Features.Orders.GetOrderHandler");
      TypeMap orderTypeMap = domainProjectMap.Slices[1].Types.Single(typeMap => typeMap.FullName == "App.Features.Orders.Order");
      NodePath.RoutesOf(repositoryMap, queryTypeMap).Select(routeMap => routeMap.Verb + " " + routeMap.Template).ShouldBe(["GET api/orders/{Id}"]);
      NodePath.RoutesOf(repositoryMap, handlerTypeMap).Select(routeMap => routeMap.Verb + " " + routeMap.Template).ShouldBe(["GET api/orders/{Id}"]);
      NodePath.RoutesOf(repositoryMap, orderTypeMap).ShouldBeEmpty();
      await Task.CompletedTask;
    }
  }

  file static class SampleMap
  {
    public static RepositoryMap Create()
    {
      int anchor = 0;
      TypeMap Type(string fullName, string kind, string location)
      {
        anchor++;
        return new TypeMap(fullName, fullName[(fullName.LastIndexOf('.') + 1)..], kind, location, "type-" + anchor.ToString(System.Globalization.CultureInfo.InvariantCulture));
      }

      TypeMap queryTypeMap = Type("App.Features.Orders.GetOrder.Query", "class", "source/app-domain/orders.cs:9");
      TypeMap handlerTypeMap = Type("App.Features.Orders.GetOrderHandler", "class", "source/app-domain/orders.cs:12");
      ProjectMap domainProjectMap = new
      (
        "app-domain",
        "source/app-domain/app-domain.csproj",
        "App.Features",
        [
          new SliceMap("Admin.Roles", SliceTier.Product, [Type("App.Features.Admin.Roles.Box<T>", "class", "source/app-domain/roles.cs:8"), Type("App.Features.Admin.Roles.CreateRole", "class", "source/app-domain/roles.cs:3"), Type("App.Features.Admin.Roles.CreateRole.Handler", "class", "source/app-domain/roles.cs:5")]),
          new SliceMap("Orders", SliceTier.Product, [Type("App.Features.Orders.GetOrder", "class", "source/app-domain/orders.cs:7"), queryTypeMap, handlerTypeMap, Type("App.Features.Orders.Order", "class", "source/app-domain/orders.cs:5")]),
          new SliceMap("Applications", SliceTier.Platform, [Type("App.Features.Applications.ApplicationState", "class", "source/app-domain/platform.cs:3")]),
          new SliceMap("", SliceTier.Substrate, [Type("App.Features.BaseComponent", "class", "source/app-domain/substrate.cs:3")]),
          new SliceMap("", SliceTier.Outside, [Type("App.Foundation.List`1", "class", "source/app-domain/foundation.cs:3"), Type("App.Foundation.Outer+Inner", "class", "source/app-domain/foundation.cs:5")]),
        ],
        [new RouteMap("GET", "api/orders/{Id}", queryTypeMap, handlerTypeMap)]
      );
      ProjectMap webProjectMap = new
      (
        "App.Web",
        "source/app-web/App.Web.csproj",
        "App.Features",
        [new SliceMap("", SliceTier.Outside, [Type("App.Web.WebHost", "class", "source/app-web/program.cs:3")])],
        []
      );
      return new RepositoryMap
      (
        "/repo",
        "sample.slnx",
        TimeSpan.Zero,
        [domainProjectMap, webProjectMap],
        ["Msbuild failed when processing the file '/repo/source/app-domain/app-domain.csproj'", "Project source/app-web/App.Web.csproj has an unresolved reference", "A diagnostic that names no project"]
      );
    }
  }
}
