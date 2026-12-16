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
// The Repo Explorer sidebar tree (task 019): projects, slices and types with counts, the collapsed
// start, opening and closing a node, the case-insensitive filter and its counts, the Hide tests toggle
// and its count under the D4 rule, the selection summary and its pane (task 020), and the Change
// repository popover.
#endregion

#region Design
// Renders RepoExplorerPage with bUnit the way diagrams-sidebar.render.cs renders the Diagrams page:
// the services AddTimeWarpDevTools registers (minus the server Razor component services), the
// generated mediator, an interactive renderer and loose JS interop. The repository is in memory: an
// AdhocWorkspace with five projects whose sources are strings, so no restore and no design-time
// build. Two projects carry a metadata reference at a NuGet packages-folder path of TimeWarp.Jaribu
// (a copy of the runtime's core library, so the file exists), which is what the D4 reference half
// reads. The five projects cover each case of the rule:
//   source/app-domain   no test reference, not under tests/   -> not a test project
//   source/app-web      no test reference, not under tests/   -> not a test project
//   source/app-specs    Jaribu, not under tests/              -> test project (reference half only)
//   tests/app-tests     Jaribu, under tests/                  -> test project (both halves)
//   tests/legacy-checks no test reference, under tests/       -> test project (path half only)
// RepositoryMap orders projects by relative path, so the page lists app-domain, app-specs, app-web,
// app-tests, legacy-checks. Each event is found and fired inside InvokeAsync, and each check after it
// waits for the render.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerTree_
{
  using System.Collections.Immutable;
  using AngleSharp.Dom;
  using Bunit;
  using Microsoft.AspNetCore.Components;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Components.Pages;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("RepoExplorer")]
  [Timeout(120_000)]
  public class Tree_Given_
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);
    private static string RepositoryRoot = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Tree_Given_>();

    public static async Task SetupOnce()
    {
      RepositoryRoot = Path.Combine(Path.GetTempPath(), "repo-explorer-tree-" + Guid.NewGuid().ToString("N"));
      string jaribu = Path.Combine(RepositoryRoot, "packages", "timewarp.jaribu", "1.0.0", "lib", "net10.0", "TimeWarp.Jaribu.dll");
      Directory.CreateDirectory(Path.GetDirectoryName(jaribu)!);
      File.Copy(typeof(object).Assembly.Location, jaribu);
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

    public static async Task Tree_Should_OpenCollapsedWithCountsAndHideTestProjects()
    {
      await using BunitContext bunitContext = TreeHost.NewContext(RepositoryRoot);
      IRenderedComponent<RepoExplorerPage> renderedComponent = Render(bunitContext);

      ProjectNames(renderedComponent).ShouldBe(["app-domain", "app-web"]);
      renderedComponent.Find("[data-qa=repo-explorer-project-count]").GetAttribute("data-shown").ShouldBe("2");
      renderedComponent.Find("[data-qa=repo-explorer-project-count]").GetAttribute("data-total").ShouldBe("5");
      renderedComponent.Find("[data-qa=repo-explorer-project-count]").TextContent.Trim().ShouldBe("2 of 5");
      renderedComponent.Find("[data-qa=repo-explorer-hide-tests]").HasAttribute("checked").ShouldBeTrue();
      renderedComponent.Find("[data-qa=repo-explorer-hidden-tests]").GetAttribute("data-count").ShouldBe("3");
      renderedComponent.Find("[data-qa=repo-explorer-hidden-tests]").TextContent.ShouldBe("(3 projects hidden)");
      ProjectTypeCounts(renderedComponent).ShouldBe(["app-domain=5", "app-web=3"]);
      renderedComponent.FindAll("[data-qa=repo-explorer-project]").ShouldAllBe(element => element.GetAttribute("data-open") == "false");
      renderedComponent.FindAll("[data-qa=repo-explorer-slice]").ShouldBeEmpty();
      renderedComponent.FindAll("[data-qa=repo-explorer-type]").ShouldBeEmpty();

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-hide-tests]").ChangeAsync(new ChangeEventArgs { Value = false }));

      renderedComponent.WaitForAssertion(() => ProjectNames(renderedComponent).ShouldBe(["app-domain", "app-specs", "app-web", "app-tests", "legacy-checks"]), Wait);
      renderedComponent.FindAll("[data-qa=repo-explorer-hidden-tests]").ShouldBeEmpty();
      renderedComponent.Find("[data-qa=repo-explorer-project-count]").TextContent.Trim().ShouldBe("5");
      TestFlags(renderedComponent).ShouldBe(["app-domain=false", "app-specs=true", "app-web=false", "app-tests=true", "legacy-checks=true"]);
    }

    public static async Task ProjectAndSlice_Should_OpenAndCloseFromTheirRow()
    {
      await using BunitContext bunitContext = TreeHost.NewContext(RepositoryRoot);
      IRenderedComponent<RepoExplorerPage> renderedComponent = Render(bunitContext);

      await ClickNodeAsync(renderedComponent, "project:source/app-domain/app-domain.csproj");

      renderedComponent.WaitForAssertion(() => Project(renderedComponent, "app-domain").GetAttribute("data-open").ShouldBe("true"), Wait);
      Project(renderedComponent, "app-web").GetAttribute("data-open").ShouldBe("false");
      Node(renderedComponent, "project:source/app-domain/app-domain.csproj").GetAttribute("aria-expanded").ShouldBe("true");
      SliceCounts(renderedComponent).ShouldBe(["Orders/Product=2", "Applications/Platform=1", "Substrate/Substrate=1", "Outside slices/Outside=1"]);
      renderedComponent.FindAll("[data-qa=repo-explorer-type]").ShouldBeEmpty();
      Selection(renderedComponent).ShouldBe("app-domain|project|source/app-domain/app-domain.csproj");

      await ClickNodeAsync(renderedComponent, "project:source/app-domain/app-domain.csproj|slice:Product:Orders");

      renderedComponent.WaitForAssertion(() => TypeNames(renderedComponent).ShouldBe(["App.Features.Orders.Order", "App.Features.Orders.OrderLine"]), Wait);
      Selection(renderedComponent).ShouldBe("Orders|slice, product|source/app-domain/app-domain.csproj");

      await ClickNodeAsync(renderedComponent, "project:source/app-domain/app-domain.csproj");

      renderedComponent.WaitForAssertion(() => Project(renderedComponent, "app-domain").GetAttribute("data-open").ShouldBe("false"), Wait);
      renderedComponent.FindAll("[data-qa=repo-explorer-slice]").ShouldBeEmpty();

      await ClickNodeAsync(renderedComponent, "project:source/app-domain/app-domain.csproj");

      renderedComponent.WaitForAssertion(() => TypeNames(renderedComponent).ShouldBe(["App.Features.Orders.Order", "App.Features.Orders.OrderLine"]), Wait);
    }

    public static async Task TypeRow_Should_ShowItsSummaryAndItsPaneInPlaceOfTheOverview()
    {
      await using BunitContext bunitContext = TreeHost.NewContext(RepositoryRoot);
      IRenderedComponent<RepoExplorerPage> renderedComponent = Render(bunitContext);
      renderedComponent.FindAll("[data-qa=repo-explorer-selection]").ShouldBeEmpty();
      renderedComponent.Find("[data-qa=repo-explorer-overview]").ShouldNotBeNull();

      await ClickNodeAsync(renderedComponent, "project:source/app-domain/app-domain.csproj");
      await WaitAndClickNodeAsync(renderedComponent, "project:source/app-domain/app-domain.csproj|slice:Product:Orders");
      await WaitAndClickNodeAsync(renderedComponent, "type:type-app-features-orders-orderline");

      renderedComponent.WaitForAssertion(() => Selection(renderedComponent).ShouldBe("OrderLine|record|source/app-domain/orders.cs:4"), Wait);
      Node(renderedComponent, "type:type-app-features-orders-orderline").GetAttribute("aria-current").ShouldBe("true");
      Node(renderedComponent, "type:type-app-features-orders-orderline").ClassList.ShouldContain("selected");
      Node(renderedComponent, "type:type-app-features-orders-order").GetAttribute("aria-current").ShouldBe("false");
      renderedComponent.Find("[data-qa=repo-explorer-selection]").GetAttribute("title").ShouldBe("App.Features.Orders.OrderLine");
      renderedComponent.Find("[data-qa=repo-explorer-type-pane]").GetAttribute("data-type").ShouldBe("App.Features.Orders.OrderLine");
      renderedComponent.FindAll("[data-qa=repo-explorer-overview]").ShouldBeEmpty();
    }

    public static async Task Filter_Should_MatchNamesIgnoringCaseAndRestoreTheTreeWhenCleared()
    {
      await using BunitContext bunitContext = TreeHost.NewContext(RepositoryRoot);
      IRenderedComponent<RepoExplorerPage> renderedComponent = Render(bunitContext);
      await ClickNodeAsync(renderedComponent, "project:source/app-web/app-web.csproj");
      renderedComponent.WaitForAssertion(() => Project(renderedComponent, "app-web").GetAttribute("data-open").ShouldBe("true"), Wait);

      await FilterAsync(renderedComponent, "ORDER");

      renderedComponent.WaitForAssertion(() => ProjectNames(renderedComponent).ShouldBe(["app-domain", "app-web"]), Wait);
      ProjectTypeCounts(renderedComponent).ShouldBe(["app-domain=2", "app-web=1"]);
      renderedComponent.FindAll("[data-qa=repo-explorer-project]").ShouldAllBe(element => element.GetAttribute("data-open") == "true");
      SliceCounts(renderedComponent).ShouldBe(["Orders/Product=2", "Orders/Product=1"]);
      TypeNames(renderedComponent).ShouldBe(["App.Features.Orders.Order", "App.Features.Orders.OrderLine", "App.Features.Orders.Pages.OrdersPage"]);
      renderedComponent.Find("[data-qa=repo-explorer-hidden-tests]").GetAttribute("data-count").ShouldBe("1");
      renderedComponent.Find("[data-qa=repo-explorer-project-count]").TextContent.Trim().ShouldBe("2 of 5");

      await FilterAsync(renderedComponent, "billing");

      renderedComponent.WaitForAssertion(() => ProjectNames(renderedComponent).ShouldBe(["app-web"]), Wait);
      SliceCounts(renderedComponent).ShouldBe(["Billing/Product=1"]);
      renderedComponent.Find("[data-qa=repo-explorer-slice][data-slice=Billing]").GetAttribute("data-open").ShouldBe("false");
      renderedComponent.Find("[data-qa=repo-explorer-hidden-tests]").GetAttribute("data-count").ShouldBe("0");

      await FilterAsync(renderedComponent, "app-DOMAIN");

      renderedComponent.WaitForAssertion(() => ProjectNames(renderedComponent).ShouldBe(["app-domain"]), Wait);
      ProjectTypeCounts(renderedComponent).ShouldBe(["app-domain=5"]);
      Project(renderedComponent, "app-domain").GetAttribute("data-open").ShouldBe("false");

      await FilterAsync(renderedComponent, "no-such-name");

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-no-matches]").ShouldNotBeNull(), Wait);
      renderedComponent.FindAll("[data-qa=repo-explorer-project]").ShouldBeEmpty();
      renderedComponent.Find("[data-qa=repo-explorer-project-count]").TextContent.Trim().ShouldBe("0 of 5");

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-filter-clear]").ClickAsync(new()));

      renderedComponent.WaitForAssertion(() => ProjectNames(renderedComponent).ShouldBe(["app-domain", "app-web"]), Wait);
      renderedComponent.Find("[data-qa=repo-explorer-filter]").GetAttribute("value").ShouldBe("");
      renderedComponent.FindAll("[data-qa=repo-explorer-filter-clear]").ShouldBeEmpty();
      Project(renderedComponent, "app-domain").GetAttribute("data-open").ShouldBe("false");
      Project(renderedComponent, "app-web").GetAttribute("data-open").ShouldBe("true");
      ProjectTypeCounts(renderedComponent).ShouldBe(["app-domain=5", "app-web=3"]);
    }

    public static async Task FilteredNode_Should_CloseFromItsRowWithoutChangingTheUnfilteredTree()
    {
      await using BunitContext bunitContext = TreeHost.NewContext(RepositoryRoot);
      IRenderedComponent<RepoExplorerPage> renderedComponent = Render(bunitContext);

      await FilterAsync(renderedComponent, "order");
      renderedComponent.WaitForAssertion(() => Project(renderedComponent, "app-domain").GetAttribute("data-open").ShouldBe("true"), Wait);

      await ClickNodeAsync(renderedComponent, "project:source/app-domain/app-domain.csproj");

      renderedComponent.WaitForAssertion(() => Project(renderedComponent, "app-domain").GetAttribute("data-open").ShouldBe("false"), Wait);
      Project(renderedComponent, "app-web").GetAttribute("data-open").ShouldBe("true");

      await FilterAsync(renderedComponent, "");

      renderedComponent.WaitForAssertion(() => renderedComponent.FindAll("[data-qa=repo-explorer-project]").Count.ShouldBe(2), Wait);
      renderedComponent.FindAll("[data-qa=repo-explorer-project]").ShouldAllBe(element => element.GetAttribute("data-open") == "false");
    }

    public static async Task Overview_Should_ReadCompleteWithNoRoutes()
    {
      await using BunitContext bunitContext = TreeHost.NewContext(RepositoryRoot);
      IRenderedComponent<RepoExplorerPage> renderedComponent = Render(bunitContext);

      renderedComponent.Find("[data-qa=repo-explorer-overview-projects]").TextContent.ShouldBe("5");
      renderedComponent.Find("[data-qa=repo-explorer-overview-types]").TextContent.ShouldBe("12");
      renderedComponent.Find("[data-qa=repo-explorer-overview-routes]").TextContent.ShouldBe("0 (no [ApiRoute] routes in this repository)");
      renderedComponent.Find("[data-qa=repo-explorer-source]").TextContent.ShouldBe("tree-repository.slnx");
      renderedComponent.Find("[data-qa=repo-explorer-diagnostics] summary").TextContent.ShouldBe("0 workspace diagnostics");
      renderedComponent.FindAll("[data-qa=repo-explorer-routes-root]").ShouldBeEmpty();
      renderedComponent.FindAll("[data-qa=repo-explorer-route-tree]").ShouldBeEmpty();
      renderedComponent.FindAll("[data-qa=repo-explorer-overview-areas]").ShouldBeEmpty();
      renderedComponent.Find("[data-qa=repo-explorer-tree-root]").TextContent.ShouldContain("Projects");
      renderedComponent.FindAll("[data-qa=repo-explorer-project-row]").Select(element => element.GetAttribute("data-project")).ShouldBe(["app-domain", "app-specs", "app-web", "app-tests", "legacy-checks"]);
      renderedComponent.FindAll("[data-qa=repo-explorer-project-row]")
        .Select(element => $"{element.GetAttribute("data-project")}:{element.GetAttribute("data-test-reference")}/{element.GetAttribute("data-test-path")}")
        .ShouldBe(["app-domain:false/false", "app-specs:true/false", "app-web:false/false", "app-tests:true/true", "legacy-checks:false/true"]);
      renderedComponent.Find("[data-qa=repo-explorer-project-row][data-project=app-specs]").GetAttribute("data-test-frameworks").ShouldBe("TimeWarp.Jaribu");
      renderedComponent.Find("[data-qa=repo-explorer-summary]").TextContent.ShouldContain("5 projects · 12 types · 0 routes · loaded in");
    }

    public static async Task ChangeRepository_Should_OpenAndCloseThePopover()
    {
      await using BunitContext bunitContext = TreeHost.NewContext(RepositoryRoot);
      IRenderedComponent<RepoExplorerPage> renderedComponent = Render(bunitContext);
      renderedComponent.FindAll("[data-qa=repo-explorer-chooser]").ShouldBeEmpty();
      renderedComponent.Find("[data-qa=repo-explorer-change]").GetAttribute("aria-expanded").ShouldBe("false");

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-change]").ClickAsync(new()));

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-chooser]").ShouldNotBeNull(), Wait);
      renderedComponent.Find("[data-qa=repo-explorer-chooser-panel]").ClassList.ShouldContain("popover");
      renderedComponent.Find("[data-qa=repo-explorer-change]").GetAttribute("aria-expanded").ShouldBe("true");
      renderedComponent.Find("[data-qa=repo-explorer-path]").GetAttribute("value").ShouldBe(RepositoryRoot);

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-chooser-panel]").KeyDownAsync(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Escape" }));

      renderedComponent.WaitForAssertion(() => renderedComponent.FindAll("[data-qa=repo-explorer-chooser]").ShouldBeEmpty(), Wait);

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-change]").ClickAsync(new()));
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-chooser-close]").ShouldNotBeNull(), Wait);
      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-chooser-close]").ClickAsync(new()));

      renderedComponent.WaitForAssertion(() => renderedComponent.FindAll("[data-qa=repo-explorer-chooser]").ShouldBeEmpty(), Wait);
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

    private static Task FilterAsync(IRenderedComponent<RepoExplorerPage> renderedComponent, string filter) =>
      renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-filter]").InputAsync(new ChangeEventArgs { Value = filter }));

    private static IElement Node(IRenderedComponent<RepoExplorerPage> renderedComponent, string nodeKey) =>
      renderedComponent.Find($"[data-qa=repo-explorer-node][data-node-key=\"{nodeKey}\"]");

    private static IElement Project(IRenderedComponent<RepoExplorerPage> renderedComponent, string projectName) =>
      renderedComponent.Find($"[data-qa=repo-explorer-project][data-project=\"{projectName}\"]");

    private static string Selection(IRenderedComponent<RepoExplorerPage> renderedComponent)
    {
      IElement selectionElement = renderedComponent.Find("[data-qa=repo-explorer-selection]");
      string Part(string qa) => selectionElement.QuerySelector($"[data-qa={qa}]")?.TextContent ?? "";
      return $"{Part("repo-explorer-selection-name")}|{Part("repo-explorer-selection-kind")}|{Part("repo-explorer-selection-location")}";
    }

    private static string[] ProjectNames(IRenderedComponent<RepoExplorerPage> renderedComponent) =>
      [.. renderedComponent.FindAll("[data-qa=repo-explorer-project]").Select(element => element.GetAttribute("data-project") ?? "")];

    private static string[] TestFlags(IRenderedComponent<RepoExplorerPage> renderedComponent) =>
      [.. renderedComponent.FindAll("[data-qa=repo-explorer-project]").Select(element => $"{element.GetAttribute("data-project")}={element.GetAttribute("data-test")}")];

    private static string[] ProjectTypeCounts(IRenderedComponent<RepoExplorerPage> renderedComponent) =>
      [.. renderedComponent.FindAll("[data-qa=repo-explorer-project]").Select(element => $"{element.GetAttribute("data-project")}={element.QuerySelector("[data-qa=repo-explorer-project-types]")?.GetAttribute("data-count")}")];

    private static string[] SliceCounts(IRenderedComponent<RepoExplorerPage> renderedComponent) =>
      [.. renderedComponent.FindAll("[data-qa=repo-explorer-slice]").Select(element => $"{element.GetAttribute("data-slice")}/{element.GetAttribute("data-tier")}={element.QuerySelector("[data-qa=repo-explorer-slice-types]")?.GetAttribute("data-count")}")];

    private static string[] TypeNames(IRenderedComponent<RepoExplorerPage> renderedComponent) =>
      [.. renderedComponent.FindAll("[data-qa=repo-explorer-type]").Select(element => element.GetAttribute("data-type") ?? "")];
  }

  file static class TreeHost
  {
    public static BunitContext NewContext(string repositoryRoot)
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.Services.AddSingleton<IRepositoryLoader, InMemoryRepositoryLoader>();
      hostApplicationBuilder.AddTimeWarpDevTools(devtools => devtools.AddRepoExplorer(repositoryRoot));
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
      string jaribu = Path.Combine(repositoryRoot, "packages", "timewarp.jaribu", "1.0.0", "lib", "net10.0", "TimeWarp.Jaribu.dll");
      AdhocWorkspace adhocWorkspace = new();
      AddProject
      (
        adhocWorkspace, repositoryRoot, "source/app-domain", "app-domain", null,
        ("orders.cs", "namespace App.Features.Orders;\n\npublic class Order;\npublic record OrderLine;\n"),
        ("platform.cs", "namespace App.Features.Applications;\n\npublic class ApplicationState;\n"),
        ("substrate.cs", "namespace App.Features;\n\npublic class BaseComponent;\n"),
        ("outside.cs", "namespace App.Hosting;\n\npublic class DomainHost;\n")
      );
      AddProject
      (
        adhocWorkspace, repositoryRoot, "source/app-web", "app-web", null,
        ("orders-page.cs", "namespace App.Features.Orders.Pages;\n\npublic class OrdersPage;\n"),
        ("billing.cs", "namespace App.Features.Billing;\n\npublic class Invoice;\n"),
        ("program.cs", "namespace App.Web;\n\npublic class WebHost;\n")
      );
      AddProject(adhocWorkspace, repositoryRoot, "source/app-specs", "app-specs", jaribu, ("specs.cs", "namespace App.Specs;\n\npublic class DomainSpecs;\n"));
      AddProject(adhocWorkspace, repositoryRoot, "tests/app-tests", "app-tests", jaribu, ("tests.cs", "namespace App.Tests;\n\npublic class OrderTests;\npublic class InvoiceTests;\n"));
      AddProject(adhocWorkspace, repositoryRoot, "tests/legacy-checks", "legacy-checks", null, ("checks.cs", "namespace App.Checks;\n\npublic class LegacyCheck;\n"));
      return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "tree-repository.slnx"), ImmutableArray<string>.Empty, adhocWorkspace));
    }

    private static void AddProject(AdhocWorkspace adhocWorkspace, string repositoryRoot, string folder, string name, string? referencePath, params (string FileName, string Text)[] documents)
    {
      string projectFolder = Path.Combine(repositoryRoot, folder);
      ProjectInfo projectInfo = ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, name, name, LanguageNames.CSharp, filePath: Path.Combine(projectFolder, name + ".csproj"))
        .WithDefaultNamespace("App")
        .WithMetadataReferences(referencePath is null ? [] : [MetadataReference.CreateFromFile(referencePath)]);
      Project project = adhocWorkspace.AddProject(projectInfo);
      foreach ((string fileName, string text) in documents)
      {
        adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), fileName, filePath: Path.Combine(projectFolder, fileName), loader: TextLoader.From(TextAndVersion.Create(SourceText.From(text), VersionStamp.Default))));
      }
    }
  }
}
