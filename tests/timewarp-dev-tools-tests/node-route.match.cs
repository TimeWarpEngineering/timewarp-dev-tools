#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:property PublishAot=false

#region Purpose
// The Repo Explorer's deep links on their own (task 020): the slug rule, the match of a sub-path to
// a project, slice or type, the message for each kind of unknown node, the round trip of every
// node's sub-path back to that node, and the project diagnostics and type routes the panes list.
// Task 021: a route's area, its template slug, the round trip of every route's sub-path, the route
// match and its messages, the other verbs and the rest of the area, and the Routes tree's areas.
#endregion

#region Design
// Pure: NodeRoute and NodePath read a RepositoryMap, so SampleMap builds one from records with no
// Roslyn load. It has a dotted project name (App.Web), a dotted slice id (Admin.Roles), the platform
// slice, substrate and outside slices (the label "Outside slices" has a space), and full names with
// a nested type, a generic type, a backtick and a plus, which are the characters the slug rule
// folds. Anchors are unique per map as the map builder makes them. The page under a deep link is
// repo-explorer-routes.render.cs.
// App.Web declares the extra routes task 021 reads: a second verb and a missing handler on
// api/orders/{Id}, another template in the orders area, a constrained parameter, a template with
// one segment, the bare prefix, and a route with no verb. Their request and handler types are
// records only (not in a slice), which the route rules never look up. The page under a route link
// is repo-explorer-route-tree.render.cs.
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
        nodeRouteMatch.ShouldBeOfType<NodeRouteMatch.Node>(subPath).NodePath.Key.ShouldBe(nodePath.Key, subPath);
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

      NodeRoute.Match(repositoryMap, "").ShouldBeOfType<NodeRouteMatch.Overview>();
      NodeRoute.Match(repositoryMap, "/").ShouldBeOfType<NodeRouteMatch.Overview>();
      NodeRoute.Match(repositoryMap, "projects/app-domain/").ShouldBeOfType<NodeRouteMatch.Node>().NodePath.Key.ShouldBe("project:source/app-domain/app-domain.csproj");
      NodeRoute.Match(repositoryMap, "projects/APP-Domain").ShouldBeOfType<NodeRouteMatch.Node>().NodePath.Key.ShouldBe("project:source/app-domain/app-domain.csproj");
      NodeRoute.Match(repositoryMap, "projects/app-domain/slices/admin-roles").ShouldBeOfType<NodeRouteMatch.Node>().NodePath.Key
        .ShouldBe("project:source/app-domain/app-domain.csproj|slice:Product:Admin.Roles");
      NodeRoute.Match(repositoryMap, "projects/app-domain/slices/Outside%20slices").ShouldBeOfType<NodeRouteMatch.Node>().NodePath.SliceMap.ShouldNotBeNull().Label.ShouldBe("Outside slices");
      NodeRouteMatch.Node typeNode = NodeRoute.Match(repositoryMap, OrderQuery).ShouldBeOfType<NodeRouteMatch.Node>();
      typeNode.NodePath.TypeMap.ShouldNotBeNull().FullName.ShouldBe("App.Features.Orders.GetOrder.Query");
      typeNode.NodePath.ProjectMap.Name.ShouldBe("app-domain");
      typeNode.NodePath.SliceMap.ShouldNotBeNull().Label.ShouldBe("Orders");

      NodeRoute.Match(repositoryMap, "projects/nope").ShouldBeOfType<NodeRouteMatch.Unknown>().Message.ShouldBe("No project “nope” in this repository.");
      NodeRoute.Match(repositoryMap, "projects/nope/slices/orders").ShouldBeOfType<NodeRouteMatch.Unknown>().Message.ShouldBe("No project “nope” in this repository.");
      NodeRoute.Match(repositoryMap, "projects/app-domain/slices/nope").ShouldBeOfType<NodeRouteMatch.Unknown>().Message.ShouldBe("No slice “nope” in project app-domain.");
      NodeRoute.Match(repositoryMap, "types/nope").ShouldBeOfType<NodeRouteMatch.Unknown>().Message.ShouldBe("No type “nope” in this repository.");
      NodeRoute.Match(repositoryMap, "projects").ShouldBeOfType<NodeRouteMatch.Unknown>().Message.ShouldBe("The Repo Explorer has no page at “projects”.");
      NodeRoute.Match(repositoryMap, "routes/get").ShouldBeOfType<NodeRouteMatch.Unknown>().Message.ShouldBe("The Repo Explorer has no page at “routes/get”.");
      NodeRoute.Match(repositoryMap, "routes/get/nope").ShouldBeOfType<NodeRouteMatch.Unknown>().Message.ShouldBe("No GET route “nope” in this repository.");
      NodeRoute.Match(repositoryMap, "types/nope").Key.ShouldBeNull();
      NodeRoute.Match(repositoryMap, "matrix").ShouldBeOfType<NodeRouteMatch.Matrix>();
      NodeRoute.Match(repositoryMap, "labels/orders").ShouldBeOfType<NodeRouteMatch.Label>().Name.ShouldBe("Orders");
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

  [TestTag("RepoExplorer")]
  public class RoutePath_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<RoutePath_Given_>();

    public static async Task AreaOf_Should_TakeTheFirstSegmentAfterThePrefix()
    {
      RoutePath.AreaOf("api/orders/{Id}").ShouldBe("orders");
      RoutePath.AreaOf("/api/orders/").ShouldBe("orders");
      RoutePath.AreaOf("API/Orders").ShouldBe("Orders");
      RoutePath.AreaOf("api/admin/roles/{RoleId:int}").ShouldBe("admin");
      RoutePath.AreaOf("v1/things/{Id}").ShouldBe("v1");
      RoutePath.AreaOf("health").ShouldBe("health");
      RoutePath.AreaOf("api").ShouldBe("api");
      RoutePath.AreaOf("").ShouldBe("/");
      RoutePath.AreaOf("/").ShouldBe("/");
      await Task.CompletedTask;
    }

    public static async Task TemplateSlug_Should_KeepOnlyLettersDigitsAndDashes()
    {
      NodeRoute.TemplateSlug("api/orders/{Id}").ShouldBe("api-orders-id");
      NodeRoute.TemplateSlug("api/admin/roles/{RoleId:int}").ShouldBe("api-admin-roles-roleid-int");
      NodeRoute.TemplateSlug("api/items/{id?}").ShouldBe("api-items-id");
      NodeRoute.TemplateSlug("/api/files/{*path}/").ShouldBe("api-files-path");
      NodeRoute.TemplateSlug("api/todo-items").ShouldBe("api-todo-items");
      NodeRoute.TemplateSlug("api/snake_case").ShouldBe("api-snake_case");
      NodeRoute.TemplateSlug("").ShouldBe("-");
      foreach (string template in new[] { "api/orders/{Id}", "api/items/{id?}", "/x//y/", "", "Ünïcode/route" })
      {
        NodeRoute.TemplateSlug(NodeRoute.TemplateSlug(template)).ShouldBe(NodeRoute.TemplateSlug(template), $"TemplateSlug is not idempotent for {template}");
      }

      NodeRoute.VerbSegment("GET").ShouldBe("get");
      NodeRoute.VerbSegment("").ShouldBe("any");
      await Task.CompletedTask;
    }

    public static async Task EveryRoute_Should_RoundTripThroughItsSubPath()
    {
      RepositoryMap repositoryMap = SampleMap.Create();
      ImmutableArray<RouteMap> routeMaps = RoutePath.Ordered(repositoryMap);

      routeMaps.Select(RoutePath.Label).ShouldBe
      ([
        "GET api",
        "GET api/admin/roles/{RoleId:int}",
        "POST api/orders",
        "DELETE api/orders/{Id}",
        "GET api/orders/{Id}",
        "ANY api/ping",
        "GET health",
      ]);
      foreach (RouteMap routeMap in routeMaps)
      {
        string subPath = NodeRoute.RouteSubPath(routeMap);
        subPath.ShouldBe(subPath.ToLowerInvariant());
        subPath.Split('/').Length.ShouldBe(3, subPath);
        subPath.ShouldAllBe(character => char.IsAsciiLetterOrDigit(character) || character == '-' || character == '/' || character == '_', subPath);
        NodeRouteMatch nodeRouteMatch = NodeRoute.Match(repositoryMap, subPath);
        nodeRouteMatch.ShouldBeOfType<NodeRouteMatch.Route>(subPath);
        nodeRouteMatch.Key.ShouldBe(RoutePath.RouteKey(routeMap), subPath);
        RoutePath.Find(repositoryMap, nodeRouteMatch.Key).ShouldNotBeNull(subPath).SubPath.ShouldBe(subPath);
      }

      routeMaps.Select(NodeRoute.RouteSubPath).ShouldBe
      ([
        "routes/get/api",
        "routes/get/api-admin-roles-roleid-int",
        "routes/post/api-orders",
        "routes/delete/api-orders-id",
        "routes/get/api-orders-id",
        "routes/any/api-ping",
        "routes/get/health",
      ]);
      await Task.CompletedTask;
    }

    public static async Task Match_Should_ReadARouteLinkInEitherFormAndNameAnUnknownRoute()
    {
      RepositoryMap repositoryMap = SampleMap.Create();

      Label(NodeRoute.Match(repositoryMap, "routes/post/api/orders")).ShouldBe("POST api/orders");
      Label(NodeRoute.Match(repositoryMap, "routes/GET/API-Orders-%7BId%7D")).ShouldBe("GET api/orders/{Id}");
      Label(NodeRoute.Match(repositoryMap, "/routes/delete/api/orders/%7BId%7D/")).ShouldBe("DELETE api/orders/{Id}");
      Label(NodeRoute.Match(repositoryMap, "routes/get/api/admin/roles/{RoleId:int}")).ShouldBe("GET api/admin/roles/{RoleId:int}");
      NodeRoute.Match(repositoryMap, "routes/patch/api-orders-id").ShouldBeOfType<NodeRouteMatch.Unknown>().Message.ShouldBe("No PATCH route “api-orders-id” in this repository.");
      NodeRoute.Match(repositoryMap, "routes/get/api-nope").ShouldBeOfType<NodeRouteMatch.Unknown>().Message.ShouldBe("No GET route “api-nope” in this repository.");
      NodeRoute.Match(repositoryMap, "routes/get/api-nope").Key.ShouldBeNull();
      RoutePath.Find(repositoryMap, "type:type-1").ShouldBeNull();
      RoutePath.Find(repositoryMap, "route:GET nope|type-1").ShouldBeNull();
      NodePath.Find(repositoryMap, NodeRoute.Match(repositoryMap, "routes/get/health").Key).ShouldBeNull();
      await Task.CompletedTask;

      static string Label(NodeRouteMatch nodeRouteMatch) => RoutePath.Label(nodeRouteMatch.ShouldBeOfType<NodeRouteMatch.Route>().RoutePath.RouteMap);
    }

    public static async Task RoutePane_Should_ListOtherVerbsAndTheRestOfTheArea()
    {
      RepositoryMap repositoryMap = SampleMap.Create();
      RouteMap getRouteMap = RoutePath.Ordered(repositoryMap).Single(routeMap => RoutePath.Label(routeMap) == "GET api/orders/{Id}");
      RouteMap postRouteMap = RoutePath.Ordered(repositoryMap).Single(routeMap => RoutePath.Label(routeMap) == "POST api/orders");

      RoutePath.OtherVerbsOf(repositoryMap, getRouteMap).Select(RoutePath.Label).ShouldBe(["DELETE api/orders/{Id}"]);
      RoutePath.RestOfAreaOf(repositoryMap, getRouteMap).Select(RoutePath.Label).ShouldBe(["POST api/orders"]);
      RoutePath.OtherVerbsOf(repositoryMap, postRouteMap).ShouldBeEmpty();
      RoutePath.RestOfAreaOf(repositoryMap, postRouteMap).Select(RoutePath.Label).ShouldBe(["DELETE api/orders/{Id}", "GET api/orders/{Id}"]);
      new RoutePath(getRouteMap).Area.ShouldBe("orders");
      new RoutePath(getRouteMap).AreaKey.ShouldBe("routes|area:orders");
      await Task.CompletedTask;
    }

    public static async Task RouteTree_Should_GroupByAreaCountAndMarkMissingHandlers()
    {
      RepositoryMap repositoryMap = SampleMap.Create();

      RouteTreeView routeTreeView = RouteTreeView.Of(repositoryMap, null);
      routeTreeView.TotalRouteCount.ShouldBe(7);
      routeTreeView.ShownRouteCount.ShouldBe(7);
      routeTreeView.Filtered.ShouldBeFalse();
      routeTreeView.Areas.Select(areaNode => $"{areaNode.Area}={areaNode.Routes.Length}/{areaNode.MissingHandlerCount}")
        .ShouldBe(["api=1/1", "admin=1/1", "orders=3/1", "ping=1/1", "health=1/1"]);
      routeTreeView.Areas.ShouldAllBe(areaNode => !areaNode.AutoOpen);
      routeTreeView.Areas[2].Routes.Select(routeNode => RoutePath.Label(routeNode.RouteMap)).ShouldBe(["POST api/orders", "DELETE api/orders/{Id}", "GET api/orders/{Id}"]);
      routeTreeView.Areas[2].Routes[0].Key.ShouldBe(RoutePath.RouteKey(routeTreeView.Areas[2].Routes[0].RouteMap));

      RouteTreeView handlerRouteTreeView = RouteTreeView.Of(repositoryMap, "createorderhandler");
      handlerRouteTreeView.Filtered.ShouldBeTrue();
      handlerRouteTreeView.ShownRouteCount.ShouldBe(1);
      handlerRouteTreeView.Areas.Single().Area.ShouldBe("orders");
      handlerRouteTreeView.Areas.Single().AutoOpen.ShouldBeTrue();

      RouteTreeView areaRouteTreeView = RouteTreeView.Of(repositoryMap, "ORDERS");
      areaRouteTreeView.Areas.Select(areaNode => areaNode.Area + "=" + areaNode.Routes.Length).ShouldBe(["orders=3"]);

      RouteTreeView.Of(repositoryMap, "no such route").Areas.ShouldBeEmpty();
      RouteTreeView.Of(repositoryMap, "no such route").TotalRouteCount.ShouldBe(7);
      RouteTreeView.Of(repositoryMap with { Projects = [.. repositoryMap.Projects.Select(projectMap => projectMap with { Routes = [] })] }, null).TotalRouteCount.ShouldBe(0);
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
        int colon = location.LastIndexOf(':');
        TypeDeclaration typeDeclaration = new(location[..colon], int.Parse(location[(colon + 1)..], System.Globalization.CultureInfo.InvariantCulture), Generated: false);
        return new TypeMap(fullName, fullName[(fullName.LastIndexOf('.') + 1)..], kind, [typeDeclaration], "type-" + anchor.ToString(System.Globalization.CultureInfo.InvariantCulture));
      }

      TypeMap queryTypeMap = Type("App.Features.Orders.GetOrder.Query", "class", "source/app-domain/orders.cs:9");
      TypeMap handlerTypeMap = Type("App.Features.Orders.GetOrderHandler", "class", "source/app-domain/orders.cs:12");
      ProjectMap domainProjectMap = new
      (
        "app-domain",
        "source/app-domain/app-domain.csproj",
        "App.Features",
        true,
        [
          new SliceMap("Admin.Roles", SliceTier.Product, [Type("App.Features.Admin.Roles.Box<T>", "class", "source/app-domain/roles.cs:8"), Type("App.Features.Admin.Roles.CreateRole", "class", "source/app-domain/roles.cs:3"), Type("App.Features.Admin.Roles.CreateRole.Handler", "class", "source/app-domain/roles.cs:5")]),
          new SliceMap("Orders", SliceTier.Product, [Type("App.Features.Orders.GetOrder", "class", "source/app-domain/orders.cs:7"), queryTypeMap, handlerTypeMap, Type("App.Features.Orders.Order", "class", "source/app-domain/orders.cs:5")]),
          new SliceMap("Applications", SliceTier.Platform, [Type("App.Features.Applications.ApplicationState", "class", "source/app-domain/platform.cs:3")]),
          new SliceMap("", SliceTier.Substrate, [Type("App.Features.BaseComponent", "class", "source/app-domain/substrate.cs:3")]),
          new SliceMap("", SliceTier.Outside, [Type("App.Foundation.List`1", "class", "source/app-domain/foundation.cs:3"), Type("App.Foundation.Outer+Inner", "class", "source/app-domain/foundation.cs:5")]),
        ],
        [new RouteMap("GET", "api/orders/{Id}", queryTypeMap, handlerTypeMap)],
        new TestProjectVerdict([], false)
      );
      TypeMap webHostTypeMap = Type("App.Web.WebHost", "class", "source/app-web/program.cs:3");
      TypeMap Request(string fullName) => Type(fullName, "class", "source/app-web/requests.cs:1");
      ProjectMap webProjectMap = new
      (
        "App.Web",
        "source/app-web/App.Web.csproj",
        "App.Features",
        false,
        [new SliceMap("", SliceTier.Outside, [webHostTypeMap])],
        [
          new RouteMap("DELETE", "api/orders/{Id}", Request("App.Features.Orders.DeleteOrder.Command"), null),
          new RouteMap("POST", "api/orders", Request("App.Features.Orders.CreateOrder.Command"), Request("App.Features.Orders.CreateOrderHandler")),
          new RouteMap("GET", "api/admin/roles/{RoleId:int}", Request("App.Features.Admin.Roles.GetRole.Query"), null),
          new RouteMap("GET", "health", Request("App.Web.Health.Query"), null),
          new RouteMap("GET", "api", Request("App.Web.Root.Query"), null),
          new RouteMap("", "api/ping", Request("App.Web.Ping.Query"), null),
        ],
        new TestProjectVerdict([], false)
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
