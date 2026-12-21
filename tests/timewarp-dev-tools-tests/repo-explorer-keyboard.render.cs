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
// The Repo Explorer sidebar tree from the keyboard (task 023): the arrow keys move the tab stop
// between visible rows, Right and Left fold and unfold (also under a filter) without selecting or
// moving the URL, Home and End jump, Escape in the filter clears it; and the tree renders through
// <Virtualize> only past SidebarTree's threshold, with the filter still narrowing it.
#endregion

#region Design
// Renders RepoExplorerPage with bUnit the way repo-explorer-tree.render.cs does: the services
// AddTimeWarpDevTools registers (minus the server Razor component services), the generated
// mediator, an interactive renderer and loose JS interop, over an in-memory AdhocWorkspace. Two
// projects, app-domain (slices Orders, Applications, Substrate, Outside slices) and app-web (Orders,
// Billing, Outside slices); RepositoryMap orders them app-domain, app-web. The virtualization test
// adds a third, app-big, with one slice of 400 types, so the open tree passes the threshold.
// A key is fired on the row button that has it after a focus event on it, the way the browser
// delivers it (the tree moves from the row that last took focus); the tab stop is
// the one row with tabindex 0. Focus itself and the scroll are the browser's (JS interop is loose
// here), so repo-explorer-large-tree.browser.cs checks them. Each event is fired inside InvokeAsync,
// and each check after it waits for the render.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerKeyboard_
{
  using System.Collections.Immutable;
  using System.Globalization;
  using AngleSharp.Dom;
  using Bunit;
  using Microsoft.AspNetCore.Components;
  using Microsoft.AspNetCore.Components.Web;
  using Microsoft.AspNetCore.Components.Web.Virtualization;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Components.Pages;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.RepoExplorer.Map;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("RepoExplorer")]
  [Timeout(120_000)]
  public class Keyboard_Given_
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);
    private static string RepositoryRoot = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Keyboard_Given_>();

    public static async Task SetupOnce()
    {
      RepositoryRoot = Path.Combine(Path.GetTempPath(), "repo-explorer-keyboard-" + Guid.NewGuid().ToString("N"));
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

    public static async Task Keyboard_Should_MoveTheTabStopAndFoldWithoutSelecting()
    {
      await using BunitContext bunitContext = KeyboardHost.NewContext(RepositoryRoot, large: false);
      IRenderedComponent<RepoExplorerPage> renderedComponent = Render(bunitContext);
      NavigationManager navigationManager = bunitContext.Services.GetRequiredService<NavigationManager>();
      string startUri = navigationManager.Uri;
      const string Domain = "project:source/app-domain/app-domain.csproj";
      const string Web = "project:source/app-web/app-web.csproj";
      const string Orders = Domain + "|slice:Product:Orders";
      const string Order = "type:type-app-features-orders-order";

      renderedComponent.Find("[data-qa=repo-explorer-tree]").GetAttribute("role").ShouldBe("tree");
      TabStop(renderedComponent).ShouldBe(Domain);
      renderedComponent.FindAll("[data-row-key][tabindex='0']").Count.ShouldBe(1);
      Node(renderedComponent, Domain).GetAttribute("role").ShouldBe("treeitem");
      Node(renderedComponent, Domain).GetAttribute("aria-level").ShouldBe("1");
      Node(renderedComponent, Web).GetAttribute("aria-posinset").ShouldBe("2");
      Node(renderedComponent, Web).GetAttribute("aria-setsize").ShouldBe("2");

      await KeyAsync(renderedComponent, Domain, "ArrowDown");
      renderedComponent.WaitForAssertion(() => TabStop(renderedComponent).ShouldBe(Web), Wait);
      await KeyAsync(renderedComponent, Web, "ArrowDown");
      renderedComponent.WaitForAssertion(() => TabStop(renderedComponent).ShouldBe(Web), Wait);
      await KeyAsync(renderedComponent, Web, "ArrowUp");
      renderedComponent.WaitForAssertion(() => TabStop(renderedComponent).ShouldBe(Domain), Wait);

      await KeyAsync(renderedComponent, Domain, "ArrowRight");
      renderedComponent.WaitForAssertion(() => Project(renderedComponent, "app-domain").GetAttribute("data-open").ShouldBe("true"), Wait);
      Node(renderedComponent, Domain).GetAttribute("aria-expanded").ShouldBe("true");
      TabStop(renderedComponent).ShouldBe(Domain);
      renderedComponent.FindAll("[data-qa=repo-explorer-selection]").ShouldBeEmpty();
      navigationManager.Uri.ShouldBe(startUri, "A keyboard fold moved the URL.");

      await KeyAsync(renderedComponent, Domain, "ArrowRight");
      renderedComponent.WaitForAssertion(() => TabStop(renderedComponent).ShouldBe(Orders), Wait);
      Node(renderedComponent, Orders).GetAttribute("aria-level").ShouldBe("2");
      await KeyAsync(renderedComponent, Orders, "ArrowRight");
      renderedComponent.WaitForAssertion(() => TypeNames(renderedComponent).ShouldBe(["App.Features.Orders.Order", "App.Features.Orders.OrderLine"]), Wait);
      await KeyAsync(renderedComponent, Orders, "ArrowRight");
      renderedComponent.WaitForAssertion(() => TabStop(renderedComponent).ShouldBe(Order), Wait);
      Node(renderedComponent, Order).GetAttribute("aria-level").ShouldBe("3");
      await KeyAsync(renderedComponent, Order, "ArrowRight");
      renderedComponent.WaitForAssertion(() => TabStop(renderedComponent).ShouldBe(Order), Wait);

      await KeyAsync(renderedComponent, Order, "End");
      renderedComponent.WaitForAssertion(() => TabStop(renderedComponent).ShouldBe(Web), Wait);
      await KeyAsync(renderedComponent, Web, "Home");
      renderedComponent.WaitForAssertion(() => TabStop(renderedComponent).ShouldBe(Domain), Wait);

      await KeyAsync(renderedComponent, Order, "ArrowLeft");
      renderedComponent.WaitForAssertion(() => TabStop(renderedComponent).ShouldBe(Orders), Wait);
      await KeyAsync(renderedComponent, Orders, "ArrowLeft");
      renderedComponent.WaitForAssertion(() => renderedComponent.FindAll("[data-qa=repo-explorer-type]").ShouldBeEmpty(), Wait);
      Slice(renderedComponent, Orders).GetAttribute("data-open").ShouldBe("false");
      await KeyAsync(renderedComponent, Orders, "ArrowLeft");
      renderedComponent.WaitForAssertion(() => TabStop(renderedComponent).ShouldBe(Domain), Wait);
      Project(renderedComponent, "app-domain").GetAttribute("data-open").ShouldBe("true");
      await KeyAsync(renderedComponent, Domain, "ArrowLeft");
      renderedComponent.WaitForAssertion(() => Project(renderedComponent, "app-domain").GetAttribute("data-open").ShouldBe("false"), Wait);
      renderedComponent.FindAll("[data-qa=repo-explorer-slice]").ShouldBeEmpty();
      renderedComponent.FindAll("[data-qa=repo-explorer-selection]").ShouldBeEmpty();
      navigationManager.Uri.ShouldBe(startUri, "A keyboard move or fold moved the URL.");

      await KeyAsync(renderedComponent, Domain, "Tab");
      TabStop(renderedComponent).ShouldBe(Domain);
      Project(renderedComponent, "app-domain").GetAttribute("data-open").ShouldBe("false");
    }

    public static async Task KeyboardFold_Should_FollowTheFilterAndEscapeShouldClearIt()
    {
      await using BunitContext bunitContext = KeyboardHost.NewContext(RepositoryRoot, large: false);
      IRenderedComponent<RepoExplorerPage> renderedComponent = Render(bunitContext);
      const string Domain = "project:source/app-domain/app-domain.csproj";
      renderedComponent.Find("[data-qa=repo-explorer-filter]").GetAttribute("aria-keyshortcuts").ShouldBe("/");

      await FilterAsync(renderedComponent, "order");
      renderedComponent.WaitForAssertion(() => Project(renderedComponent, "app-domain").GetAttribute("data-open").ShouldBe("true"), Wait);

      await KeyAsync(renderedComponent, Domain, "ArrowLeft");
      renderedComponent.WaitForAssertion(() => Project(renderedComponent, "app-domain").GetAttribute("data-open").ShouldBe("false"), Wait);
      await KeyAsync(renderedComponent, Domain, "ArrowRight");
      renderedComponent.WaitForAssertion(() => Project(renderedComponent, "app-domain").GetAttribute("data-open").ShouldBe("true"), Wait);
      TypeNames(renderedComponent).ShouldBe(["App.Features.Orders.Order", "App.Features.Orders.OrderLine", "App.Features.Orders.Pages.OrdersPage"]);

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-filter]").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" }));

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-filter]").GetAttribute("value").ShouldBe(""), Wait);
      renderedComponent.FindAll("[data-qa=repo-explorer-project]").ShouldAllBe(element => element.GetAttribute("data-open") == "false");
      TabStop(renderedComponent).ShouldBe(Domain);
    }

    public static async Task Virtualization_Should_TurnOnOnlyPastTheThreshold()
    {
      await using BunitContext bunitContext = KeyboardHost.NewContext(RepositoryRoot, large: true);
      IRenderedComponent<RepoExplorerPage> renderedComponent = Render(bunitContext);
      const string Big = "project:source/app-big/app-big.csproj";
      const string BigSlice = Big + "|slice:Product:Big";

      renderedComponent.Find("[data-qa=repo-explorer-tree]").GetAttribute("data-virtualized").ShouldBe("false");
      renderedComponent.FindComponents<Virtualize<SidebarRow>>().ShouldBeEmpty();

      await ClickNodeAsync(renderedComponent, Big);
      await WaitAndClickNodeAsync(renderedComponent, BigSlice);

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-tree]").GetAttribute("data-virtualized").ShouldBe("true"), Wait);
      int rowCount = int.Parse(renderedComponent.Find("[data-qa=repo-explorer-tree]").GetAttribute("data-rows")!, CultureInfo.InvariantCulture);
      rowCount.ShouldBeGreaterThan(SidebarTree.VirtualizeThreshold);
      renderedComponent.FindComponents<Virtualize<SidebarRow>>().Count.ShouldBe(1);
      renderedComponent.FindAll("[data-qa=repo-explorer-type]").Count.ShouldBeLessThan(400);
      Project(renderedComponent, "app-big").GetAttribute("data-open").ShouldBe("true");
      Node(renderedComponent, BigSlice).GetAttribute("aria-current").ShouldBe("true");

      await FilterAsync(renderedComponent, "Type39");

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-tree]").GetAttribute("data-virtualized").ShouldBe("false"), Wait);
      renderedComponent.FindComponents<Virtualize<SidebarRow>>().ShouldBeEmpty();
      TypeNames(renderedComponent).ShouldBe([.. Enumerable.Range(390, 10).Select(number => $"App.Features.Big.Type{number:000}")]);
    }

    private static IRenderedComponent<RepoExplorerPage> Render(BunitContext bunitContext)
    {
      IRenderedComponent<RepoExplorerPage> renderedComponent = bunitContext.Render<RepoExplorerPage>();
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-tree]").ShouldNotBeNull(), Wait);
      return renderedComponent;
    }

    private static Task ClickNodeAsync(IRenderedComponent<RepoExplorerPage> renderedComponent, string nodeKey) =>
      renderedComponent.InvokeAsync(() => Node(renderedComponent, nodeKey).ClickAsync(new()));

    private static async Task WaitAndClickNodeAsync(IRenderedComponent<RepoExplorerPage> renderedComponent, string nodeKey)
    {
      renderedComponent.WaitForAssertion(() => Node(renderedComponent, nodeKey).ShouldNotBeNull(), Wait);
      await ClickNodeAsync(renderedComponent, nodeKey);
    }

    private static async Task KeyAsync(IRenderedComponent<RepoExplorerPage> renderedComponent, string nodeKey, string key)
    {
      await renderedComponent.InvokeAsync(() => renderedComponent.Find($"[data-row-key=\"{nodeKey}\"]").FocusAsync(new FocusEventArgs()));
      await renderedComponent.InvokeAsync(() => renderedComponent.Find($"[data-row-key=\"{nodeKey}\"]").KeyDownAsync(new KeyboardEventArgs { Key = key }));
    }

    private static Task FilterAsync(IRenderedComponent<RepoExplorerPage> renderedComponent, string filter) =>
      renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-filter]").InputAsync(new ChangeEventArgs { Value = filter }));

    private static string? TabStop(IRenderedComponent<RepoExplorerPage> renderedComponent) =>
      renderedComponent.Find("[data-row-key][tabindex='0']").GetAttribute("data-row-key");

    private static IElement Node(IRenderedComponent<RepoExplorerPage> renderedComponent, string nodeKey) =>
      renderedComponent.Find($"[data-qa=repo-explorer-node][data-node-key=\"{nodeKey}\"]");

    private static IElement Project(IRenderedComponent<RepoExplorerPage> renderedComponent, string projectName) =>
      renderedComponent.Find($"[data-qa=repo-explorer-project][data-project=\"{projectName}\"]");

    private static IElement Slice(IRenderedComponent<RepoExplorerPage> renderedComponent, string sliceKey) =>
      renderedComponent.Find($"[data-qa=repo-explorer-slice][data-key=\"{sliceKey}\"]");

    private static string[] TypeNames(IRenderedComponent<RepoExplorerPage> renderedComponent) =>
      [.. renderedComponent.FindAll("[data-qa=repo-explorer-type]").Select(element => element.GetAttribute("data-type") ?? "")];
  }

  file static class KeyboardHost
  {
    public static BunitContext NewContext(string repositoryRoot, bool large)
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.Services.AddSingleton<IRepositoryLoader>(new KeyboardRepositoryLoader(large));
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

  file sealed class KeyboardRepositoryLoader(bool large) : IRepositoryLoader
  {
    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      AdhocWorkspace adhocWorkspace = new();
      AddProject
      (
        adhocWorkspace, repositoryRoot, "source/app-domain", "app-domain",
        ("orders.cs", "namespace App.Features.Orders;\n\npublic class Order;\npublic record OrderLine;\n"),
        ("platform.cs", "namespace App.Features.Applications;\n\npublic class ApplicationState;\n"),
        ("substrate.cs", "namespace App.Features;\n\npublic class BaseComponent;\n"),
        ("outside.cs", "namespace App.Hosting;\n\npublic class DomainHost;\n")
      );
      AddProject
      (
        adhocWorkspace, repositoryRoot, "source/app-web", "app-web",
        ("orders-page.cs", "namespace App.Features.Orders.Pages;\n\npublic class OrdersPage;\n"),
        ("billing.cs", "namespace App.Features.Billing;\n\npublic class Invoice;\n"),
        ("program.cs", "namespace App.Web;\n\npublic class WebHost;\n")
      );
      if (large)
      {
        string types = string.Concat(Enumerable.Range(0, 400).Select(number => $"public class Type{number:000};\n"));
        AddProject(adhocWorkspace, repositoryRoot, "source/app-big", "app-big", ("big.cs", "namespace App.Features.Big;\n\n" + types));
      }

      return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "keyboard-repository.slnx"), ImmutableArray<string>.Empty, adhocWorkspace));
    }

    private static void AddProject(AdhocWorkspace adhocWorkspace, string repositoryRoot, string folder, string name, params (string FileName, string Text)[] documents)
    {
      string projectFolder = Path.Combine(repositoryRoot, folder);
      ProjectInfo projectInfo = ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, name, name, LanguageNames.CSharp, filePath: Path.Combine(projectFolder, name + ".csproj"))
        .WithDefaultNamespace("App");
      Project project = adhocWorkspace.AddProject(projectInfo);
      foreach ((string fileName, string text) in documents)
      {
        adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), fileName, filePath: Path.Combine(projectFolder, fileName), loader: TextLoader.From(TextAndVersion.Create(SourceText.From(text), VersionStamp.Default))));
      }
    }
  }
}
