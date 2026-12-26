#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package bunit
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:project $(SourceDirectory)timewarp-dev-tools-diagrams/timewarp-dev-tools-diagrams.csproj
#:project $(SourceDirectory)timewarp-dev-tools-state/timewarp-dev-tools-state.csproj
#:project $(TestsDirectory)timewarp-dev-tools-diagrams-test-providers/timewarp-dev-tools-diagrams-test-providers.csproj
#:property PublishAot=false

#region Purpose
// The Diagrams sidebar on a repository with many models: the name/path filter and its match count,
// the kind groups' counts and collapse, the Hide test models toggle, the full path on hover, and the
// Hide list / Show list toggle (task 015).
#endregion

#region Design
// Renders DiagramsPage with bUnit the way diagrams-plugin.render.cs does: the services
// AddTimeWarpDevTools registers, copied into bUnit without the server Razor component services, the
// generated mediator, an interactive renderer and loose JS interop, the fake diagram providers from
// tests/timewarp-dev-tools-diagrams-test-providers (the plugin ships no reader), and a FolderRepositoryLoader (an
// AdhocWorkspace over the folder's files, so no restore or design-time build). The many-repository
// fixture has 36 models under source/ and 8 under tests/; with the observed package diagram the
// catalog holds 45 entries. Each event is found and fired inside InvokeAsync: the page re-renders once
// more after its first render (RefreshCatalog), which can retire a handler found outside it. The browser layout (independent scrolling, source below the diagram) is
// diagrams-layout.browser.cs.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DiagramsSidebar_
{
  using System.Collections.Immutable;
  using System.Reflection;
  using Bunit;
  using Microsoft.AspNetCore.Components;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools.Diagrams;
  using TimeWarp.DevTools.Diagrams.Catalog;
  using TimeWarp.DevTools.Diagrams.Components.Pages;
  using TimeWarp.DevTools.Diagrams.Features.Diagrams;
  using TimeWarp.DevTools.Diagrams.TestProviders;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("Diagrams")]
  [Timeout(120_000)]
  public class Sidebar_Given_
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Sidebar_Given_>();

    public static async Task WatcherFailure_Should_ReplaceLiveWithTheReason()
    {
      await using BunitContext bunitContext = SidebarHost.NewContext(SidebarHost.Fixture("sample-repository"));
      DiagramWorkspace diagramWorkspace = bunitContext.Services.GetRequiredService<DiagramWorkspace>();
      IRenderedComponent<DiagramsPage> renderedComponent = await RenderAsync(bunitContext);
      renderedComponent.Find("[data-qa=diagrams-live]").TextContent.ShouldBe("Live");

      const BindingFlags WatcherBindingFlags = BindingFlags.NonPublic | BindingFlags.Instance;
      object watcher = typeof(DiagramWorkspace).GetField("FileSystemWatcher", WatcherBindingFlags)!.GetValue(diagramWorkspace)!;
      typeof(FileSystemWatcher).GetMethod("OnError", WatcherBindingFlags)!.Invoke(watcher, [new ErrorEventArgs(new IOException("watch failed"))]);

      renderedComponent.WaitForAssertion(() =>
      {
        renderedComponent.FindAll("[data-qa=diagrams-live]").ShouldBeEmpty();
        renderedComponent.Find("[data-qa=diagrams-live-message]").TextContent.ShouldContain("watch failed");
      }, Wait);
    }

    public static async Task IdlePage_Should_KeepItsViewOnFailureAndFollowTheNextOpen()
    {
      await using BunitContext bunitContext = SidebarHost.NewContext(SidebarHost.Fixture("sample-repository"));
      DiagramWorkspace diagramWorkspace = bunitContext.Services.GetRequiredService<DiagramWorkspace>();
      IRenderedComponent<DiagramsPage> renderedComponent = await RenderAsync(bunitContext);
      string selection = renderedComponent.Find("[data-qa=diagrams-selected-name]").TextContent;

      await diagramWorkspace.OpenAsync(SidebarHost.Fixture("missing"));
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-out-of-date]").TextContent.ShouldContain(SidebarHost.Fixture("missing")), Wait);
      renderedComponent.Find("[data-qa=diagrams-out-of-date]").TextContent.ShouldContain("Diagrams could not load");
      renderedComponent.Find("[data-qa=diagrams-selected-name]").TextContent.ShouldBe(selection);
      (await diagramWorkspace.ReloadAsync()).RepositoryRoot.ShouldBe(SidebarHost.Fixture("missing"));

      await diagramWorkspace.OpenAsync("");
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-out-of-date]").TextContent.ShouldContain("empty path"), Wait);
      renderedComponent.Find("[data-qa=diagrams-selected-name]").TextContent.ShouldBe(selection);
      renderedComponent.FindAll("[data-qa=diagrams-live]").ShouldBeEmpty();

      string laterRoot = SidebarHost.Fixture("many-repository");
      await diagramWorkspace.OpenAsync(laterRoot);
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-root]").TextContent.ShouldBe(laterRoot), Wait);
      renderedComponent.FindAll("[data-qa=diagrams-out-of-date]").ShouldBeEmpty();
    }

    public static async Task ManyRepository_Should_HideTestModelsByDefaultAndCountThem()
    {
      await using BunitContext bunitContext = SidebarHost.NewContext(SidebarHost.Fixture("many-repository"));
      IRenderedComponent<DiagramsPage> renderedComponent = await RenderAsync(bunitContext);

      renderedComponent.Find("[data-qa=diagrams-hide-tests]").HasAttribute("checked").ShouldBeTrue();
      renderedComponent.Find("[data-qa=diagrams-match-count]").GetAttribute("data-shown").ShouldBe("37");
      renderedComponent.Find("[data-qa=diagrams-match-count]").GetAttribute("data-total").ShouldBe("45");
      renderedComponent.Find("[data-qa=diagrams-hidden-tests]").GetAttribute("data-count").ShouldBe("8");
      renderedComponent.Find("[data-qa=diagrams-hidden-tests]").TextContent.ShouldBe("8 test models hidden");
      KindCounts(renderedComponent).ShouldBe(["observed-package=1", "state-machine=26", "class-model=10"]);
      renderedComponent.FindAll("[data-qa=diagrams-kind-count]").Select(element => element.TextContent).ShouldBe(["(1)", "(26)", "(10)"]);
      ItemPaths(renderedComponent).ShouldNotContain(path => path.StartsWith("tests/", StringComparison.Ordinal));
      renderedComponent.FindAll("[data-qa=diagrams-item]:has([data-qa=diagrams-item-error])").Select(element => element.GetAttribute("data-name")).ShouldBeEmpty();
      renderedComponent.Find("[data-qa=diagrams-selected-name]").TextContent.ShouldBe("credit-hold");

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=diagrams-hide-tests]").ChangeAsync(new ChangeEventArgs { Value = false }));

      renderedComponent.WaitForAssertion(() => renderedComponent.FindAll("[data-qa=diagrams-hidden-tests]").ShouldBeEmpty(), Wait);
      renderedComponent.Find("[data-qa=diagrams-hide-tests]").HasAttribute("checked").ShouldBeFalse();
      renderedComponent.Find("[data-qa=diagrams-match-count]").GetAttribute("data-shown").ShouldBe("45");
      KindCounts(renderedComponent).ShouldBe(["observed-package=1", "state-machine=32", "class-model=12"]);
      ItemPaths(renderedComponent).Count(path => path.StartsWith("tests/", StringComparison.Ordinal)).ShouldBe(8);
    }

    public static async Task Filter_Should_MatchTheNameOrThePathIgnoringCase()
    {
      await using BunitContext bunitContext = SidebarHost.NewContext(SidebarHost.Fixture("many-repository"));
      IRenderedComponent<DiagramsPage> renderedComponent = await RenderAsync(bunitContext);

      IStore store = bunitContext.Services.GetRequiredService<IStore>();
      DiagramsState beforeDiagramsState = store.GetState<DiagramsState>();
      beforeDiagramsState.DiagramCatalogResult.ShouldNotBeNull();
      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=diagrams-filter]").InputAsync(new ChangeEventArgs { Value = "INVOICE" }));

      renderedComponent.WaitForAssertion(() => ItemNames(renderedComponent).ShouldBe(["invoice-approval"]), Wait);
      DiagramsState afterDiagramsState = store.GetState<DiagramsState>();
      afterDiagramsState.DiagramCatalogResult.ShouldBeSameAs(beforeDiagramsState.DiagramCatalogResult);
      afterDiagramsState.CollapsedKinds.ShouldBeSameAs(beforeDiagramsState.CollapsedKinds);
      renderedComponent.Find("[data-qa=diagrams-match-count]").TextContent.Trim().ShouldBe("1 of 45");
      renderedComponent.Find("[data-qa=diagrams-hidden-tests]").TextContent.ShouldBe("1 test model hidden");
      KindCounts(renderedComponent).ShouldBe(["state-machine=1"]);

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=diagrams-filter]").InputAsync(new ChangeEventArgs { Value = "features/Routing/" }));

      renderedComponent.WaitForAssertion(() => ItemNames(renderedComponent).ShouldBe(["detour-approval", "eta-update", "geofence-alert", "route-planning"]), Wait);
      renderedComponent.FindAll("[data-qa=diagrams-hidden-tests]").ShouldBeEmpty();

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=diagrams-filter]").InputAsync(new ChangeEventArgs { Value = "no-such-model" }));

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-no-matches]").ShouldNotBeNull(), Wait);
      renderedComponent.FindAll("[data-qa=diagrams-item]").ShouldBeEmpty();
      renderedComponent.Find("[data-qa=diagrams-selected-name]").TextContent.ShouldBe("credit-hold");

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=diagrams-filter-clear]").ClickAsync(new()));

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-match-count]").GetAttribute("data-shown").ShouldBe("37"), Wait);
      renderedComponent.Find("[data-qa=diagrams-filter]").GetAttribute("value").ShouldBe("");
      renderedComponent.FindAll("[data-qa=diagrams-filter-clear]").ShouldBeEmpty();
    }

    public static async Task KindGroup_Should_CollapseAndExpandFromItsSummary()
    {
      await using BunitContext bunitContext = SidebarHost.NewContext(SidebarHost.Fixture("many-repository"));
      IRenderedComponent<DiagramsPage> renderedComponent = await RenderAsync(bunitContext);
      renderedComponent.FindAll("[data-qa=diagrams-kind-group]").ShouldAllBe(element => element.HasAttribute("open"));

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=diagrams-kind-group][data-kind=state-machine] [data-qa=diagrams-kind-summary]").ClickAsync(new()));

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-kind-group][data-kind=state-machine]").GetAttribute("data-open").ShouldBe("false"), Wait);
      renderedComponent.Find("[data-qa=diagrams-kind-group][data-kind=state-machine]").HasAttribute("open").ShouldBeFalse();
      renderedComponent.Find("[data-qa=diagrams-kind-group][data-kind=class-model]").HasAttribute("open").ShouldBeTrue();
      renderedComponent.Find("[data-qa=diagrams-kind-group][data-kind=state-machine] [data-qa=diagrams-kind-count]").GetAttribute("data-count").ShouldBe("26");

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=diagrams-kind-group][data-kind=state-machine] [data-qa=diagrams-kind-summary]").ClickAsync(new()));

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-kind-group][data-kind=state-machine]").HasAttribute("open").ShouldBeTrue(), Wait);
    }

    public static async Task Items_Should_CarryTheirFullPathInTheTitle()
    {
      await using BunitContext bunitContext = SidebarHost.NewContext(SidebarHost.Fixture("many-repository"));
      IRenderedComponent<DiagramsPage> renderedComponent = await RenderAsync(bunitContext);

      AngleSharp.Dom.IElement itemElement = renderedComponent.Find("[data-qa=diagrams-item][data-name=invoice-approval]");

      itemElement.GetAttribute("title").ShouldBe("source/fleet-workflows/features/billing/state-machines/invoice-approval-machine.cs");
      itemElement.QuerySelector("[data-qa=diagrams-item-path]").ShouldNotBeNull().TextContent.ShouldBe("source/fleet-workflows/features/billing/state-machines/invoice-approval-machine.cs");
    }

    public static async Task ListToggle_Should_HideAndShowTheSidebar()
    {
      await using BunitContext bunitContext = SidebarHost.NewContext(SidebarHost.Fixture("sample-repository"));
      IRenderedComponent<DiagramsPage> renderedComponent = await RenderAsync(bunitContext);
      renderedComponent.Find("[data-qa=diagrams-toggle-list]").TextContent.Trim().ShouldBe("Hide list");

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=diagrams-toggle-list]").ClickAsync(new()));

      renderedComponent.WaitForAssertion(() => renderedComponent.FindAll("[data-qa=diagrams-sidebar]").ShouldBeEmpty(), Wait);
      renderedComponent.Find("[data-qa=diagrams-body]").ClassList.ShouldContain("list-hidden");
      renderedComponent.Find("[data-qa=diagrams-toggle-list]").TextContent.Trim().ShouldBe("Show list");
      renderedComponent.Find("[data-qa=diagrams-toggle-list]").GetAttribute("aria-expanded").ShouldBe("false");
      renderedComponent.Find("[data-qa=diagram-viewport]").ShouldNotBeNull();

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=diagrams-toggle-list]").ClickAsync(new()));

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-sidebar]").ShouldNotBeNull(), Wait);
      renderedComponent.Find("[data-qa=diagrams-body]").ClassList.ShouldNotContain("list-hidden");
    }

    private static async Task<IRenderedComponent<DiagramsPage>> RenderAsync(BunitContext bunitContext)
    {
      IRenderedComponent<DiagramsPage> renderedComponent = bunitContext.Render<DiagramsPage>();
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-selected-name]").ShouldNotBeNull(), Wait);
      await Task.CompletedTask;
      return renderedComponent;
    }

    private static string[] KindCounts(IRenderedComponent<DiagramsPage> renderedComponent) =>
      [.. renderedComponent.FindAll("[data-qa=diagrams-kind-group]").Select(element => $"{element.GetAttribute("data-kind")}={element.QuerySelector("[data-qa=diagrams-kind-count]")?.GetAttribute("data-count")}")];

    private static string[] ItemNames(IRenderedComponent<DiagramsPage> renderedComponent) =>
      [.. renderedComponent.FindAll("[data-qa=diagrams-item]").Select(element => element.GetAttribute("data-name") ?? "")];

    private static string[] ItemPaths(IRenderedComponent<DiagramsPage> renderedComponent) =>
      [.. renderedComponent.FindAll("[data-qa=diagrams-item-path]").Select(element => element.TextContent)];
  }

  file static class SidebarHost
  {
    public static BunitContext NewContext(string repositoryRoot)
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.Services.AddSingleton<IRepositoryLoader, FolderRepositoryLoader>();
      hostApplicationBuilder.Services.Configure<DiagramsOptions>(diagramsOptions => diagramsOptions.DebounceMilliseconds = 50);
      hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddDiagrams(repositoryRoot));
      hostApplicationBuilder.Services.AddFakeDiagramProviders();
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

    public static string Fixture(string name) => RepoFile("tests", "fixtures", "diagrams", name);

    public static string RepoFile(params string[] parts)
    {
      DirectoryInfo? directoryInfo = new FileInfo(ThisFile()).Directory;
      while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-dev-tools.slnx")))
      {
        directoryInfo = directoryInfo.Parent;
      }

      string root = directoryInfo?.FullName ?? throw new InvalidOperationException("No timewarp-dev-tools.slnx above the test file.");
      return Path.Combine([root, .. parts]);
    }

    private static string ThisFile([CallerFilePath] string callerPath = "") => callerPath;
  }

  file sealed class FolderRepositoryLoader : IRepositoryLoader
  {
    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      string[] solutionPaths = Directory.GetFiles(repositoryRoot, "*.slnx");
      if (solutionPaths.Length == 0)
      {
        return Task.FromResult(RepositoryLoad.FromMessage($"No .slnx file at the repository root {repositoryRoot}."));
      }

      AdhocWorkspace adhocWorkspace = new();
      foreach (string projectPath in Directory.GetFiles(repositoryRoot, "*.csproj", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
      {
        string projectName = Path.GetFileNameWithoutExtension(projectPath);
        Project project = adhocWorkspace.AddProject(ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, projectName, projectName, LanguageNames.CSharp, filePath: projectPath));
        foreach (string documentPath in Directory.GetFiles(Path.GetDirectoryName(projectPath)!, "*.cs", SearchOption.AllDirectories))
        {
          adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), Path.GetFileName(documentPath), filePath: documentPath, loader: TextLoader.From(TextAndVersion.Create(SourceText.From(""), VersionStamp.Default))));
        }
      }

      return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, solutionPaths[0], ImmutableArray<string>.Empty, adhocWorkspace));
    }
  }
}
