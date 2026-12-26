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
// The Repo Explorer's Features by projects matrix (task 027): slice labels against projects with
// type counts, sorted by total with the Outside slices row last, the cell, column header and row
// header links, the label pane a row header opens, the matrix filter, Hide tests, and the view
// switch that keeps the tree's selection.
#endregion

#region Design
// The harness is repo-explorer-route-tree.render.cs's: RepoExplorerPage under a cascaded
// DevToolsPluginContext, with RoutedPage standing in for the shell's router (NavigateAsync sets the
// URL, then hands the page the new sub-path, as a link click or Back would). The repository is in
// memory; the map orders projects by relative path:
//   source/app-contracts  Orders 2, Admin.Roles 2
//   source/app-domain     Orders 3, Admin.Roles 1, Applications 1, Substrate 1, Outside slices 1
//   source/app-web        Outside slices 1 (namespace App.Web, outside the slice root)
//   source/empty-lib      no types (left out of the matrix)
//   tests/app-tests       Orders 1 (a test project by its path; Hide tests drops it)
// With Hide tests on, the rows are Orders 5, Admin.Roles 3, Applications 1, Substrate 1 (ties by
// label), then Outside slices 2, last although it outnumbers two rows.
// Back is the slice's sub-path handed to the page again (NavigateAsync); the real browser's Back is
// repo-explorer-matrix.browser.cs. A tree click under the matrix leaves it for the node's pane.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerMatrix_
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
  public class Matrix_Given_
  {
    private const string DomainOrdersSlice = "projects/app-domain/slices/orders";
    private static string RepositoryRoot = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Matrix_Given_>();

    public static async Task SetupOnce()
    {
      RepositoryRoot = Path.Combine(Path.GetTempPath(), "repo-explorer-matrix-" + Guid.NewGuid().ToString("N"));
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

    public static async Task ReloadingRepository_Should_NeverReplaceTypeOrMatrixWithOverview()
    {
      await using BunitContext bunitContext = MatrixHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "types/app-features-orders-orderhandler");
      RepositoryExplorer repositoryExplorer = bunitContext.Services.GetRequiredService<RepositoryExplorer>();
      routedPage.WaitForPane("type");
      await routedPage.ReloadKeepingAsync(repositoryExplorer, "[data-pane=type]");
      await routedPage.NavigateAsync("matrix");
      await routedPage.ReloadKeepingAsync(repositoryExplorer, "[data-qa=repo-explorer-matrix]");
    }

    public static async Task Matrix_Should_CountTypesPerLabelAndProjectWithTheOutsideRowLast()
    {
      await using BunitContext bunitContext = MatrixHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "matrix");
      routedPage.WaitForMatrix();

      routedPage.Projects().ShouldBe(["app-contracts", "app-domain", "App.Web"]);
      routedPage.Rows().ShouldBe(["Orders=5", "Admin.Roles=3", "Applications=1", "Substrate=1", "Outside slices=2"]);
      routedPage.Cells("Orders").ShouldBe(["app-contracts=2", "app-domain=3", "App.Web=0"]);
      routedPage.Cells("Admin.Roles").ShouldBe(["app-contracts=2", "app-domain=1", "App.Web=0"]);
      routedPage.Cells("Outside slices").ShouldBe(["app-contracts=0", "app-domain=1", "App.Web=1"]);
      routedPage.Find("[data-qa=repo-explorer-matrix-row][data-label=\"Outside slices\"]").GetAttribute("data-outside").ShouldBe("true");
      routedPage.Find("[data-qa=repo-explorer-matrix-row][data-label=Orders]").GetAttribute("data-outside").ShouldBe("false");
      routedPage.Find("[data-qa=repo-explorer-matrix-row][data-label=Orders] [data-qa=repo-explorer-matrix-total]").TextContent.ShouldBe("5");

      IElement emptyCellElement = routedPage.Find("[data-qa=repo-explorer-matrix-row][data-label=Orders] [data-qa=repo-explorer-matrix-cell][data-project=\"App.Web\"]");
      emptyCellElement.TextContent.Trim().ShouldBeEmpty();
      emptyCellElement.QuerySelector("a").ShouldBeNull();

      IElement matrixCountsElement = routedPage.Find("[data-qa=repo-explorer-matrix-counts]");
      matrixCountsElement.GetAttribute("data-labels").ShouldBe("5");
      matrixCountsElement.GetAttribute("data-projects").ShouldBe("3");
      routedPage.Find("[data-qa=repo-explorer-matrix-hidden-tests]").GetAttribute("data-count").ShouldBe("1");
      routedPage.Find("[data-qa=repo-explorer-matrix-empty-projects]").GetAttribute("data-count").ShouldBe("1");
      routedPage.FindAll("[data-qa=repo-explorer-pane]").ShouldBeEmpty();
    }

    public static async Task Matrix_Should_LinkCellsToSlicesHeadersToProjectsAndRowsToTheLabel()
    {
      await using BunitContext bunitContext = MatrixHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "matrix");
      routedPage.WaitForMatrix();

      routedPage.Find("[data-qa=repo-explorer-matrix-row][data-label=Orders] [data-qa=repo-explorer-matrix-cell][data-project=app-contracts] a")
        .GetAttribute("href").ShouldBe("/repo-explorer/projects/app-contracts/slices/orders");
      routedPage.Find("[data-qa=repo-explorer-matrix-row][data-label=\"Outside slices\"] [data-qa=repo-explorer-matrix-cell][data-project=\"App.Web\"] a")
        .GetAttribute("href").ShouldBe("/repo-explorer/projects/app-web/slices/outside-slices");
      routedPage.Find("[data-qa=repo-explorer-matrix-project][data-project=app-domain] a").GetAttribute("href").ShouldBe("/repo-explorer/projects/app-domain");
      routedPage.Find("[data-qa=repo-explorer-matrix-row][data-label=\"Admin.Roles\"] [data-qa=repo-explorer-matrix-label]").GetAttribute("href").ShouldBe("/repo-explorer/labels/admin-roles");

      await routedPage.NavigateAsync("labels/admin-roles");

      routedPage.WaitForPane("label");
      routedPage.Find("[data-qa=repo-explorer-pane-title]").TextContent.ShouldBe("Admin.Roles");
      routedPage.Find("[data-qa=repo-explorer-label-type-count]").TextContent.ShouldBe("3");
      routedPage.FindAll("[data-qa=repo-explorer-label-slice]")
        .Select(element => $"{element.GetAttribute("data-project")}={element.GetAttribute("data-count")}")
        .ShouldBe(["app-contracts=2", "app-domain=1"]);
      routedPage.FindAll("[data-qa=repo-explorer-label-slice-link]").Select(element => element.GetAttribute("href"))
        .ShouldBe(["/repo-explorer/projects/app-contracts/slices/admin-roles", "/repo-explorer/projects/app-domain/slices/admin-roles"]);
      routedPage.Crumbs().ShouldBe
      ([
        "repository=matrix-repository=/repo-explorer",
        "matrix=Features × projects=/repo-explorer/matrix",
        "label=Admin.Roles=/repo-explorer/labels/admin-roles",
      ]);
      routedPage.FindAll("[data-qa=repo-explorer-node][aria-current=true]").ShouldBeEmpty();

      await routedPage.NavigateAsync("projects/app-contracts/slices/orders");

      routedPage.WaitForPane("slice");
      routedPage.Find("[data-qa=repo-explorer-slice-project]").TextContent.ShouldBe("app-contracts");
      routedPage.Find("[data-qa=repo-explorer-slice-type-count]").TextContent.ShouldBe("2");

      await routedPage.NavigateAsync("labels/no-such-label");

      routedPage.WaitForPane("unknown");
      routedPage.Find("[data-qa=repo-explorer-unknown-message]").TextContent.ShouldBe("No slice label “no-such-label” in this repository.");
    }

    public static async Task Filter_Should_NarrowRowsAndHideTests_Should_DropTestProjects()
    {
      await using BunitContext bunitContext = MatrixHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "matrix");
      routedPage.WaitForMatrix();

      await routedPage.MatrixFilterAsync("ROLE");

      routedPage.WaitForAssertion(() => routedPage.Rows().ShouldBe(["Admin.Roles=3"]));
      routedPage.Find("[data-qa=repo-explorer-matrix-counts]").TextContent.Trim().ShouldStartWith("1 of 5 labels");
      routedPage.Projects().ShouldBe(["app-contracts", "app-domain", "App.Web"]);

      await routedPage.MatrixFilterAsync("o");

      routedPage.WaitForAssertion(() => routedPage.Rows().ShouldBe(["Orders=5", "Admin.Roles=3", "Applications=1", "Outside slices=2"]));

      await routedPage.MatrixFilterAsync("nothing matches this");

      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=repo-explorer-matrix-no-matches]").TextContent.ShouldBe("No slice label matches the filter."));

      await routedPage.ClickAsync("[data-qa=repo-explorer-matrix-filter-clear]");
      await routedPage.ChangeAsync("[data-qa=repo-explorer-hide-tests]");

      routedPage.WaitForAssertion(() => routedPage.Projects().ShouldBe(["app-contracts", "app-domain", "App.Web", "app-tests"]));
      routedPage.Find("[data-qa=repo-explorer-matrix-project][data-project=app-tests]").GetAttribute("data-test").ShouldBe("true");
      routedPage.Rows().ShouldBe(["Orders=6", "Admin.Roles=3", "Applications=1", "Substrate=1", "Outside slices=2"]);
      routedPage.Cells("Orders").ShouldBe(["app-contracts=2", "app-domain=3", "App.Web=0", "app-tests=1"]);
      routedPage.FindAll("[data-qa=repo-explorer-matrix-hidden-tests]").ShouldBeEmpty();
    }

    public static async Task ViewSwitch_Should_KeepTheTreeSelectionAndLinkBackToIt()
    {
      await using BunitContext bunitContext = MatrixHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, DomainOrdersSlice);
      routedPage.WaitForPane("slice");
      string sliceKey = routedPage.Find("[data-qa=repo-explorer-pane]").GetAttribute("data-node-key") ?? "";
      sliceKey.ShouldNotBeEmpty();
      routedPage.Find("[data-qa=repo-explorer-view-detail]").GetAttribute("aria-current").ShouldBe("page");
      routedPage.Find("[data-qa=repo-explorer-view-matrix]").GetAttribute("href").ShouldBe("/repo-explorer/matrix");
      routedPage.Find("[data-qa=repo-explorer-view-matrix]").HasAttribute("aria-current").ShouldBeFalse();

      await routedPage.NavigateAsync("matrix");

      routedPage.WaitForMatrix();
      routedPage.SelectedNodeKeys().ShouldBe([sliceKey]);
      routedPage.Find("[data-qa=repo-explorer-view-matrix]").GetAttribute("aria-current").ShouldBe("page");
      routedPage.Find("[data-qa=repo-explorer-view-detail]").GetAttribute("href").ShouldBe("/repo-explorer/" + DomainOrdersSlice);
      routedPage.Find("[data-qa=repo-explorer-view-detail]").HasAttribute("aria-current").ShouldBeFalse();

      await routedPage.NavigateAsync(DomainOrdersSlice);

      routedPage.WaitForPane("slice");
      routedPage.Find("[data-qa=repo-explorer-pane]").GetAttribute("data-node-key").ShouldBe(sliceKey);
      routedPage.SelectedNodeKeys().ShouldBe([sliceKey]);
      routedPage.FindAll("[data-qa=repo-explorer-matrix-view]").ShouldBeEmpty();

      await routedPage.NavigateAsync("matrix");
      routedPage.WaitForMatrix();
      int historyCount = routedPage.HistoryCount;

      await routedPage.ClickAsync("[data-qa=repo-explorer-node][data-node-key=\"" + sliceKey + "\"]");

      routedPage.WaitForAssertion(() => routedPage.Url.ShouldBe("/repo-explorer/" + DomainOrdersSlice));
      routedPage.HistoryCount.ShouldBe(historyCount + 1);
      await routedPage.FollowAsync();
      routedPage.WaitForPane("slice");
    }

    public static async Task MatrixFromTheOverview_Should_LinkDetailBackToTheOverview()
    {
      await using BunitContext bunitContext = MatrixHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "");
      routedPage.WaitForPane("overview");

      await routedPage.NavigateAsync("matrix");

      routedPage.WaitForMatrix();
      routedPage.SelectedNodeKeys().ShouldBeEmpty();
      routedPage.Find("[data-qa=repo-explorer-view-detail]").GetAttribute("href").ShouldBe("/repo-explorer");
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

    public void WaitForAssertion(Action assertion) => RenderedComponent.WaitForAssertion(assertion, Wait);

    public void WaitForPane(string pane) =>
      WaitForAssertion(() => Find("[data-qa=repo-explorer-pane]").GetAttribute("data-pane").ShouldBe(pane, Find("[data-qa=repo-explorer-detail]").TextContent));

    public void WaitForMatrix() =>
      WaitForAssertion(() => FindAll("[data-qa=repo-explorer-matrix]").ShouldHaveSingleItem(Find("[data-qa=repo-explorer-detail]").TextContent));

    public string[] Projects() => [.. FindAll("[data-qa=repo-explorer-matrix-project]").Select(element => element.GetAttribute("data-project") ?? "")];

    public string[] Rows() =>
      [.. FindAll("[data-qa=repo-explorer-matrix-row]").Select(element => $"{element.GetAttribute("data-label")}={element.GetAttribute("data-total")}")];

    public string[] Cells(string label) =>
    [
      .. FindAll($"[data-qa=repo-explorer-matrix-row][data-label=\"{label}\"] [data-qa=repo-explorer-matrix-cell]")
        .Select(element => $"{element.GetAttribute("data-project")}={element.GetAttribute("data-count")}"),
    ];

    public string[] SelectedNodeKeys() => [.. FindAll("[data-qa=repo-explorer-node][aria-current=true]").Select(element => element.GetAttribute("data-node-key") ?? "")];

    public async Task ReloadKeepingAsync(RepositoryExplorer repositoryExplorer, string selector)
    {
      WaitForAssertion(() => Find(selector).ShouldNotBeNull());
      List<bool> visible = [];
      void RecordPane(object? sender, EventArgs eventArgs)
      {
        if (FindAll("[data-qa=repo-explorer-detail]").Count > 0)
        {
          visible.Add(FindAll(selector).Count == 1);
        }
      }

      RenderedComponent.OnMarkupUpdated += RecordPane;
      try
      {
        await RenderedComponent.InvokeAsync(() => repositoryExplorer.ReloadAsync());
        visible.ShouldNotBeEmpty();
        await ClickAsync("[data-qa=repo-explorer-reload]");
      }
      finally
      {
        RenderedComponent.OnMarkupUpdated -= RecordPane;
      }

      visible.ShouldNotBeEmpty();
      visible.ShouldAllBe(shown => shown);
    }

    public Task ClickAsync(string selector) => RenderedComponent.InvokeAsync(() => Find(selector).ClickAsync(new()));

    public Task ChangeAsync(string selector) => RenderedComponent.InvokeAsync(() => Find(selector).ChangeAsync(new ChangeEventArgs()));

    public Task MatrixFilterAsync(string filter) =>
      RenderedComponent.InvokeAsync(() => Find("[data-qa=repo-explorer-matrix-filter]").InputAsync(new ChangeEventArgs { Value = filter }));

    public string[] Crumbs() =>
      [.. FindAll("[data-qa=repo-explorer-crumb]").Select(element => $"{element.GetAttribute("data-crumb")}={element.TextContent}={element.GetAttribute("href")}")];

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

  file static class MatrixHost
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
    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      AdhocWorkspace adhocWorkspace = new();
      AddProject
      (
        adhocWorkspace, repositoryRoot, "source/app-contracts", "app-contracts",
        ("orders.cs", "namespace App.Features.Orders;\n\npublic class GetOrder;\n\npublic class CreateOrder;\n"),
        ("roles.cs", "namespace App.Features.Admin.Roles.Pages;\n\npublic class ListRoles;\n\npublic class CreateRole;\n")
      );
      AddProject
      (
        adhocWorkspace, repositoryRoot, "source/app-domain", "app-domain",
        ("orders.cs", "namespace App.Features.Orders;\n\npublic class Order;\n\npublic class OrderLine;\n\npublic class OrderHandler;\n"),
        ("roles.cs", "namespace App.Features.Admin.Roles.Application;\n\npublic class RoleHandler;\n"),
        ("platform.cs", "namespace App.Features.Applications;\n\npublic class ApplicationState;\n"),
        ("substrate.cs", "namespace App.Features;\n\npublic class BaseComponent;\n"),
        ("foundation.cs", "namespace App.Foundation;\n\npublic class Clock;\n")
      );
      AddProject(adhocWorkspace, repositoryRoot, "source/app-web", "App.Web", ("program.cs", "namespace App.Web;\n\npublic class WebHost;\n"));
      AddProject(adhocWorkspace, repositoryRoot, "source/empty-lib", "empty-lib");
      AddProject(adhocWorkspace, repositoryRoot, "tests/app-tests", "app-tests", ("tests.cs", "namespace App.Features.Orders;\n\npublic class OrderTests;\n"));
      return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "matrix-repository.slnx"), ImmutableArray<string>.Empty, adhocWorkspace));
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
