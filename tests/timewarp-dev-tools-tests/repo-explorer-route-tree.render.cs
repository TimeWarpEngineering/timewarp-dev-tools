#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package bunit
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:property PublishAot=false

#region Purpose
// The Repo Explorer's routes in the tree and the route pane (task 021): the Routes group grouped by
// area with counts and missing-handler marks, an area that opens without moving the pane or the URL,
// a cold route link that selects the route and opens its area, a tree click that puts a route's link
// in the URL, the chain card and the route pane's lists, the filter over routes, and an unknown
// route. The area rule, the template slug and the route match on their own are node-route.match.cs.
#endregion

#region Design
// The harness is repo-explorer-routes.render.cs's: RepoExplorerPage under a cascaded
// DevToolsPluginContext, with RoutedPage standing in for the shell's router (FollowAsync reads the
// URL inside a dispatcher work item, after bUnit's NavigateTo has set it). The repository is in
// memory, one project with five routes in three areas:
//   orders   GET api/orders/{Id} (handler), DELETE api/orders/{Id} (no handler), POST api/orders (handler)
//   admin    GET api/admin/roles (no handler)
//   health   GET health (handler; one segment, so the template is its own area)
// Routes order by template, then verb, so the areas list admin, orders, health.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerRouteTree_
{
  using System.Collections.Immutable;
  using AngleSharp.Dom;
  using Bunit;
  using Microsoft.AspNetCore.Components;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Components.Pages;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("RepoExplorer")]
  [Timeout(120_000)]
  public class RouteTree_Given_
  {
    private const string GetOrderRoute = "routes/get/api-orders-id";
    private const string GetOrderKeyPrefix = "route:GET api/orders/{Id}|";
    private static string RepositoryRoot = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<RouteTree_Given_>();

    public static async Task SetupOnce()
    {
      RepositoryRoot = Path.Combine(Path.GetTempPath(), "repo-explorer-route-tree-" + Guid.NewGuid().ToString("N"));
      Directory.CreateDirectory(RepositoryRoot);
      await Task.CompletedTask;
    }

    public static async Task CleanUpOnce()
    {
      try
      {
        Directory.Delete(RepositoryRoot, recursive: true);
      }
      catch (IOException)
      {
      }

      await Task.CompletedTask;
    }

    public static async Task RoutesGroup_Should_GroupByAreaWithCountsAndMissingHandlerMarks()
    {
      await using BunitContext bunitContext = RoutesHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "");
      routedPage.WaitForPane("overview");

      routedPage.Find("[data-qa=repo-explorer-routes-root]").TextContent.ShouldContain("Routes");
      routedPage.Find("[data-qa=repo-explorer-route-count]").TextContent.Trim().ShouldBe("5");
      routedPage.FindAll("[data-qa=repo-explorer-area]")
        .Select(element => $"{element.GetAttribute("data-area")}={element.GetAttribute("data-count")}/{element.GetAttribute("data-missing")}/{element.GetAttribute("data-open")}")
        .ShouldBe(["admin=1/1/false", "orders=3/1/false", "health=1/0/false"]);
      routedPage.Find("[data-qa=repo-explorer-area][data-area=orders] [data-qa=repo-explorer-area-no-handler]").TextContent.ShouldBe("1 no handler");
      routedPage.FindAll("[data-qa=repo-explorer-area][data-area=health] [data-qa=repo-explorer-area-no-handler]").ShouldBeEmpty();
      routedPage.Find("[data-qa=repo-explorer-area][data-area=orders] [data-qa=repo-explorer-area-routes]").TextContent.ShouldBe("3");
      routedPage.FindAll("[data-qa=repo-explorer-route]").ShouldBeEmpty();
      routedPage.Find("[data-qa=repo-explorer-overview-routes]").TextContent.ShouldBe("5");
      routedPage.Find("[data-qa=repo-explorer-overview-areas]").TextContent.ShouldStartWith("3");
      routedPage.Find("[data-qa=repo-explorer-overview-no-handler]").TextContent.ShouldBe("2");
      routedPage.FindAll("[data-qa=repo-explorer-routes]").ShouldBeEmpty();
      routedPage.FindAll("[id^=type-]").ShouldBeEmpty();
      int historyCount = routedPage.HistoryCount;

      await routedPage.ClickAsync("[data-qa=repo-explorer-area][data-area=orders] > [data-qa=repo-explorer-area-row]");

      routedPage.WaitForAssertion(() => routedPage.FindAll("[data-qa=repo-explorer-route]").Count.ShouldBe(3));
      routedPage.FindAll("[data-qa=repo-explorer-route]")
        .Select(element => $"{element.GetAttribute("data-route")}={element.GetAttribute("data-handler")}")
        .ShouldBe(["POST api/orders=true", "DELETE api/orders/{Id}=false", "GET api/orders/{Id}=true"]);
      routedPage.Find("[data-qa=repo-explorer-route][data-route=\"DELETE api/orders/{Id}\"] [data-qa=repo-explorer-route-no-handler]").TextContent.ShouldBe("no handler");
      routedPage.FindAll("[data-qa=repo-explorer-route][data-route=\"GET api/orders/{Id}\"] [data-qa=repo-explorer-route-no-handler]").ShouldBeEmpty();
      routedPage.Find("[data-qa=repo-explorer-area][data-area=orders]").GetAttribute("data-open").ShouldBe("true");
      routedPage.Url.ShouldBe("/repo-explorer");
      routedPage.HistoryCount.ShouldBe(historyCount, "Opening an area added a history entry.");
      routedPage.Find("[data-qa=repo-explorer-pane]").GetAttribute("data-pane").ShouldBe("overview");

      await routedPage.ClickAsync("[data-qa=repo-explorer-area][data-area=orders] > [data-qa=repo-explorer-area-row]");

      routedPage.WaitForAssertion(() => routedPage.FindAll("[data-qa=repo-explorer-route]").ShouldBeEmpty());
    }

    public static async Task ColdRouteLink_Should_SelectTheRouteOpenItsAreaAndShowTheChain()
    {
      await using BunitContext bunitContext = RoutesHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, GetOrderRoute);

      routedPage.WaitForPane("route");
      routedPage.Find("[data-qa=repo-explorer-pane-title]").TextContent.ShouldBe("GET api/orders/{Id}");
      routedPage.Find("[data-qa=repo-explorer-pane]").GetAttribute("data-node-key").ShouldStartWith(GetOrderKeyPrefix);
      routedPage.Crumbs().ShouldBe
      ([
        "repository=route-repository=/repo-explorer",
        "routes=Routes=",
        "area=orders=",
        "route=GET api/orders/{Id}=/repo-explorer/" + GetOrderRoute,
      ]);
      routedPage.Find("[data-qa=repo-explorer-crumb][data-crumb=route]").GetAttribute("aria-current").ShouldBe("page");

      routedPage.Find("[data-qa=repo-explorer-area][data-area=orders]").GetAttribute("data-open").ShouldBe("true");
      routedPage.Find("[data-qa=repo-explorer-area][data-area=admin]").GetAttribute("data-open").ShouldBe("false");
      routedPage.FindAll("[data-qa=repo-explorer-node][aria-current=true]").Select(element => element.GetAttribute("data-node-key") ?? "").ShouldHaveSingleItem().ShouldStartWith(GetOrderKeyPrefix);
      routedPage.FindAll("[data-qa=repo-explorer-node][aria-current=true]").Single().ClassList.ShouldContain("selected");

      routedPage.Find("[data-qa=repo-explorer-chain]").GetAttribute("data-handler").ShouldBe("true");
      routedPage.Find("[data-qa=repo-explorer-chain-route] a").GetAttribute("href").ShouldBe("/repo-explorer/" + GetOrderRoute);
      routedPage.Find("[data-qa=repo-explorer-chain-request-link]").GetAttribute("href").ShouldBe("/repo-explorer/types/app-features-orders-getorder-query");
      routedPage.Find("[data-qa=repo-explorer-chain-request-link]").TextContent.ShouldBe("GetOrder.Query");
      routedPage.Find("[data-qa=repo-explorer-chain-request] .chain-place").TextContent.ShouldBe("app-domain › Orders");
      routedPage.Find("[data-qa=repo-explorer-chain-handler-link]").GetAttribute("href").ShouldBe("/repo-explorer/types/app-features-orders-getorderhandler");
      routedPage.Find("[data-qa=repo-explorer-chain-handler] .chain-location").TextContent.ShouldStartWith("source/app-domain/orders.cs:");

      routedPage.Find("[data-qa=repo-explorer-route-verb]").TextContent.ShouldBe("GET");
      routedPage.Find("[data-qa=repo-explorer-route-template]").TextContent.ShouldBe("api/orders/{Id}");
      routedPage.Find("[data-qa=repo-explorer-route-area]").TextContent.ShouldBe("orders");
      routedPage.Find("[data-qa=repo-explorer-route-request]").GetAttribute("href").ShouldBe("/repo-explorer/types/app-features-orders-getorder-query");
      routedPage.Find("[data-qa=repo-explorer-route-handler]").TextContent.ShouldBe("App.Features.Orders.GetOrderHandler");
      routedPage.Find("[data-qa=repo-explorer-route-handler-location]").TextContent.ShouldStartWith("source/app-domain/orders.cs:");
      routedPage.FindAll("[data-qa=repo-explorer-route-other-verbs] [data-qa=repo-explorer-route-link]")
        .Select(element => element.GetAttribute("data-route") + "=" + element.QuerySelector("a")!.GetAttribute("href"))
        .ShouldBe(["DELETE api/orders/{Id}=/repo-explorer/routes/delete/api-orders-id"]);
      routedPage.FindAll("[data-qa=repo-explorer-route-area-routes] [data-qa=repo-explorer-route-link]")
        .Select(element => element.GetAttribute("data-route") + "=" + element.QuerySelector("a")!.GetAttribute("href"))
        .ShouldBe(["POST api/orders=/repo-explorer/routes/post/api-orders"]);
    }

    public static async Task TreeClickOnRoute_Should_PutItsLinkInTheUrlAndShowAMissingHandler()
    {
      await using BunitContext bunitContext = RoutesHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "");
      routedPage.WaitForPane("overview");
      await routedPage.ClickAsync("[data-qa=repo-explorer-area][data-area=orders] > [data-qa=repo-explorer-area-row]");
      routedPage.WaitForAssertion(() => routedPage.FindAll("[data-qa=repo-explorer-route]").Count.ShouldBe(3));

      await routedPage.ClickAsync("[data-qa=repo-explorer-route][data-route=\"DELETE api/orders/{Id}\"] [data-qa=repo-explorer-node]");

      routedPage.Url.ShouldBe("/repo-explorer/routes/delete/api-orders-id");
      await routedPage.FollowAsync();
      routedPage.WaitForPane("route");
      routedPage.Find("[data-qa=repo-explorer-chain]").GetAttribute("data-handler").ShouldBe("false");
      routedPage.Find("[data-qa=repo-explorer-chain-no-handler]").TextContent.ShouldContain("No handler");
      routedPage.FindAll("[data-qa=repo-explorer-chain-handler]").ShouldBeEmpty();
      routedPage.Find("[data-qa=repo-explorer-route-handler-missing]").TextContent.ShouldBe("No handler");
      routedPage.FindAll("[data-qa=repo-explorer-route-handler-location]").ShouldBeEmpty();
      int historyCount = routedPage.HistoryCount;

      await routedPage.ClickAsync("[data-qa=repo-explorer-route][data-route=\"DELETE api/orders/{Id}\"] [data-qa=repo-explorer-node]");
      routedPage.HistoryCount.ShouldBe(historyCount, "A click on the route already in the URL added a history entry.");

      await routedPage.NavigateAsync("routes/get/api-admin-roles");

      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=repo-explorer-route-pane]").GetAttribute("data-route").ShouldBe("GET api/admin/roles"));
      routedPage.Find("[data-qa=repo-explorer-area][data-area=admin]").GetAttribute("data-open").ShouldBe("true");
      routedPage.Find("[data-qa=repo-explorer-area][data-area=orders]").GetAttribute("data-open").ShouldBe("true");
      routedPage.Find("[data-qa=repo-explorer-route-no-other-verbs]").TextContent.ShouldBe("No other verb is declared on api/admin/roles.");
      routedPage.Find("[data-qa=repo-explorer-route-area-alone]").TextContent.ShouldBe("No other template in this area.");

      await routedPage.NavigateAsync("types/app-features-orders-getorderhandler");

      routedPage.WaitForPane("type");
      routedPage.Find("[data-qa=repo-explorer-type-route-link]").GetAttribute("href").ShouldBe("/repo-explorer/" + GetOrderRoute);
      routedPage.FindAll("[data-qa=repo-explorer-route] [aria-current=true]").ShouldBeEmpty();
    }

    public static async Task RouteLinks_Should_MatchEitherFormAndNameAnUnknownRoute()
    {
      await using BunitContext bunitContext = RoutesHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "routes/post/api/orders");

      routedPage.WaitForPane("route");
      routedPage.Find("[data-qa=repo-explorer-route-pane]").GetAttribute("data-route").ShouldBe("POST api/orders");

      await routedPage.NavigateAsync("routes/GET/Health");

      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=repo-explorer-route-pane]").GetAttribute("data-route").ShouldBe("GET health"));
      routedPage.Find("[data-qa=repo-explorer-route-area]").TextContent.ShouldBe("health");
      routedPage.Find("[data-qa=repo-explorer-area][data-area=health]").GetAttribute("data-open").ShouldBe("true");

      await routedPage.NavigateAsync("routes/put/api-orders-id");

      routedPage.WaitForPane("unknown");
      routedPage.Find("[data-qa=repo-explorer-unknown-message]").TextContent.ShouldBe("No PUT route “api-orders-id” in this repository.");
      routedPage.FindAll("[data-qa=repo-explorer-node][aria-current=true]").ShouldBeEmpty();
      routedPage.FindAll("[data-qa=repo-explorer-routes-root]").Count.ShouldBe(1);
    }

    public static async Task Filter_Should_NarrowTheRoutesAndOpenTheAreasThatMatch()
    {
      await using BunitContext bunitContext = RoutesHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "");
      routedPage.WaitForPane("overview");

      await routedPage.FilterAsync("createorder");

      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=repo-explorer-route-count]").TextContent.Trim().ShouldBe("1 of 5"));
      routedPage.FindAll("[data-qa=repo-explorer-area]").Select(element => element.GetAttribute("data-area") + "=" + element.GetAttribute("data-open")).ShouldBe(["orders=true"]);
      routedPage.FindAll("[data-qa=repo-explorer-route]").Select(element => element.GetAttribute("data-route")).ShouldBe(["POST api/orders"]);

      await routedPage.FilterAsync("nothing matches this");

      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=repo-explorer-no-route-matches]").TextContent.ShouldBe("No route matches the filter."));
      routedPage.Find("[data-qa=repo-explorer-route-count]").TextContent.Trim().ShouldBe("0 of 5");

      await routedPage.FilterAsync("");

      routedPage.WaitForAssertion(() => routedPage.FindAll("[data-qa=repo-explorer-area]").Count.ShouldBe(3));
      routedPage.FindAll("[data-qa=repo-explorer-area]").ShouldAllBe(element => element.GetAttribute("data-open") == "false");
    }
  }

  file sealed class RoutedPage
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);
    private readonly RepoExplorerPlugin RepoExplorerPlugin = new();
    private readonly IRenderedComponent<CascadingValue<DevToolsPluginContext>> RenderedComponent;
    private readonly NavigationManager NavigationManager;

    private RoutedPage(BunitContext bunitContext, string subPath)
    {
      NavigationManager = bunitContext.Services.GetRequiredService<NavigationManager>();
      NavigationManager.NavigateTo(Link(subPath));
      RenderedComponent = bunitContext.Render<CascadingValue<DevToolsPluginContext>>
      (
        componentParameterCollectionBuilder => componentParameterCollectionBuilder
          .Add(cascadingValue => cascadingValue.Value, new DevToolsPluginContext(RepoExplorerPlugin, subPath))
          .AddChildContent<RepoExplorerPage>()
      );
      RenderedComponent.WaitForAssertion(() => RenderedComponent.Find("[data-qa=repo-explorer-tree]").ShouldNotBeNull(), Wait);
    }

    public string Url => "/" + NavigationManager.ToBaseRelativePath(NavigationManager.Uri);

    public int HistoryCount => ((Bunit.TestDoubles.BunitNavigationManager)NavigationManager).History.Count;

    public static RoutedPage Render(BunitContext bunitContext, string subPath) => new(bunitContext, subPath);

    public IElement Find(string selector) => RenderedComponent.Find(selector);

    public IReadOnlyList<IElement> FindAll(string selector) => RenderedComponent.FindAll(selector);

    public IElement Node(string nodeKey) => Find($"[data-qa=repo-explorer-node][data-node-key=\"{nodeKey}\"]");

    public void WaitForAssertion(Action assertion) => RenderedComponent.WaitForAssertion(assertion, Wait);

    public void WaitForPane(string pane) =>
      WaitForAssertion(() => Find("[data-qa=repo-explorer-pane]").GetAttribute("data-pane").ShouldBe(pane, Find("[data-qa=repo-explorer-pane]").TextContent));

    public void WaitForNode(string nodeKey) =>
      WaitForAssertion(() => Find("[data-qa=repo-explorer-pane]").GetAttribute("data-node-key").ShouldBe(nodeKey, Find("[data-qa=repo-explorer-pane]").TextContent));

    public Task ClickAsync(string selector) => RenderedComponent.InvokeAsync(() => Find(selector).ClickAsync(new()));

    public Task FilterAsync(string filter) => RenderedComponent.InvokeAsync(() => Find("[data-qa=repo-explorer-filter]").InputAsync(new ChangeEventArgs { Value = filter }));

    public string[] Crumbs() =>
      [.. FindAll("[data-qa=repo-explorer-crumb]").Select(element => $"{element.GetAttribute("data-crumb")}={element.TextContent}={element.GetAttribute("href")}")];

    public Task ClickNodeAsync(string nodeKey) => RenderedComponent.InvokeAsync(() => Node(nodeKey).ClickAsync(new()));

    public Task FollowAsync() =>
      RenderedComponent.InvokeAsync
      (
        () =>
        {
          string relative = NavigationManager.ToBaseRelativePath(NavigationManager.Uri);
          string path = relative.Split('#', '?')[0];
          string subPath = path.Length > RepoExplorerPlugin.Id.Length ? path[(RepoExplorerPlugin.Id.Length + 1)..] : "";
          RenderedComponent.Render
          (
            componentParameterCollectionBuilder => componentParameterCollectionBuilder
              .Add(cascadingValue => cascadingValue.Value, new DevToolsPluginContext(RepoExplorerPlugin, subPath))
              .AddChildContent<RepoExplorerPage>()
          );
        }
      );

    public async Task NavigateAsync(string subPath)
    {
      NavigationManager.NavigateTo(Link(subPath));
      await FollowAsync();
    }

    private string Link(string subPath) => new DevToolsPluginContext(RepoExplorerPlugin, subPath).Link(subPath);
  }

  file static class RoutesHost
  {
    public static BunitContext NewContext(string repositoryRoot)
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.Services.AddSingleton<IRepositoryLoader, InMemoryRepositoryLoader>();
      hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddRepoExplorer(repositoryRoot));
      hostApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

      ServiceCollection serviceCollection = new();
      serviceCollection.AddRazorComponents().AddInteractiveServerComponents();
      HashSet<Type> serverTypes = [.. serviceCollection.Select(serviceDescriptor => serviceDescriptor.ServiceType)];

      BunitContext bunitContext = new();
      bunitContext.JSInterop.Mode = JSRuntimeMode.Loose;
      foreach (ServiceDescriptor serviceDescriptor in hostApplicationBuilder.Services.Where(serviceDescriptor => !serverTypes.Contains(serviceDescriptor.ServiceType)))
      {
        bunitContext.Services.Add(serviceDescriptor);
      }

      bunitContext.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
      return bunitContext;
    }
  }

  file sealed class InMemoryRepositoryLoader : IRepositoryLoader
  {
    private const string Foundation = """
      namespace App.Foundation;

      public enum HttpVerb { Get, Post, Put, Delete }

      [System.AttributeUsage(System.AttributeTargets.Class)]
      public sealed class ApiRouteAttribute(string template, HttpVerb httpVerb) : System.Attribute;

      public interface IRequest<TResponse>;

      public interface IRequestHandler<TRequest, TResponse>;
      """;

    private const string Orders = """
      namespace App.Features.Orders;

      using App.Foundation;

      public class Order;

      public static class GetOrder
      {
        [ApiRoute("api/orders/{Id}", HttpVerb.Get)]
        public sealed class Query : IRequest<Order>;
      }

      public static class DeleteOrder
      {
        [ApiRoute("api/orders/{Id}", HttpVerb.Delete)]
        public sealed class Command : IRequest<bool>;
      }

      public static class CreateOrder
      {
        [ApiRoute("api/orders", HttpVerb.Post)]
        public sealed class Command : IRequest<Order>;
      }

      public sealed class GetOrderHandler : IRequestHandler<GetOrder.Query, Order>;

      public sealed class CreateOrderHandler : IRequestHandler<CreateOrder.Command, Order>;
      """;

    private const string Admin = """
      namespace App.Features.Admin.Roles;

      using App.Foundation;

      public static class ListRoles
      {
        [ApiRoute("api/admin/roles", HttpVerb.Get)]
        public sealed class Query : IRequest<string>;
      }
      """;

    private const string Health = """
      namespace App.Features.Health;

      using App.Foundation;

      public static class Ping
      {
        [ApiRoute("health", HttpVerb.Get)]
        public sealed class Query : IRequest<string>;
      }

      public sealed class PingHandler : IRequestHandler<Ping.Query, string>;
      """;

    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      AdhocWorkspace adhocWorkspace = new();
      string projectFolder = Path.Combine(repositoryRoot, "source/app-domain");
      ProjectInfo projectInfo = ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, "app-domain", "app-domain", LanguageNames.CSharp, filePath: Path.Combine(projectFolder, "app-domain.csproj"))
        .WithDefaultNamespace("App")
        .WithMetadataReferences([MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);
      Project project = adhocWorkspace.AddProject(projectInfo);
      foreach ((string fileName, string text) in new[] { ("foundation.cs", Foundation), ("orders.cs", Orders), ("admin.cs", Admin), ("health.cs", Health) })
      {
        adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), fileName, filePath: Path.Combine(projectFolder, fileName), loader: TextLoader.From(TextAndVersion.Create(SourceText.From(text), VersionStamp.Default))));
      }

      return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "route-repository.slnx"), ImmutableArray<string>.Empty, adhocWorkspace));
    }
  }
}
