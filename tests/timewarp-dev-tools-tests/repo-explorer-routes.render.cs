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
// The Repo Explorer page under a deep link (task 020): the project, slice and type panes with their
// breadcrumbs, the tree opened down to the node, a tree click putting the node in the URL, a new
// sub-path from the router moving the pane, and the message for an unknown node. The slug rule and
// the route match on their own are node-route.match.cs.
#endregion

#region Design
// Renders RepoExplorerPage with bUnit as repo-explorer-tree.render.cs does (the services
// AddTimeWarpDevTools registers minus the server Razor services, the generated mediator, an
// interactive renderer, loose JS interop) under a CascadingValue of DevToolsPluginContext, which is
// what the shell's PluginHost cascades. RoutedPage stands in for the shell's router: Follow reads
// bUnit's NavigationManager URL and cascades a new context with its sub-path, the way the router
// does after a navigation (a tree click, a link, Back or Forward); the browser's own history is
// covered by repo-explorer-deep-links.browser.cs. A step from one type to another waits on the
// pane's node key (WaitForNode), since the pane kind is already "type" before the follow lands.
// bUnit's NavigateTo sets Uri in a work item it queues on the renderer's dispatcher, so Follow reads
// the URL inside its own dispatcher work item, which runs after that one; read from the test thread,
// the URL can still be the old one and the page is handed the old sub-path.
// The repository is in memory (an AdhocWorkspace, sources as strings, the runtime's core library as
// the only reference): app-domain has an Orders slice with a route and its handler, an Admin.Roles
// slice with a nested and a generic type, the platform slice, substrate and outside types; App.Web
// has a dotted project name; tests/app-tests is a test project by its path. The load carries two
// workspace diagnostics, one naming app-domain's project file.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerRoutes_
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
  using TimeWarp.DevTools.RepoExplorer.Map;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("RepoExplorer")]
  [Timeout(120_000)]
  public class Routes_Given_
  {
    private const string OrderQuery = "types/app-features-orders-getorder-query";
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);
    private static string RepositoryRoot = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Routes_Given_>();

    public static async Task SetupOnce()
    {
      RepositoryRoot = Path.Combine(Path.GetTempPath(), "repo-explorer-routes-" + Guid.NewGuid().ToString("N"));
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

    public static async Task ReloadAfterFirstLoadFailed_Should_FollowTheOriginalTypeLink()
    {
      string root = Path.Combine(RepositoryRoot, "repaired");
      await using BunitContext bunitContext = RoutesHost.NewContext(root);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, OrderQuery, expectFailure: true);

      Directory.CreateDirectory(root);
      await routedPage.ClickAsync("reload");

      routedPage.WaitForPane("type");
      routedPage.Url.ShouldBe("/repo-explorer/" + OrderQuery);
      routedPage.Find("[data-qa=repo-explorer-pane-title]").TextContent.ShouldBe("App.Features.Orders.GetOrder.Query");
    }

    public static async Task ReopeningAfterFailure_Should_KeepTheFilterOpenProjectAndLink()
    {
      await using BunitContext bunitContext = RoutesHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "");
      await routedPage.ClickNodeAsync("project:source/app-domain/app-domain.csproj");
      await routedPage.FollowAsync();
      await routedPage.InputAsync("filter", "Order");
      await routedPage.ClickAsync("change");
      await routedPage.InputAsync("path", Path.Combine(RepositoryRoot, "missing"));
      await routedPage.ClickAsync("open");
      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=repo-explorer-message]").TextContent.ShouldContain("missing"));

      await routedPage.InputAsync("path", RepositoryRoot);
      await routedPage.ClickAsync("open");

      routedPage.WaitForPane("project");
      routedPage.Url.ShouldBe("/repo-explorer/projects/app-domain");
      routedPage.Find("[data-qa=repo-explorer-filter]").GetAttribute("value").ShouldBe("Order");
      await routedPage.ClickAsync("filter-clear");
      routedPage.Node("project:source/app-domain/app-domain.csproj").GetAttribute("aria-expanded").ShouldBe("true");
    }

    public static async Task ColdTypeLink_Should_ShowTheTypePaneAndOpenTheTreeToIt()
    {
      await using BunitContext bunitContext = RoutesHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, OrderQuery);

      routedPage.WaitForPane("type");
      routedPage.Find("[data-qa=repo-explorer-pane-title]").TextContent.ShouldBe("App.Features.Orders.GetOrder.Query");
      routedPage.Find("[data-qa=repo-explorer-type-kind]").TextContent.ShouldBe("class");
      routedPage.Find("[data-qa=repo-explorer-type-project]").GetAttribute("href").ShouldBe("/repo-explorer/projects/app-domain");
      routedPage.Find("[data-qa=repo-explorer-type-slice]").GetAttribute("href").ShouldBe("/repo-explorer/projects/app-domain/slices/orders");
      routedPage.Find("[data-qa=repo-explorer-type-location]").TextContent.ShouldStartWith("source/app-domain/orders.cs:");
      IElement routeElement = routedPage.Find("[data-qa=repo-explorer-type-route]");
      routeElement.GetAttribute("data-route").ShouldBe("GET api/orders/{Id}");
      routeElement.GetAttribute("data-role").ShouldBe("request");
      routeElement.QuerySelector("[data-qa=repo-explorer-type-route-link]")!.GetAttribute("href").ShouldBe("/repo-explorer/routes/get/api-orders-id");
      routeElement.QuerySelector("a.mono")!.GetAttribute("href").ShouldBe("/repo-explorer/types/app-features-orders-getorderhandler");
      routedPage.Crumbs().ShouldBe
      ([
        "repository=tree-repository=/repo-explorer",
        "project=app-domain=/repo-explorer/projects/app-domain",
        "slice=Orders=/repo-explorer/projects/app-domain/slices/orders",
        "type=GetOrder.Query=/repo-explorer/types/app-features-orders-getorder-query",
      ]);
      routedPage.Find("[data-qa=repo-explorer-crumb][data-crumb=type]").GetAttribute("aria-current").ShouldBe("page");

      routedPage.Find("[data-qa=repo-explorer-project][data-project=app-domain]").GetAttribute("data-open").ShouldBe("true");
      routedPage.Find("[data-qa=repo-explorer-slice][data-slice=Orders]").GetAttribute("data-open").ShouldBe("true");
      routedPage.Node("type:type-app-features-orders-getorder-query").GetAttribute("aria-current").ShouldBe("true");
      routedPage.Find("[data-qa=repo-explorer-project][data-project=App\\.Web]").GetAttribute("data-open").ShouldBe("false");
      routedPage.FindAll("[data-qa=repo-explorer-overview]").ShouldBeEmpty();
    }

    public static async Task HandlerTypeLink_Should_ListItsRouteAsTheHandler()
    {
      await using BunitContext bunitContext = RoutesHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "types/app-features-orders-getorderhandler");

      routedPage.WaitForPane("type");
      IElement routeElement = routedPage.Find("[data-qa=repo-explorer-type-route]");
      routeElement.GetAttribute("data-role").ShouldBe("handler");
      routeElement.QuerySelector("[data-qa=repo-explorer-type-route-link]")!.GetAttribute("href").ShouldBe("/repo-explorer/routes/get/api-orders-id");
      routeElement.QuerySelector("a.mono")!.GetAttribute("href").ShouldBe("/repo-explorer/" + OrderQuery);

      await routedPage.NavigateAsync("types/app-features-orders-order");

      routedPage.WaitForNode("type:type-app-features-orders-order");
      routedPage.Find("[data-qa=repo-explorer-type-no-routes]").TextContent.ShouldBe("No [ApiRoute] route names this type as its request or its handler.");
    }

    public static async Task ProjectLink_Should_ShowItsSlicesTypesAndDiagnostics()
    {
      await using BunitContext bunitContext = RoutesHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "projects/app-domain");

      routedPage.WaitForPane("project");
      routedPage.Find("[data-qa=repo-explorer-pane-title]").TextContent.Trim().ShouldBe("app-domain");
      routedPage.Find("[data-qa=repo-explorer-project-path]").TextContent.ShouldBe("source/app-domain/app-domain.csproj");
      routedPage.Find("[data-qa=repo-explorer-project-slice-root]").TextContent.ShouldBe("App.Features");
      routedPage.Find("[data-qa=repo-explorer-project-type-count]").TextContent.ShouldBe("14");
      routedPage.FindAll("[data-qa=repo-explorer-project-slice]")
        .Select(element => $"{element.GetAttribute("data-slice")}/{element.GetAttribute("data-tier")}={element.GetAttribute("data-count")}")
        .ShouldBe(["Admin.Roles/product=3", "Orders/product=5", "Applications/platform=1", "Substrate/substrate=1", "Outside slices/outside=4"]);
      routedPage.Find("[data-qa=repo-explorer-project-slice][data-slice=Orders] a").GetAttribute("href").ShouldBe("/repo-explorer/projects/app-domain/slices/orders");
      routedPage.FindAll("[data-qa=repo-explorer-pane-type]").Count.ShouldBe(14);
      routedPage.Find("[data-qa=repo-explorer-pane-type][data-type=\"App.Features.Admin.Roles.Box<T>\"] a").GetAttribute("href").ShouldBe("/repo-explorer/types/app-features-admin-roles-box-t-");
      routedPage.FindAll("[data-qa=repo-explorer-project-diagnostics] li").Select(element => element.TextContent)
        .ShouldBe([$"Msbuild failed when processing the file '{Path.Combine(RepositoryRoot, "source/app-domain/app-domain.csproj")}'"]);
      routedPage.Crumbs().ShouldBe(["repository=tree-repository=/repo-explorer", "project=app-domain=/repo-explorer/projects/app-domain"]);
      routedPage.Node("project:source/app-domain/app-domain.csproj").GetAttribute("aria-current").ShouldBe("true");

      await routedPage.NavigateAsync("projects/app-web");

      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=repo-explorer-project-pane]").GetAttribute("data-project").ShouldBe("App.Web"));
      routedPage.Find("[data-qa=repo-explorer-project-no-diagnostics]").ShouldNotBeNull();
    }

    public static async Task SliceLink_Should_ShowItsTierProjectAndTypes()
    {
      await using BunitContext bunitContext = RoutesHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "projects/app-domain/slices/admin-roles");

      routedPage.WaitForPane("slice");
      routedPage.Find("[data-qa=repo-explorer-pane-title]").TextContent.ShouldBe("Admin.Roles");
      routedPage.Find("[data-qa=repo-explorer-slice-tier]").TextContent.ShouldBe("product");
      routedPage.Find("[data-qa=repo-explorer-slice-project]").GetAttribute("href").ShouldBe("/repo-explorer/projects/app-domain");
      routedPage.Find("[data-qa=repo-explorer-slice-type-count]").TextContent.ShouldBe("3");
      routedPage.FindAll("[data-qa=repo-explorer-pane-type]").Select(element => element.GetAttribute("data-type"))
        .ShouldBe(["App.Features.Admin.Roles.Box<T>", "App.Features.Admin.Roles.CreateRole", "App.Features.Admin.Roles.CreateRole.Handler"]);
      routedPage.Crumbs().Length.ShouldBe(3);
      routedPage.Find("[data-qa=repo-explorer-project][data-project=app-domain]").GetAttribute("data-open").ShouldBe("true");
      routedPage.Find("[data-qa=repo-explorer-slice][data-slice=Admin\\.Roles]").GetAttribute("data-open").ShouldBe("false");
      routedPage.Node("project:source/app-domain/app-domain.csproj|slice:Product:Admin.Roles").GetAttribute("aria-current").ShouldBe("true");
    }

    public static async Task TreeClick_Should_PutTheNodeInTheUrlAndTheRouterShouldMoveThePane()
    {
      await using BunitContext bunitContext = RoutesHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "");
      routedPage.WaitForPane("overview");
      routedPage.Crumbs().ShouldBe(["repository=tree-repository=/repo-explorer"]);

      await routedPage.ClickNodeAsync("project:source/app-domain/app-domain.csproj");

      routedPage.Url.ShouldBe("/repo-explorer/projects/app-domain");
      routedPage.WaitForPane("project");
      await routedPage.FollowAsync();
      routedPage.Find("[data-qa=repo-explorer-project][data-project=app-domain]").GetAttribute("data-open").ShouldBe("true");

      await routedPage.ClickNodeAsync("project:source/app-domain/app-domain.csproj|slice:Product:Orders");
      routedPage.Url.ShouldBe("/repo-explorer/projects/app-domain/slices/orders");
      await routedPage.FollowAsync();
      routedPage.WaitForPane("slice");

      await routedPage.ClickNodeAsync("type:type-app-features-orders-order");
      routedPage.Url.ShouldBe("/repo-explorer/types/app-features-orders-order");
      await routedPage.FollowAsync();
      routedPage.WaitForPane("type");
      int historyCount = routedPage.HistoryCount;

      await routedPage.ClickNodeAsync("type:type-app-features-orders-order");
      routedPage.HistoryCount.ShouldBe(historyCount, "A click on the node already in the URL added a history entry.");

      await routedPage.NavigateAsync("projects/app-domain/slices/orders");

      routedPage.WaitForPane("slice");
      routedPage.Node("project:source/app-domain/app-domain.csproj|slice:Product:Orders").GetAttribute("aria-current").ShouldBe("true");
      routedPage.Node("type:type-app-features-orders-order").GetAttribute("aria-current").ShouldBe("false");

      await routedPage.NavigateAsync("");

      routedPage.WaitForPane("overview");
      routedPage.FindAll("[data-qa=repo-explorer-selection]").ShouldBeEmpty();
      routedPage.Find("[data-qa=repo-explorer-overview-routes]").TextContent.ShouldBe("1");
    }

    public static async Task UnknownNode_Should_ShowAMessageAndLeaveTheTreeWorking()
    {
      await using BunitContext bunitContext = RoutesHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "types/no-such-type");

      routedPage.WaitForPane("unknown");
      routedPage.Find("[data-qa=repo-explorer-unknown-message]").TextContent.ShouldBe("No type “no-such-type” in this repository.");
      routedPage.Find("[data-qa=repo-explorer-unknown-overview]").GetAttribute("href").ShouldBe("/repo-explorer");
      routedPage.FindAll("[data-qa=repo-explorer-node][aria-current=true]").ShouldBeEmpty();
      routedPage.Crumbs().ShouldBe(["repository=tree-repository=/repo-explorer"]);

      await routedPage.ClickNodeAsync("project:source/app-domain/app-domain.csproj");

      routedPage.WaitForPane("project");
      routedPage.Url.ShouldBe("/repo-explorer/projects/app-domain");
      routedPage.Find("[data-qa=repo-explorer-project][data-project=app-domain]").GetAttribute("data-open").ShouldBe("true");

      foreach ((string subPath, string message) in new[]
      {
        ("projects/nope", "No project “nope” in this repository."),
        ("projects/app-domain/slices/nope", "No slice “nope” in project app-domain."),
        ("somewhere/else", "The Repo Explorer has no page at “somewhere/else”."),
      })
      {
        await routedPage.NavigateAsync(subPath);
        routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=repo-explorer-unknown-message]").TextContent.ShouldBe(message));
        routedPage.FindAll("[data-qa=repo-explorer-tree]").Count.ShouldBe(1);
      }
    }

    public static async Task TestProjectLink_Should_ShowTestProjectsSoItsRowShows()
    {
      await using BunitContext bunitContext = RoutesHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "");
      routedPage.WaitForPane("overview");
      routedPage.Find("[data-qa=repo-explorer-hide-tests]").HasAttribute("checked").ShouldBeTrue();
      routedPage.FindAll("[data-qa=repo-explorer-project][data-project=app-tests]").ShouldBeEmpty();

      await routedPage.NavigateAsync("types/app-tests-ordertests");

      routedPage.WaitForPane("type");
      routedPage.Find("[data-qa=repo-explorer-hide-tests]").HasAttribute("checked").ShouldBeFalse();
      routedPage.Node("type:type-app-tests-ordertests").GetAttribute("aria-current").ShouldBe("true");
    }
  }

  file sealed class RoutedPage
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);
    private readonly RepoExplorerPlugin RepoExplorerPlugin = new();
    private readonly IRenderedComponent<CascadingValue<DevToolsPluginContext>> RenderedComponent;
    private readonly NavigationManager NavigationManager;

    private RoutedPage(BunitContext bunitContext, string subPath, bool expectFailure)
    {
      NavigationManager = bunitContext.Services.GetRequiredService<NavigationManager>();
      NavigationManager.NavigateTo(Link(subPath));
      RenderedComponent = bunitContext.Render<CascadingValue<DevToolsPluginContext>>
      (
        componentParameterCollectionBuilder => componentParameterCollectionBuilder
          .Add(cascadingValue => cascadingValue.Value, new DevToolsPluginContext(RepoExplorerPlugin, subPath))
          .AddChildContent<RepoExplorerPage>()
      );
      string selector = expectFailure ? "[data-qa=repo-explorer-message]" : "[data-qa=repo-explorer-tree]";
      RenderedComponent.WaitForAssertion(() => RenderedComponent.Find(selector).ShouldNotBeNull(), Wait);
    }

    public string Url => "/" + NavigationManager.ToBaseRelativePath(NavigationManager.Uri);

    public int HistoryCount => ((Bunit.TestDoubles.BunitNavigationManager)NavigationManager).History.Count;

    public static RoutedPage Render(BunitContext bunitContext, string subPath, bool expectFailure = false) => new(bunitContext, subPath, expectFailure);

    public IElement Find(string selector) => RenderedComponent.Find(selector);

    public IReadOnlyList<IElement> FindAll(string selector) => RenderedComponent.FindAll(selector);

    public IElement Node(string nodeKey) => Find($"[data-qa=repo-explorer-node][data-node-key=\"{nodeKey}\"]");

    public void WaitForAssertion(Action assertion) => RenderedComponent.WaitForAssertion(assertion, Wait);

    public void WaitForPane(string pane) =>
      WaitForAssertion(() => Find("[data-qa=repo-explorer-pane]").GetAttribute("data-pane").ShouldBe(pane, Find("[data-qa=repo-explorer-pane]").TextContent));

    public void WaitForNode(string nodeKey) =>
      WaitForAssertion(() => Find("[data-qa=repo-explorer-pane]").GetAttribute("data-node-key").ShouldBe(nodeKey, Find("[data-qa=repo-explorer-pane]").TextContent));

    public string[] Crumbs() =>
      [.. FindAll("[data-qa=repo-explorer-crumb]").Select(element => $"{element.GetAttribute("data-crumb")}={element.TextContent}={element.GetAttribute("href")}")];

    public Task ClickAsync(string control) => RenderedComponent.InvokeAsync(() => Find($"[data-qa=repo-explorer-{control}]").ClickAsync(new()));

    public Task InputAsync(string control, string value) =>
      RenderedComponent.InvokeAsync(() => Find($"[data-qa=repo-explorer-{control}]").InputAsync(new ChangeEventArgs { Value = value }));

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

      public enum HttpVerb { Get, Post }

      [System.AttributeUsage(System.AttributeTargets.Class)]
      public sealed class ApiRouteAttribute(string template, HttpVerb httpVerb) : System.Attribute;

      public interface IRequest<TResponse>;

      public interface IRequestHandler<TRequest, TResponse>;
      """;

    private const string Orders = """
      namespace App.Features.Orders;

      using App.Foundation;

      public class Order;
      public record OrderLine;

      public static class GetOrder
      {
        [ApiRoute("api/orders/{Id}", HttpVerb.Get)]
        public sealed class Query : IRequest<Order>;
      }

      public sealed class GetOrderHandler : IRequestHandler<GetOrder.Query, Order>;
      """;

    private const string Roles = """
      namespace App.Features.Admin.Roles;

      public static class CreateRole
      {
        public sealed class Handler;
      }

      public class Box<T>;
      """;

    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      AdhocWorkspace adhocWorkspace = new();
      AddProject
      (
        adhocWorkspace, repositoryRoot, "source/app-domain", "app-domain",
        ("foundation.cs", Foundation),
        ("orders.cs", Orders),
        ("roles.cs", Roles),
        ("platform.cs", "namespace App.Features.Applications;\n\npublic class ApplicationState;\n"),
        ("substrate.cs", "namespace App.Features;\n\npublic class BaseComponent;\n")
      );
      AddProject(adhocWorkspace, repositoryRoot, "source/app-web", "App.Web", ("program.cs", "namespace App.Web;\n\npublic class WebHost;\n"));
      AddProject(adhocWorkspace, repositoryRoot, "tests/app-tests", "app-tests", ("tests.cs", "namespace App.Tests;\n\npublic class OrderTests;\n"));
      ImmutableArray<string> diagnostics =
      [
        $"Msbuild failed when processing the file '{Path.Combine(repositoryRoot, "source/app-domain/app-domain.csproj")}'",
        "Found project reference without a matching metadata reference: shared-library",
      ];
      return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "tree-repository.slnx"), diagnostics, adhocWorkspace));
    }

    private static void AddProject(AdhocWorkspace adhocWorkspace, string repositoryRoot, string folder, string name, params (string FileName, string Text)[] documents)
    {
      string projectFolder = Path.Combine(repositoryRoot, folder);
      ProjectInfo projectInfo = ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, name, name, LanguageNames.CSharp, filePath: Path.Combine(projectFolder, name + ".csproj"))
        .WithDefaultNamespace("App")
        .WithMetadataReferences([MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);
      Project project = adhocWorkspace.AddProject(projectInfo);
      foreach ((string fileName, string text) in documents)
      {
        adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), fileName, filePath: Path.Combine(projectFolder, fileName), loader: TextLoader.From(TextAndVersion.Create(SourceText.From(text), VersionStamp.Default))));
      }
    }
  }
}
