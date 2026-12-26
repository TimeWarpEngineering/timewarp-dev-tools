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
// The Repo Explorer's related links (task 029) with fake contributors: the type and slice panes show
// a group per contributor Group with its links, ask only about the node on screen (a type by full
// name and declaring file, a slice by its folders), show no group when nothing is registered or
// nothing comes back, show a one-line note for a contributor that throws or does not answer in time
// (also one that blocks before it returns its task) while the rest of the pane renders, drop a link that is not site-relative, and ask again when a
// contributor raises LinksChanged.
#endregion

#region Design
// The harness is repo-explorer-matrix.render.cs's: RepoExplorerPage under a cascaded
// DevToolsPluginContext, with RoutedPage standing in for the shell's router. The repository is in
// memory, one project source/app-domain:
//   orders/order.cs             App.Features.Orders.Order         slice Orders
//   orders/pages/order-page.cs  App.Features.Orders.Pages.OrderPage  slice Orders (Pages is structural)
//   billing/invoice.cs          App.Features.Billing.Invoice      slice Billing
// so the Orders slice's folders are source/app-domain/orders and source/app-domain/orders/pages.
// FakeRelatedLinkContributor records each request and answers through its Answer delegate. Each
// test registers its own instances, so no state crosses tests. A group's absence is checked as a
// change (a node with links, then one without), since an absent group is also what the pane shows
// before an answer lands. The real Diagrams contributor is diagrams-related-links.render.cs.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerRelatedLinks_
{
  using System.Collections.Concurrent;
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
  using TimeWarp.DevTools.RepoExplorer.Components;
  using TimeWarp.DevTools.RepoExplorer.Components.Pages;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("RepoExplorer")]
  [Timeout(120_000)]
  public class RelatedLinks_Given_
  {
    private const string OrderType = "types/app-features-orders-order";
    private const string InvoiceType = "types/app-features-billing-invoice";
    private const string OrdersSlice = "projects/app-domain/slices/orders";
    private const string BillingSlice = "projects/app-domain/slices/billing";
    private const string Project = "projects/app-domain";
    private const string OrderFullName = "App.Features.Orders.Order";
    private static string RepositoryRoot = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<RelatedLinks_Given_>();

    public static async Task SetupOnce()
    {
      RepositoryRoot = Path.Combine(Path.GetTempPath(), "repo-explorer-related-links-" + Guid.NewGuid().ToString("N"));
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

    public static async Task TypePane_Should_ShowTheGroupWithTheContributorsLinks()
    {
      FakeRelatedLinkContributor fakeRelatedLinkContributor = new("Diagrams", FakeRelatedLinkContributor.OrdersAnswer);
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, fakeRelatedLinkContributor);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, OrderType);
      routedPage.WaitForPane("type");

      routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBe(["Diagrams"]));
      routedPage.Links("Diagrams").ShouldBe(["order-machine|State Machines|/diagrams/state-machine/order/elements/order"]);
      routedPage.Find("[data-qa=repo-explorer-related] h3").TextContent.ShouldBe("Diagrams");
      routedPage.FindAll("[data-qa=repo-explorer-related-failure]").ShouldBeEmpty();

      RelatedLinkRequest.TypeRequest typeRequest = fakeRelatedLinkContributor.RequestConcurrentQueue.ShouldHaveSingleItem().ShouldBeOfType<RelatedLinkRequest.TypeRequest>();
      typeRequest.TypeFullName.ShouldBe(OrderFullName);
      typeRequest.DeclaringFile.ShouldBe("source/app-domain/orders/order.cs");
      typeRequest.RepositoryRoot.ShouldBe(RepositoryRoot);
    }

    public static async Task SlicePane_Should_AskWithTheSlicesFoldersAndListTheLinks()
    {
      FakeRelatedLinkContributor fakeRelatedLinkContributor = new("Diagrams", FakeRelatedLinkContributor.OrdersAnswer);
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, fakeRelatedLinkContributor);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, OrdersSlice);
      routedPage.WaitForPane("slice");

      routedPage.WaitForAssertion(() => routedPage.Links("Diagrams").ShouldBe(["order-machine|State Machines|/diagrams/state-machine/order", "order-parts|Class Models|/diagrams/class-model/order-parts"]));
      routedPage.FindAll("[data-qa=repo-explorer-pane-type]").Count.ShouldBe(2);

      RelatedLinkRequest.FoldersRequest foldersRequest = fakeRelatedLinkContributor.RequestConcurrentQueue.ShouldHaveSingleItem().ShouldBeOfType<RelatedLinkRequest.FoldersRequest>();
      foldersRequest.Folders.ShouldBe(["source/app-domain/orders", "source/app-domain/orders/pages"]);
    }

    public static async Task FilteringTree_Should_SkipRedrawingSlicePaneWithRelatedLinks()
    {
      FakeRelatedLinkContributor fakeRelatedLinkContributor = new("Diagrams", FakeRelatedLinkContributor.OrdersAnswer);
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, fakeRelatedLinkContributor);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, OrdersSlice);
      routedPage.WaitForAssertion(() => routedPage.Links("Diagrams").Length.ShouldBe(2));

      IRenderedComponent<RepoExplorerDetail> detailRenderedComponent = routedPage.DetailRenderedComponent;
      int renderCount = detailRenderedComponent.RenderCount;
      await detailRenderedComponent.InvokeAsync(() => routedPage.Find("[data-qa=repo-explorer-filter]").InputAsync(new ChangeEventArgs { Value = "Invoice" }));

      routedPage.WaitForAssertion(() => routedPage.FindAll("[data-qa=repo-explorer-type]").ShouldHaveSingleItem().GetAttribute("data-type").ShouldBe("App.Features.Billing.Invoice"));
      detailRenderedComponent.RenderCount.ShouldBe(renderCount);
    }

    public static async Task FoldingSelectedSlice_Should_KeepItsAppliedRouteAndSkipRedrawingDetail()
    {
      FakeRelatedLinkContributor fakeRelatedLinkContributor = new("Diagrams", FakeRelatedLinkContributor.OrdersAnswer);
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, fakeRelatedLinkContributor);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, OrdersSlice);
      routedPage.WaitForAssertion(() => routedPage.Links("Diagrams").Length.ShouldBe(2));
      IRenderedComponent<RepoExplorerDetail> detailRenderedComponent = routedPage.DetailRenderedComponent;
      int renderCount = detailRenderedComponent.RenderCount;
      const string SelectedRow = "[data-qa=repo-explorer-node][aria-selected=true]";

      await detailRenderedComponent.InvokeAsync(() => routedPage.Find(SelectedRow).ClickAsync(new()));
      routedPage.Find(SelectedRow).GetAttribute("aria-expanded").ShouldBe("true");
      await detailRenderedComponent.InvokeAsync(() => routedPage.Find(SelectedRow).ClickAsync(new()));
      routedPage.Find(SelectedRow).GetAttribute("aria-expanded").ShouldBe("false");

      detailRenderedComponent.Instance.CurrentNodeRouteMatch?.SubPath.ShouldBe(OrdersSlice);
      detailRenderedComponent.RenderCount.ShouldBe(renderCount);
    }

    public static async Task NodeWithNoLinks_Should_ShowNoGroup()
    {
      FakeRelatedLinkContributor fakeRelatedLinkContributor = new("Diagrams", FakeRelatedLinkContributor.OrdersAnswer);
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, fakeRelatedLinkContributor);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, OrderType);
      routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBe(["Diagrams"]));

      await routedPage.NavigateAsync(InvoiceType);

      routedPage.WaitForPane("type");
      routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBeEmpty());
      routedPage.WaitForAssertion(() => fakeRelatedLinkContributor.RequestConcurrentQueue.Select(relatedLinkRequest => relatedLinkRequest.ShouldBeOfType<RelatedLinkRequest.TypeRequest>().TypeFullName).ShouldBe([OrderFullName, "App.Features.Billing.Invoice"]));

      await routedPage.NavigateAsync(OrdersSlice);
      routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBe(["Diagrams"]));

      await routedPage.NavigateAsync(BillingSlice);

      routedPage.WaitForPane("slice");
      routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBeEmpty());
      routedPage.Find("[data-qa=repo-explorer-slice-type-count]").TextContent.ShouldBe("1");
    }

    public static async Task HostWithoutAContributor_Should_ShowNoGroup()
    {
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, OrderType);
      routedPage.WaitForPane("type");
      routedPage.Groups().ShouldBeEmpty();

      await routedPage.NavigateAsync(OrdersSlice);

      routedPage.WaitForPane("slice");
      routedPage.Groups().ShouldBeEmpty();
    }

    public static async Task ThrowingContributor_Should_ShowTheFailureNoteAndTheRestOfThePane()
    {
      FakeRelatedLinkContributor diagramsFakeRelatedLinkContributor = new("Diagrams", FakeRelatedLinkContributor.OrdersAnswer);
      FakeRelatedLinkContributor throwingFakeRelatedLinkContributor = new("Runs", (_, _) => throw new InvalidOperationException("the run store is down"));
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, diagramsFakeRelatedLinkContributor, throwingFakeRelatedLinkContributor);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, OrderType);
      routedPage.WaitForPane("type");

      routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBe(["Diagrams", "Runs"]));
      routedPage.Links("Diagrams").ShouldHaveSingleItem();
      routedPage.Links("Runs").ShouldBeEmpty();
      routedPage.Failures("Runs").ShouldBe(["Runs could not list its links: the run store is down"]);
      routedPage.Failures("Diagrams").ShouldBeEmpty();
      routedPage.Find("[data-qa=repo-explorer-type-kind]").TextContent.ShouldBe("class");
      routedPage.FindAll("[data-qa=repo-explorer-type-declaration]").ShouldHaveSingleItem();
      routedPage.FindAll("[data-qa=repo-explorer-type-no-routes]").ShouldHaveSingleItem();
    }

    public static async Task SlowContributor_Should_ShowTheTimeoutNoteAndTheRestOfThePane()
    {
      TaskCompletionSource<IReadOnlyList<RelatedLink>> neverTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      FakeRelatedLinkContributor slowFakeRelatedLinkContributor = new("Diagrams", (_, _) => neverTaskCompletionSource.Task);
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, timeoutMilliseconds: 200, slowFakeRelatedLinkContributor);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, OrderType);

      routedPage.WaitForPane("type");
      routedPage.Find("[data-qa=repo-explorer-type-kind]").TextContent.ShouldBe("class");
      routedPage.WaitForAssertion(() => routedPage.Failures("Diagrams").ShouldBe(["Diagrams did not answer within 0.2 s."]));
      routedPage.Links("Diagrams").ShouldBeEmpty();
    }

    public static async Task ContributorBlockingBeforeItReturnsItsTask_Should_TimeOutAndLeaveThePaneResponsive()
    {
      using ManualResetEventSlim blockerManualResetEventSlim = new(initialState: false);
      FakeRelatedLinkContributor blockingFakeRelatedLinkContributor = new
      (
        "Runs",
        (_, _) =>
        {
          blockerManualResetEventSlim.Wait(TimeSpan.FromSeconds(60));
          return Task.FromResult<IReadOnlyList<RelatedLink>>([new RelatedLink("late", "Runs", "/runs/late")]);
        }
      );
      FakeRelatedLinkContributor diagramsFakeRelatedLinkContributor = new("Diagrams", FakeRelatedLinkContributor.OrdersAnswer);
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, timeoutMilliseconds: 200, blockingFakeRelatedLinkContributor, diagramsFakeRelatedLinkContributor);
      try
      {
        RoutedPage routedPage = RoutedPage.Render(bunitContext, OrderType);

        routedPage.WaitForPane("type");
        routedPage.Find("[data-qa=repo-explorer-type-kind]").TextContent.ShouldBe("class");
        routedPage.WaitForAssertion(() => routedPage.Failures("Runs").ShouldBe(["Runs did not answer within 0.2 s."]));
        routedPage.Links("Runs").ShouldBeEmpty();
        routedPage.Links("Diagrams").ShouldHaveSingleItem();
        routedPage.Failures("Diagrams").ShouldBeEmpty();
        blockerManualResetEventSlim.IsSet.ShouldBeFalse();
      }
      finally
      {
        blockerManualResetEventSlim.Set();
      }
    }

    public static async Task Contributor_Should_BeAskedOnlyForTheNodeShown()
    {
      FakeRelatedLinkContributor fakeRelatedLinkContributor = new("Diagrams", FakeRelatedLinkContributor.OrdersAnswer);
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, fakeRelatedLinkContributor);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "");
      routedPage.WaitForPane("overview");

      await routedPage.NavigateAsync(Project);
      routedPage.WaitForPane("project");
      await routedPage.NavigateAsync("matrix");
      routedPage.WaitForAssertion(() => routedPage.FindAll("[data-qa=repo-explorer-matrix]").ShouldHaveSingleItem());
      fakeRelatedLinkContributor.RequestConcurrentQueue.ShouldBeEmpty();

      await routedPage.NavigateAsync(OrderType);
      routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBe(["Diagrams"]));
      await routedPage.NavigateAsync(Project);
      routedPage.WaitForPane("project");
      routedPage.Groups().ShouldBeEmpty();

      fakeRelatedLinkContributor.RequestConcurrentQueue.Select(relatedLinkRequest => relatedLinkRequest.Key).ShouldBe([RelatedLinkRequest.ForType(RepositoryRoot, OrderFullName, "source/app-domain/orders/order.cs").Key]);
    }

    public static async Task UnsafeLink_Should_BeDropped()
    {
      FakeRelatedLinkContributor fakeRelatedLinkContributor = new
      (
        "Diagrams",
        (_, _) => Task.FromResult<IReadOnlyList<RelatedLink>>
        ([
          new RelatedLink("script", "State Machines", "javascript:alert(1)"),
          new RelatedLink("elsewhere", "State Machines", "//example.com/diagrams"),
          new RelatedLink("absolute", "State Machines", "https://example.com/diagrams"),
          new RelatedLink("order-machine", "State Machines", "/diagrams/state-machine/order"),
        ])
      );
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, fakeRelatedLinkContributor);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, OrderType);

      routedPage.WaitForAssertion(() => routedPage.Links("Diagrams").ShouldBe(["order-machine|State Machines|/diagrams/state-machine/order"]));
    }

    public static async Task LinksChanged_Should_AskAgainAndUpdateThePane()
    {
      FakeRelatedLinkContributor fakeRelatedLinkContributor = new("Diagrams", FakeRelatedLinkContributor.OrdersAnswer);
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, fakeRelatedLinkContributor);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, OrderType);
      routedPage.WaitForAssertion(() => routedPage.Links("Diagrams").ShouldHaveSingleItem());

      fakeRelatedLinkContributor.Answer = (_, _) => Task.FromResult<IReadOnlyList<RelatedLink>>
      ([
        new RelatedLink("order-machine", "State Machines", "/diagrams/state-machine/order/elements/order"),
        new RelatedLink("order-parts", "Class Models", "/diagrams/class-model/order-parts/elements/order"),
      ]);
      fakeRelatedLinkContributor.RaiseLinksChanged();

      routedPage.WaitForAssertion(() => routedPage.Links("Diagrams").Length.ShouldBe(2));
      fakeRelatedLinkContributor.RequestConcurrentQueue.Count.ShouldBe(2);

      fakeRelatedLinkContributor.Answer = (_, _) => Task.FromResult<IReadOnlyList<RelatedLink>>([]);
      fakeRelatedLinkContributor.RaiseLinksChanged();

      routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBeEmpty());
    }
  }

  file sealed class FakeRelatedLinkContributor
  (
    string group,
    Func<RelatedLinkRequest, CancellationToken, Task<IReadOnlyList<RelatedLink>>> answer
  ) : IRelatedLinkContributor
  {
    public event Action? LinksChanged;

    public string Group { get; } = group;

    public Func<RelatedLinkRequest, CancellationToken, Task<IReadOnlyList<RelatedLink>>> Answer { get; set; } = answer;

    public ConcurrentQueue<RelatedLinkRequest> RequestConcurrentQueue { get; } = new();

    public static Task<IReadOnlyList<RelatedLink>> OrdersAnswer(RelatedLinkRequest relatedLinkRequest, CancellationToken cancellationToken) =>
      Task.FromResult<IReadOnlyList<RelatedLink>>
      (
        relatedLinkRequest is RelatedLinkRequest.TypeRequest { TypeFullName: "App.Features.Orders.Order" }
          ? [new RelatedLink("order-machine", "State Machines", "/diagrams/state-machine/order/elements/order")]
          : relatedLinkRequest is RelatedLinkRequest.FoldersRequest foldersRequest && foldersRequest.Folders.Contains("source/app-domain/orders")
            ? [new RelatedLink("order-machine", "State Machines", "/diagrams/state-machine/order"), new RelatedLink("order-parts", "Class Models", "/diagrams/class-model/order-parts")]
            : []
      );

    public Task<IReadOnlyList<RelatedLink>> GetLinksAsync(RelatedLinkRequest relatedLinkRequest, CancellationToken cancellationToken)
    {
      RequestConcurrentQueue.Enqueue(relatedLinkRequest);
      return Answer(relatedLinkRequest, cancellationToken);
    }

    public void RaiseLinksChanged() => LinksChanged?.Invoke();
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

    public static RoutedPage Render(BunitContext bunitContext, string subPath) => new(bunitContext, subPath);

    public IRenderedComponent<RepoExplorerDetail> DetailRenderedComponent => RenderedComponent.FindComponent<RepoExplorerDetail>();

    public IElement Find(string selector) => RenderedComponent.Find(selector);

    public IReadOnlyList<IElement> FindAll(string selector) => RenderedComponent.FindAll(selector);

    public void WaitForAssertion(Action assertion) => RenderedComponent.WaitForAssertion(assertion, Wait);

    public void WaitForPane(string pane) =>
      WaitForAssertion(() => Find("[data-qa=repo-explorer-pane]").GetAttribute("data-pane").ShouldBe(pane, Find("[data-qa=repo-explorer-detail]").TextContent));

    public string[] Groups() => [.. FindAll("[data-qa=repo-explorer-related]").Select(element => element.GetAttribute("data-group") ?? "")];

    public string[] Links(string group) =>
    [
      .. FindAll($"[data-qa=repo-explorer-related][data-group=\"{group}\"] [data-qa=repo-explorer-related-link]")
        .Select
        (
          element => element.QuerySelector("[data-qa=repo-explorer-related-link-anchor]")!.TextContent + "|"
            + element.GetAttribute("data-kind") + "|"
            + element.QuerySelector("[data-qa=repo-explorer-related-link-anchor]")!.GetAttribute("href")
        ),
    ];

    public string[] Failures(string group) =>
      [.. FindAll($"[data-qa=repo-explorer-related][data-group=\"{group}\"] [data-qa=repo-explorer-related-failure]").Select(element => element.TextContent)];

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

  file static class RelatedLinksHost
  {
    public static BunitContext NewContext(string repositoryRoot, params IRelatedLinkContributor[] relatedLinkContributors) =>
      NewContext(repositoryRoot, RepoExplorerOptions.DefaultRelatedLinksTimeoutMilliseconds, relatedLinkContributors);

    public static BunitContext NewContext(string repositoryRoot, int timeoutMilliseconds, params IRelatedLinkContributor[] relatedLinkContributors)
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.Services.AddSingleton<IRepositoryLoader, InMemoryRepositoryLoader>();
      hostApplicationBuilder.Services.Configure<RepoExplorerOptions>(repoExplorerOptions => repoExplorerOptions.RelatedLinksTimeoutMilliseconds = timeoutMilliseconds);
      foreach (IRelatedLinkContributor relatedLinkContributor in relatedLinkContributors)
      {
        hostApplicationBuilder.Services.AddSingleton(relatedLinkContributor);
      }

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
    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      AdhocWorkspace adhocWorkspace = new();
      string projectFolder = Path.Combine(repositoryRoot, "source", "app-domain");
      ProjectInfo projectInfo = ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, "app-domain", "app-domain", LanguageNames.CSharp, filePath: Path.Combine(projectFolder, "app-domain.csproj"))
        .WithDefaultNamespace("App")
        .WithMetadataReferences([MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);
      Project project = adhocWorkspace.AddProject(projectInfo);
      (string RelativePath, string Text)[] documents =
      [
        ("orders/order.cs", "namespace App.Features.Orders;\n\npublic class Order;\n"),
        ("orders/pages/order-page.cs", "namespace App.Features.Orders.Pages;\n\npublic class OrderPage;\n"),
        ("billing/invoice.cs", "namespace App.Features.Billing;\n\npublic class Invoice;\n"),
      ];
      foreach ((string relativePath, string text) in documents)
      {
        string filePath = Path.Combine(projectFolder, relativePath.Replace('/', Path.DirectorySeparatorChar));
        adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), Path.GetFileName(filePath), filePath: filePath, loader: TextLoader.From(TextAndVersion.Create(SourceText.From(text), VersionStamp.Default))));
      }

      return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "related-repository.slnx"), ImmutableArray<string>.Empty, adhocWorkspace));
    }
  }
}
